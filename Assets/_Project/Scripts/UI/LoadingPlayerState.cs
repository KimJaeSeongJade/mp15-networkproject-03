// 로딩 화면에 보여 줄 한 사람의 상태
public enum LoadingPlayerState
{
    Loading,
    Completed,
    // 제한 시간까지 다시 들어오기를 기다리는 중
    Disconnected
}
