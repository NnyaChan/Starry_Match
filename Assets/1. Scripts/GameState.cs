/// <summary>게임의 진행 상태.</summary>
public enum GameState
{
    Title,

    /// <summary>타이틀에서 시작하면 첫 스테이지 전에 진행하는 튜토리얼</summary>
    Tutorial,

    Playing,

    /// <summary>별자리를 완성하고 다음 스테이지나 엔딩으로 넘어가는 중</summary>
    BoardClear,

    GameOver,
    Ending
}
