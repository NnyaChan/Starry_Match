using System;
using UnityEngine;

/// <summary>현재 점수와 스테이지 경과 시간을 관리한다. 계산식은 ScoreCalculator에 있다.</summary>
public class ScoreManager : MonoBehaviour
{
    [SerializeField] private GameRuleSO gameRule;
    [SerializeField] private ComboManager combo;
    [SerializeField] private ItemManager item;
    [SerializeField] private BoardManager board;

    // 재시작할 때 복구할 점수
    private int stageStartScore;

    public int Score { get; private set; }

    /// <summary>현재 스테이지에서 받은 별자리 완성 점수. 완성하기 전에는 0이다.</summary>
    public int StageClearScore { get; private set; }

    /// <summary>현재 스테이지에서 매치로 얻은 점수</summary>
    public int StageMatchScore => Score - stageStartScore - StageClearScore;

    /// <summary>현재 스테이지의 경과 시간(초). 보드를 조작할 수 있는 동안만 흐른다.</summary>
    public float ElapsedSeconds { get; private set; }

    /// <summary>점수가 바뀌면 발생한다.</summary>
    public event Action<int> Changed;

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
        if (board.IsInputEnabled)
        {
            ElapsedSeconds += Time.deltaTime;
        }
    }

    /// <summary>새 게임을 시작할 때 호출한다. 점수를 0으로 되돌린다.</summary>
    public void ResetScore()
    {
        SetScore(0);
    }

    /// <summary>새 스테이지를 시작할 때 호출한다. 현재 점수를 재시작용으로 저장한다.</summary>
    public void BeginStage()
    {
        stageStartScore = Score;
        ResetStageRecord();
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
        int clearScore = ScoreCalculator.GetClearScore(gameRule, board.Panels.Count, ElapsedSeconds, item.UseCount);
        StageClearScore = clearScore;
        SetScore(Score + clearScore);
        Debug.Log($"[점수] 별자리 완성 +{clearScore} (남은 패 {board.Panels.Count}장, {ElapsedSeconds:F1}초, 아이템 {item.UseCount}회), 합계 {Score}");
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
