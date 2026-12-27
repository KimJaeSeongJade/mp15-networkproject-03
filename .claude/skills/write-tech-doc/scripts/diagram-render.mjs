#!/usr/bin/env node
// 다이어그램 렌더링·게시 크기 검증 도구 (write-tech-doc).
// 설치된 Chrome/Edge를 headless로 실행한다. 외부 네트워크·패키지를 쓰지 않는다.
//
//   node diagram-render.mjs png <in.svg> <out.png> [--scale 2]
//       SVG → PNG. 크기는 SVG의 width/height(없으면 viewBox)를 따른다.
//   node diagram-render.mjs preview <in.png|in.svg> <out-dir> [--widths 600,800,1000]
//       문서 본문 너비에 넣었을 때의 화면을 너비별 PNG로 만든다 (기준 본문 글자 포함).
//   node diagram-render.mjs measure <in.svg|in.excalidraw|in.drawio> [--widths 600,800,1000]
//       글자 크기가 너비별로 실제 몇 px로 보이는지 계산한다. 모든 글자 최소 기준 미달이면 exit 1.
//
// 브라우저 경로: DIAGRAM_BROWSER_PATH 또는 EXCALIDRAW_BROWSER_PATH, 없으면 일반 설치 경로를 찾는다.

import { spawnSync } from "node:child_process";
import { existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { basename, dirname, extname, join, resolve } from "node:path";
import { pathToFileURL } from "node:url";

const MIN_TEXT_PX = 10;    // 모든 글자 최소 표시 크기 (visual-design-system.md 3.1)
const MIN_PRIMARY_PX = 12; // 요소 이름 최소 표시 크기

function usage() {
  console.error(readFileSync(new URL(import.meta.url)).toString().split("\n").slice(1, 12).join("\n"));
  process.exit(2);
}

function option(args, name, fallback) {
  const i = args.indexOf(name);
  if (i < 0) return fallback;
  const v = args[i + 1];
  args.splice(i, 2);
  return v;
}

function findBrowser() {
  const env = process.env.DIAGRAM_BROWSER_PATH || process.env.EXCALIDRAW_BROWSER_PATH;
  if (env) return env;
  const candidates = [
    "C:/Program Files/Google/Chrome/Application/chrome.exe",
    "C:/Program Files (x86)/Google/Chrome/Application/chrome.exe",
    "C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe",
    "C:/Program Files/Microsoft/Edge/Application/msedge.exe",
    "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome",
    "/Applications/Microsoft Edge.app/Contents/MacOS/Microsoft Edge",
    "/usr/bin/google-chrome", "/usr/bin/chromium", "/usr/bin/chromium-browser", "/usr/bin/microsoft-edge",
  ];
  const found = candidates.find((p) => existsSync(p));
  if (!found) {
    console.error("Chrome·Edge를 찾지 못했습니다. DIAGRAM_BROWSER_PATH를 지정하세요.");
    process.exit(1);
  }
  return found;
}

// 임시 폴더는 출력 위치 옆에 만든다. Agent 샌드박스에서 시스템 임시 폴더 쓰기가 막혀도 동작하게 한다.
function tempDir(near, prefix) {
  for (const base of [near, tmpdir()]) {
    try {
      mkdirSync(base, { recursive: true });
      return mkdtempSync(join(base, `.${prefix}-`));
    } catch {}
  }
  console.error("임시 폴더를 만들 수 없습니다.");
  process.exit(1);
}

// 이 실행 전용 임시 프로필로 띄우고, 외부 이름 해석을 막아 네트워크 요청이 나가지 않게 한다.
// 사용자의 브라우저 설정·프로필에는 영향을 주지 않는다.
function launch(url, out, width, height, scale, noSandbox) {
  const profile = tempDir(dirname(resolve(out)), "diagram-profile");
  const r = spawnSync(findBrowser(), [
    "--headless=new", ...(noSandbox ? ["--no-sandbox"] : []),
    "--disable-gpu", "--disable-dev-shm-usage", "--disable-extensions", "--disable-sync",
    "--disable-background-networking", "--disable-component-update", "--no-pings",
    "--host-resolver-rules=MAP * ~NOTFOUND", "--hide-scrollbars", "--no-first-run", "--no-default-browser-check",
    `--user-data-dir=${profile}`, `--window-size=${Math.ceil(width)},${Math.ceil(height)}`,
    `--force-device-scale-factor=${scale}`, "--default-background-color=ffffffff",
    "--virtual-time-budget=3000", `--screenshot=${resolve(out)}`, url,
  ], { encoding: "utf8", timeout: 60000 });
  rmSync(profile, { recursive: true, force: true });
  return r;
}

function screenshot(url, out, width, height, scale) {
  rmSync(out, { force: true });
  let r = launch(url, out, width, height, scale, false);
  if (!existsSync(out)) {
    // Agent 샌드박스(예: Codex workspace-write)에서는 Chrome 자체 샌드박스가 뜨지 않는다.
    // 이 로컬 렌더링 한 번에만 끄고 다시 시도한다.
    console.error("브라우저 샌드박스로 실행하지 못해 --no-sandbox로 다시 시도합니다 (이 렌더링에만 적용).");
    r = launch(url, out, width, height, scale, true);
  }
  if (!existsSync(out)) {
    console.error(`렌더링 실패: ${r.stderr || r.error}`);
    process.exit(1);
  }
}

function svgSize(svg) {
  const tag = svg.match(/<svg\b[^>]*>/i)?.[0] ?? "";
  const num = (name) => {
    const m = tag.match(new RegExp(`\\b${name}="([\\d.]+)(px)?"`));
    return m ? parseFloat(m[1]) : undefined;
  };
  const vb = tag.match(/viewBox="([^"]+)"/)?.[1]?.trim().split(/[\s,]+/).map(Number);
  const width = num("width") ?? vb?.[2];
  const height = num("height") ?? vb?.[3];
  if (!width || !height) {
    console.error("SVG의 width/height 또는 viewBox를 찾지 못했습니다.");
    process.exit(1);
  }
  return { width, height, viewWidth: vb?.[2] ?? width };
}

