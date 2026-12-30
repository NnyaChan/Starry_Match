using System;
using UnityEngine;

/// <summary>현재 점수와 스테이지 경과 시간을 관리한다. 계산식은 ScoreCalculator에 있다.</summary>
public class ScoreManager : MonoBehaviour
{
    // 테스트 메뉴를 1번 누를 때마다 줄어드는 시간(초)
    private const float TestTimeCut = 10f;

    [SerializeField] private GameRuleSO gameRule;
    [SerializeField] private ComboManager combo;
    [SerializeField] private ItemManager item;
    [SerializeField] private BoardManager board;

    // 재시작할 때 복구할 점수
    private int stageStartScore;

    // 제한 시간을 정하는 현재 스테이지 번호 (1부터 시작)
    private int stageNumber = 1;

    public int Score { get; private set; }

    /// <summary>현재 스테이지에서 받은 별자리 완성 점수. 완성하기 전에는 0이다.</summary>
    public int StageClearScore { get; private set; }

    /// <summary>현재 스테이지에서 얻은 점수 (매치 + 별자리 완성). 이전 스테이지의 점수는 포함하지 않는다.</summary>
    public int StageScore => Score - stageStartScore;

    /// <summary>현재 스테이지에서 매치로 얻은 점수</summary>
    public int StageMatchScore => StageScore - StageClearScore;

    /// <summary>현재 스테이지의 경과 시간(초). 보드를 조작할 수 있는 동안만 흐른다.</summary>
    public float ElapsedSeconds { get; private set; }

    /// <summary>true이면 제한 시간이 흐르지 않고 시간 초과도 판정하지 않는다. 튜토리얼에서 사용한다.</summary>
    public bool IsTimePaused { get; set; }

    /// <summary>현재 스테이지의 남은 제한 시간 비율(1 → 0)</summary>
    public float ClearTimeRatio => ScoreCalculator.GetClearTimeRatio(gameRule, stageNumber, ElapsedSeconds, item.UseCount);

    /// <summary>점수가 바뀌면 발생한다.</summary>
    public event Action<int> Changed;

    /// <summary>제한 시간이 다 되면 발생한다. 받는 쪽에서 보드 입력을 막아야 반복되지 않는다.</summary>
    public event Action TimeExpired;

    private void OnEnable()
    {
        combo.Increased += HandleComboIncreased;
    }

    private void OnDisable()
    {
        combo.Increased -= HandleComboIncreased;
    }

    private void Update()
    {
        if (!board.IsInputEnabled || IsTimePaused)
        {
            return;
        }

        ElapsedSeconds += Time.deltaTime;

        // 아이템 사용으로 시간이 다 깎인 경우도 여기에서 함께 판정한다.
        if (ClearTimeRatio <= 0f)
        {
            Debug.Log($"[점수] 시간 초과: {ElapsedSeconds:F1}초, 아이템 {item.UseCount}회");
            TimeExpired?.Invoke();
        }
    }

    /// <summary>새 게임을 시작하거나 시작 창으로 돌아갈 때 호출한다. 점수와 스테이지 기록을 모두 초기화한다.</summary>
    public void ResetScore()
    {
        // 튜토리얼은 BeginStage를 거치지 않으므로, 이전 게임의 스테이지 번호가 남지 않게 첫 스테이지 기준으로 되돌린다.
        stageNumber = 1;
        stageStartScore = 0;
        ResetStageRecord();
        SetScore(0);
    }

    /// <summary>새 스테이지를 시작할 때 호출한다. 현재 점수를 재시작용으로 저장하고, 스테이지 번호에 맞는 제한 시간을 적용한다.</summary>
    public void BeginStage(int newStageNumber)
    {
        stageNumber = newStageNumber;
        stageStartScore = Score;
        ResetStageRecord();
        Debug.Log($"[점수] {stageNumber}번째 스테이지 제한 시간: {ScoreCalculator.GetTimeLimit(gameRule, stageNumber)}초");
    }

    /// <summary>현재 스테이지를 재시작할 때 호출한다. 점수를 스테이지 시작 시점으로 복구한다.</summary>
    public void RestartStage()
    {
        SetScore(stageStartScore);
        ResetStageRecord();
    }

    /// <summary>별자리를 완성했을 때 1번 호출한다. 보드에 남은 패를 기준으로 완성 점수를 더한다.</summary>
    public void AddClearScore()
    {
        int clearScore = ScoreCalculator.GetClearScore(gameRule, board.Panels.Count, stageNumber, ElapsedSeconds, item.UseCount);
        StageClearScore = clearScore;
        SetScore(Score + clearScore);
        Debug.Log($"[점수] 별자리 완성 +{clearScore} (남은 패 {board.Panels.Count}장, {ElapsedSeconds:F1}초, 아이템 {item.UseCount}회), 합계 {Score}");
    }

    // 제한 시간이 흐르는 동안에만 동작한다. 시간이 다 되면 Update에서 시간 초과로 판정한다.
    [ContextMenu("테스트: 남은 시간 10초 줄이기")]
    private void CutTimeForTest()
    {
        if (!Application.isPlaying || !board.IsInputEnabled || IsTimePaused)
        {
            Debug.LogWarning("[점수] 스테이지를 플레이하는 중에만 시간을 줄일 수 있습니다.");
            return;
        }

        ElapsedSeconds += TestTimeCut;
        Debug.Log($"[점수] 테스트: 시간 {TestTimeCut}초 감소, 남은 비율 {ClearTimeRatio:P0}");
    }

    private void HandleComboIncreased(int currentCombo)
    {
        int matchScore = ScoreCalculator.GetMatchScore(gameRule, currentCombo);
        SetScore(Score + matchScore);
        Debug.Log($"[점수] 매치 +{matchScore} ({currentCombo}콤보), 합계 {Score}");
    }

    // 완성 점수, 경과 시간, 아이템 사용 수, 콤보는 스테이지마다 새로 센다.
    private void ResetStageRecord()
    {
        StageClearScore = 0;
        ElapsedSeconds = 0f;
        item.ResetUseCount();
        combo.ResetCombo();
    }

    private void SetScore(int score)
    {
        Score = score;
        Changed?.Invoke(Score);
    }
}
