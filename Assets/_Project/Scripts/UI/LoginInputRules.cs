using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

// 로그인 화면의 입력 기준. 길이를 바꿀 때는 여기 숫자만 고치면 검사와 안내 문구가 함께 바뀐다.
public static class LoginInputRules
{
    public const int NicknameMinLength = 2;
    public const int NicknameMaxLength = 10;

    // Firebase의 기본 최소 길이도 6자다. 이보다 줄이면 Firebase가 거절한다.
    public const int PasswordMinLength = 6;

    // 실제로 있는 주소인지는 서버가 확인하므로 모양만 본다.
    private const string EmailPattern = @"^[^@\s]+@[^@\s.]+(\.[^@\s.]+)+$";

    // 글자로 분류되지만 화면에는 빈칸으로 보이는 글자(한글 채움 문자, 빈 점자)
    private const string BlankCharacters = "\u115F\u1160\u3164\uFFA0\u2800";

    public static bool IsEmailValid(string email)
    {
        return Regex.IsMatch(email, EmailPattern);
    }

    public static bool IsPasswordValid(string password)
    {
        return password.Length >= PasswordMinLength;
    }

    public static bool IsNicknameLengthValid(string nickname)
    {
        return nickname.Length >= NicknameMinLength && nickname.Length <= NicknameMaxLength;
    }

    // 이름이 비어 보이거나 두 줄이 되지 않게 한다. 붙여넣으면 줄바꿈도 들어올 수 있다.
    public static bool HasInvisibleCharacter(string nickname)
    {
        return nickname.Any(character => char.IsControl(character)
            || char.GetUnicodeCategory(character) == UnicodeCategory.Format
            || BlankCharacters.Contains(character));
    }
}