function pngSize(file) {
  const b = readFileSync(file);
  return { width: b.readUInt32BE(16), height: b.readUInt32BE(20) };
}

// 디자인 픽셀 기준 크기. PNG는 --scale을 모르므로 파일 크기를 그대로 쓴다.
function imageSize(file) {
  if (extname(file).toLowerCase() === ".svg") return svgSize(readFileSync(file, "utf8"));
  return pngSize(file);
}

function cmdPng(args) {
  const scale = Number(option(args, "--scale", "2"));
  const [input, out] = args;
  if (!input || !out) usage();
  const { width, height } = svgSize(readFileSync(input, "utf8"));
  const page = tempDir(dirname(resolve(out)), "diagram-page");
  const html = join(page, "page.html");
  writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>html,body{margin:0;background:#fff}img{display:block;width:${width}px;height:${height}px}</style><img src="${pathToFileURL(resolve(input))}">`);
  screenshot(pathToFileURL(html).href, out, width, height, scale);
  rmSync(page, { recursive: true, force: true });
  console.log(`${out}  ${Math.round(width * scale)}×${Math.round(height * scale)}px (scale ${scale})`);
}

function cmdPreview(args) {
  const widths = option(args, "--widths", "600,800,1000").split(",").map(Number);
  const [input, outDir] = args;
  if (!input || !outDir) usage();
  mkdirSync(outDir, { recursive: true });
  const size = imageSize(input);
  const name = basename(input, extname(input));
  const page = tempDir(resolve(outDir), "diagram-page");
  for (const w of widths) {
    const shown = Math.min(w, size.width);
    const imgH = Math.ceil(size.height * shown / size.width);
    const html = join(page, `${w}.html`);
    // 본문 글자(16px)·캡션(13px)을 함께 그려 다이어그램 글자 크기와 비교할 수 있게 한다.
    writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>
      body{margin:0;padding:24px;width:${w}px;font:16px/1.6 "Segoe UI","Malgun Gothic","Apple SD Gothic Neo","Noto Sans KR",sans-serif;color:#172B4D;background:#fff}
      p{margin:0 0 12px} img{display:block;width:${shown}px;height:${imgH}px;margin:0 auto}
      figcaption{font-size:13px;color:#626F86;text-align:center;margin-top:6px}</style>
      <p>본문 기준 글자 16px — 표시 너비 ${w}px. 다이어그램의 주요 글자가 이 문장과 비슷하게 읽혀야 합니다.</p>
      <figure style="margin:0"><img src="${pathToFileURL(resolve(input))}"><figcaption>그림 1. ${name} (캡션 13px)</figcaption></figure>`);
    const out = join(outDir, `${name}@${w}.png`);
    screenshot(pathToFileURL(html).href, out, w + 48, imgH + 150, 1);
    console.log(`${out}  표시 ${shown}×${imgH}px (축소 비율 ${(shown / size.width).toFixed(2)})`);
  }
  rmSync(page, { recursive: true, force: true });
}

function fontSizesFromSvg(svg) {
  const sizes = [];
  for (const m of svg.matchAll(/font-size(?:="|:\s*)([\d.]+)(?:px)?/g)) sizes.push(parseFloat(m[1]));
  // CSS font 단축 속성 (예: font: 600 18px Pretendard)
  for (const m of svg.matchAll(/\bfont:\s*(?:[\w-]+\s+)*?([\d.]+)px/g)) sizes.push(parseFloat(m[1]));
  return { sizes, width: svgSize(svg).viewWidth };
}

function fontSizesFromExcalidraw(json) {
  const els = JSON.parse(json).elements.filter((e) => !e.isDeleted);
  const minX = Math.min(...els.map((e) => e.x));
  const maxX = Math.max(...els.map((e) => e.x + (e.width || 0)));
  const sizes = els.filter((e) => e.type === "text").map((e) => e.fontSize);
  return { sizes, width: maxX - minX + 40 }; // CLI 기본 padding 20 × 2
}

// 압축하지 않은 .drawio XML만 읽는다. 스타일에 fontSize가 없으면 Draw.io 기본값 12px이다.
function fontSizesFromDrawio(xml) {
  if (!/<mxCell\b/.test(xml)) {
    console.error(".drawio가 압축 저장되어 있습니다. 압축하지 않은 XML로 저장한 뒤 다시 실행하세요.");
    process.exit(1);
  }
  const sizes = [];
  let minX = Infinity, maxX = -Infinity;
  // 자기 닫힘 태그(<mxCell id="0"/>)를 먼저 맞춰야 뒤따르는 셀을 삼키지 않는다.
  for (const m of xml.matchAll(/<mxCell\b([^>]*?)\/>|<mxCell\b([^>]*)>([\s\S]*?)<\/mxCell>/g)) {
    const attrs = m[1] ?? m[2];
    const value = attrs.match(/\bvalue="([^"]*)"/)?.[1] ?? "";
    const style = attrs.match(/\bstyle="([^"]*)"/)?.[1] ?? "";
    if (value.trim()) {
      sizes.push(parseFloat(style.match(/fontSize=([\d.]+)/)?.[1] ?? "12"));
      for (const f of value.matchAll(/font-size:\s*([\d.]+)px/g)) sizes.push(parseFloat(f[1]));
    }
    const geo = m[3]?.match(/<mxGeometry\b([^>]*)/)?.[1];
    if (geo && /\bvertex="1"/.test(attrs) && /\bparent="1"/.test(attrs)) {
      const x = parseFloat(geo.match(/\bx="(-?[\d.]+)"/)?.[1] ?? "0");
      const w = parseFloat(geo.match(/\bwidth="([\d.]+)"/)?.[1] ?? "0");
      minX = Math.min(minX, x);
      maxX = Math.max(maxX, x + w);
    }
  }
  return { sizes, width: maxX - minX };
}

function cmdMeasure(args) {
  const widths = option(args, "--widths", "600,800,1000").split(",").map(Number);
  const [input] = args;
  if (!input) usage();
  const text = readFileSync(input, "utf8");
  const parse = { ".excalidraw": fontSizesFromExcalidraw, ".drawio": fontSizesFromDrawio }[extname(input).toLowerCase()] ?? fontSizesFromSvg;
  const { sizes, width } = parse(text);
  if (!sizes.length) {
    console.error("글자 크기 정보를 찾지 못했습니다 (텍스트가 path로 변환된 SVG 등). preview 이미지로 직접 확인하세요.");
    process.exit(1);
  }
  // 어떤 크기가 요소 이름인지는 파일만으로 알 수 없다 (SVG는 CSS 클래스로 정의하는 경우가 많다).
  // 모든 글자 최소 기준만 자동 판정하고, 요소 이름 기준은 크기별 표에서 작성자가 확인한다.
  const uniq = [...new Set(sizes)].sort((a, b) => a - b);
  console.log(`원본 너비 ${Math.round(width)}px, 글자 크기 ${uniq.join("/")}px`);
  console.log(`기준: 모든 글자 ${MIN_TEXT_PX}px 이상(자동 판정), 요소 이름 ${MIN_PRIMARY_PX}px 이상(* 표시 크기가 요소 이름이면 미달)`);
  let fail = false;
  for (const w of widths) {
    const k = Math.min(1, w / width);
    const cells = uniq.map((s) => {
      const px = s * k;
      return `${s}→${px.toFixed(1)}${px < MIN_TEXT_PX ? "(미달)" : px < MIN_PRIMARY_PX ? "*" : ""}`;
    });
    const ok = uniq[0] * k >= MIN_TEXT_PX;
    fail ||= !ok;
    console.log(`표시 ${w}px: ${cells.join("  ")}  ${ok ? "OK" : "FAIL"}`);
  }
  process.exit(fail ? 1 : 0);
}

const [cmd, ...rest] = process.argv.slice(2);
({ png: cmdPng, preview: cmdPreview, measure: cmdMeasure }[cmd] ?? usage)(rest);
