using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// 개인 Test Scene에서 LobbyUI를 임시 값으로 본다. 실제 씬에는 넣지 않는다.
// F1: 다음 요청이 받을 결과 바꾸기(취소 → 실패 이유 차례대로), F2: 화면을 껐다 켜기
// F3: 혼자 → 파티장 → 파티원, F4: 이름과 점수 바꾸기
public class LobbyUITester : MonoBehaviour
{
    private const int CancelIndex = -1;
    private const int PartyStateCount = 3;
    private const float ResponseSeconds = 1.5f;

    private static readonly string[] Names = { "하이킹", "열글자닉네임입니다요", "WWWWWWWWWW" };
    private static readonly int[] Scores = { 0, 1250, 9999999 };

    [SerializeField] private LobbyUI _lobbyUI;
    [SerializeField] private CharacterCatalog _catalog;
    [Tooltip("고른 캐릭터가 설 자리")]
    [SerializeField] private Transform _characterPoint;

    private LobbyFailReason[] _failReasons;
    private int _resultIndex = CancelIndex;
    private int _partyStateIndex;
    private int _sampleIndex;
    private int _characterIndex;
    private GameObject _character;

    private void Start()
    {
        _failReasons = (LobbyFailReason[])Enum.GetValues(typeof(LobbyFailReason));
        _lobbyUI.PlayClicked += OnPlayClicked;
        _lobbyUI.CreateRoomClicked += OnCreateRoomClicked;
        _lobbyUI.RoomListClicked += OnRoomListClicked;
        _lobbyUI.JoinRequested += OnJoinRequested;
        _lobbyUI.LogoutClicked += OnLogoutClicked;
        _lobbyUI.CharacterStepClicked += OnCharacterStepClicked;

        ShowSample();
        ShowCharacter();
    }

    private void OnDestroy()
    {
        if (_lobbyUI != null)
        {
            _lobbyUI.PlayClicked -= OnPlayClicked;
            _lobbyUI.CreateRoomClicked -= OnCreateRoomClicked;
            _lobbyUI.RoomListClicked -= OnRoomListClicked;
            _lobbyUI.JoinRequested -= OnJoinRequested;
            _lobbyUI.LogoutClicked -= OnLogoutClicked;
            _lobbyUI.CharacterStepClicked -= OnCharacterStepClicked;
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
        {
            return;
        }

        if (keyboard.f1Key.wasPressedThisFrame)
        {
            _resultIndex = _resultIndex + 1 < _failReasons.Length ? _resultIndex + 1 : CancelIndex;
            Debug.Log($"[LobbyUITester] 다음 결과: {GetResultName()}");
        }

        if (keyboard.f2Key.wasPressedThisFrame)
        {
            StopAllCoroutines();
            _lobbyUI.gameObject.SetActive(false);
            _lobbyUI.gameObject.SetActive(true);
        }

        if (keyboard.f3Key.wasPressedThisFrame)
        {
            _partyStateIndex = (_partyStateIndex + 1) % PartyStateCount;
            ShowSample();
        }

        if (keyboard.f4Key.wasPressedThisFrame)
        {
            _sampleIndex = (_sampleIndex + 1) % Names.Length;
            ShowSample();
        }
    }

    private void ShowSample()
    {
        _lobbyUI.SetNickname(Names[_sampleIndex]);
        _lobbyUI.SetScore(Scores[_sampleIndex]);

        if (_partyStateIndex == 0)
        {
            _lobbyUI.SetSolo();
            return;
        }

        _lobbyUI.SetParty(Names[(_sampleIndex + 1) % Names.Length], _partyStateIndex == 1);
    }

    private void ShowCharacter()
    {
        CharacterData character = _catalog.Characters[_characterIndex];
        _lobbyUI.SetCharacterName(character.DisplayName);

        if (_character != null)
        {
            Destroy(_character);
        }

        _character = Instantiate(character.Model, _characterPoint);
    }

    private void OnPlayClicked()
    {
        StartCoroutine(Respond("PLAY"));
    }

    private void OnCreateRoomClicked()
    {
        StartCoroutine(Respond("방 만들기"));
    }

    private void OnRoomListClicked()
    {
        Debug.Log("[LobbyUITester] 방 목록 열기");
    }

    private void OnJoinRequested(string joinCode)
    {
        StartCoroutine(Respond($"조인코드 {joinCode}"));
    }

    private void OnLogoutClicked()
    {
        StartCoroutine(Respond("로그아웃"));
    }

    private void OnCharacterStepClicked(int step)
    {
        int count = _catalog.Characters.Count;
        _characterIndex = (_characterIndex + step + count) % count;
        ShowCharacter();
    }

    private IEnumerator Respond(string requestName)
    {
        Debug.Log($"[LobbyUITester] {requestName} 요청");
        yield return new WaitForSecondsRealtime(ResponseSeconds);
        Debug.Log($"[LobbyUITester] 결과: {GetResultName()}");

        if (_resultIndex == CancelIndex)
        {
            _lobbyUI.EndRequest();
            yield break;
        }

        _lobbyUI.ShowFailure(_failReasons[_resultIndex]);
    }

    private string GetResultName()
    {
        return _resultIndex == CancelIndex ? "취소" : _failReasons[_resultIndex].ToString();
    }
}
