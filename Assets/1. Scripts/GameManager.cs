using System;
using System.Collections;
using UnityEngine;

/// <summary>게임 상태와 스테이지 진행을 관리하고, 보드와 트레이를 이벤트로 연결한다. 두 시스템은 서로를 직접 참조하지 않는다.</summary>
public class GameManager : MonoBehaviour
{
    [SerializeField] private BoardManager board;
    [SerializeField] private TrayManager tray;
    [SerializeField] private ScoreManager score;
    [SerializeField] private ConstellationManager constellation;

    [Tooltip("별자리의 진행 순서와 현재 스테이지를 관리한다.")]
    [SerializeField] private StageManager stage;

    [Tooltip("시작할 때마다 첫 스테이지 전에 진행하는 튜토리얼. 비워 두면 바로 첫 스테이지를 시작한다.")]
    [SerializeField] private TutorialManager tutorial;

    [Tooltip("트레이 또는 시간이 초과된 뒤 게임 오버 창이 뜨기까지의 시간(초). 실패 효과음의 길이에 맞춘다.")]
    [Min(0f)]
    [SerializeField] private float gameOverDelay = 1f;

    [Tooltip("별자리를 완성한 뒤 남은 패가 터지기까지의 시간(초). 마지막 짝이 트레이에서 사라질 시간을 둔다.")]
    [Min(0f)]
    [SerializeField] private float clearDelay = 0.5f;

    // 별자리를 완성하고 남은 패가 터지기를 기다리는 중인지 여부
    private bool isClearing;

    public GameState State { get; private set; } = GameState.Title;

    /// <summary>상태가 바뀌면 발생한다. 창 전환에 사용한다.</summary>
    public event Action<GameState> StateChanged;

    /// <summary>트레이 또는 시간 초과로 실패가 확정되면 발생한다. 게임 오버 창은 잠시 뒤에 뜬다.</summary>
    public event Action Failed;

    private void OnEnable()
    {
        board.PanelRemoved += tray.AddPanel;
        tray.Overflowed += FailStage;
        score.TimeExpired += FailStage;
        constellation.Completed += CompleteStage;

        if (tutorial != null)
        {
            tutorial.Finished += FinishTutorial;
        }
    }

    private void OnDisable()
    {
        board.PanelRemoved -= tray.AddPanel;
        tray.Overflowed -= FailStage;
        score.TimeExpired -= FailStage;
        constellation.Completed -= CompleteStage;

        if (tutorial != null)
        {
            tutorial.Finished -= FinishTutorial;
        }
    }

    private void Start()
    {
        ChangeState(GameState.Title);
    }

    /// <summary>튜토리얼을 거쳐 첫 스테이지부터 새 게임을 시작한다. 시작 버튼의 OnClick에 연결한다.</summary>
    public void StartGame()
    {
        if (State != GameState.Title)
        {
            return;
        }

        stage.ResetToFirst();
        score.ResetScore();

        if (tutorial != null && tutorial.TryBegin())
        {
            ChangeState(GameState.Tutorial);
        }
        else
        {
            BeginStage();
        }
    }

    /// <summary>현재 스테이지를 처음부터 다시 시작한다. 재시작 버튼의 OnClick에 연결한다.</summary>
    public void RestartStage()
    {
        if (State != GameState.GameOver)
        {
            return;
        }

        if (TryBuildStage())
        {
            score.RestartStage();
            ChangeState(GameState.Playing);
        }
    }

    /// <summary>진행 중이던 게임을 모두 초기화하고 시작 창으로 돌아간다. 홈 버튼과 종료 창 버튼의 OnClick에 연결한다.</summary>
    public void ReturnToTitle()
    {
        if (State == GameState.Title)
        {
            return;
        }

        // 게임 오버나 클리어로 넘어가기를 기다리는 중이었다면 취소한다.
        StopAllCoroutines();
        isClearing = false;

        if (tutorial != null)
        {
            tutorial.Cancel();
        }

        tray.Clear();
        board.ClearBoard();
        stage.ResetToFirst();
        score.ResetScore();
        ChangeState(GameState.Title);
    }

    /// <summary>다음 스테이지로 넘어간다. 마지막 별자리였다면 엔딩으로 간다. 점수창의 다음 버튼 OnClick에 연결한다.</summary>
    public void GoToNextStage()
    {
        if (State != GameState.BoardClear)
        {
            return;
        }

        if (stage.TryMoveNext())
        {
            BeginStage();
        }
        else
        {
            ChangeState(GameState.Ending);
        }
    }

    // 별자리를 완성하면 입력을 바로 막고, 마지막 매치 연출이 끝날 시간을 둔 뒤 클리어로 넘어간다.
    [ContextMenu("테스트: 스테이지 클리어")]
    private void CompleteStage()
    {
        if (State != GameState.Playing || isClearing)
        {
            return;
        }

        isClearing = true;
        board.IsInputEnabled = false;
        StartCoroutine(MoveToBoardClear());
    }

    // 완성 점수는 남은 패의 수로 계산하므로 패를 터뜨리기 전에 더한다.
    // 이후의 별 이미지와 점수창은 StageClearView가 맡는다.
    private IEnumerator MoveToBoardClear()
    {
        yield return new WaitForSeconds(clearDelay);
        isClearing = false;
        score.AddClearScore();
        board.BurstPanels();
        ChangeState(GameState.BoardClear);
    }

    // 튜토리얼에서 얻은 점수와 아이템 사용 기록은 버리고 첫 스테이지를 준비한다.
    // 시작 대사를 넘길 때까지 Tutorial 상태로 두고 입력을 막아, 제한 시간도 흐르지 않게 한다.
    private void FinishTutorial()
    {
        score.ResetScore();
        if (TryPrepareStage())
        {
            board.IsInputEnabled = false;
            StartCoroutine(PlayStageStartDialogue());
        }
    }

    // 보드가 나타나는 연출이 끝난 뒤 대사를 보여주고, 대사를 모두 넘기면 플레이를 시작한다.
    private IEnumerator PlayStageStartDialogue()
    {
        yield return null;
        while (board.IsAppearing)
        {
            yield return null;
        }

        tutorial.PlayStageStartDialogue(() => ChangeState(GameState.Playing));
    }

    private void BeginStage()
    {
        if (TryPrepareStage())
        {
            ChangeState(GameState.Playing);
        }
    }

    // 현재 스테이지의 보드를 만들고 점수 기록을 새로 시작한다.
    private bool TryPrepareStage()
    {
        if (!TryBuildStage())
        {
            return false;
        }

        score.BeginStage(stage.StageNumber);
        return true;
    }

    // 데이터가 잘못되어 보드를 만들 수 없으면 시작 창으로 돌아간다.
    private bool TryBuildStage()
    {
        tray.Clear();

        if (stage.TryGetCurrent(out ConstellationData data)
            && data.BoardConfig != null
            && board.BuildBoard(data.BoardConfig))
        {
            constellation.BeginStage(data);
            return true;
        }

        Debug.LogError($"[게임] {stage.StageNumber}번째 스테이지를 만들 수 없습니다. 별자리 목록과 보드 구성을 확인하세요.", stage);
        ChangeState(GameState.Title);
        return false;
    }

    // 입력을 바로 막고, 실패 효과음이 재생될 시간을 둔 뒤 게임 오버로 넘어간다.
    private void FailStage()
    {
        // 튜토리얼에는 실패가 없다.
        if (State == GameState.Tutorial)
        {
            return;
        }

        board.IsInputEnabled = false;
        Failed?.Invoke();
        StartCoroutine(MoveToGameOver());
    }

    private IEnumerator MoveToGameOver()
    {
        yield return new WaitForSeconds(gameOverDelay);
        ChangeState(GameState.GameOver);
    }

    // 튜토리얼과 플레이 중에만 보드 입력을 허용한다. 경과 시간도 입력이 허용된 동안만 흐른다.
    private void ChangeState(GameState state)
    {
        State = state;
        board.IsInputEnabled = state == GameState.Playing || state == GameState.Tutorial;
        Debug.Log($"[게임] 상태 변경: {state}");
        StateChanged?.Invoke(state);
    }
}
