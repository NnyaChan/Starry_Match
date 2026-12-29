using UnityEngine;

/// <summary>점수 계산식을 모아 둔다. 상태를 갖지 않으며 수치는 GameRuleSO에서 받는다.</summary>
public static class ScoreCalculator
{
    /// <summary>콤보 배율: 1.0 + floor(combo / 단계) × 단계당 배율</summary>
    public static float GetComboMultiplier(GameRuleSO rule, int combo)
    {
        return 1f + combo / rule.ComboStep * rule.ComboMultiplierPerStep;
    }

    /// <summary>일반 매치 1회의 점수. combo는 이번 매치를 포함한 값이다.</summary>
    public static int GetMatchScore(GameRuleSO rule, int combo)
    {
        return Mathf.RoundToInt(rule.MatchScore * GetComboMultiplier(rule, combo));
    }

    /// <summary>별자리 완성 점수: 남은 패널 수 × max(최솟값, 시작값 - 사용한 시간에 비례한 감점). 제한 시간을 다 쓰면 최솟값이 된다.</summary>
    public static int GetClearScore(GameRuleSO rule, int remainingPanelCount, int stageNumber, float elapsedSeconds, int itemUseCount)
    {
        float baseTimeLimit = GetBaseTimeLimit(rule);
        float usedTime = GetUsedTime(rule, elapsedSeconds, itemUseCount);

        // 제한 시간이 늘어난 스테이지에서는 늘어난 비율만큼 점수가 천천히 깎인다.
        if (baseTimeLimit > 0f)
        {
            usedTime *= baseTimeLimit / GetTimeLimit(rule, stageNumber);
        }

        int penalty = Mathf.FloorToInt(usedTime / rule.ClearScoreTimeUnit);
        int scorePerPanel = Mathf.Max(rule.ClearScoreMin, rule.ClearScoreBase - penalty);
        return remainingPanelCount * scorePerPanel;
    }

    /// <summary>남은 제한 시간의 비율(1 → 0). 아이템 감점은 시간으로 바꿔 뺀다. GetClearScore와 같은 기준이다.</summary>
    public static float GetClearTimeRatio(GameRuleSO rule, int stageNumber, float elapsedSeconds, int itemUseCount)
    {
        // 깎일 점수가 없는 설정이면 시간 제한이 없는 것으로 본다.
        if (GetBaseTimeLimit(rule) <= 0f)
        {
            return 1f;
        }

        float usedTime = GetUsedTime(rule, elapsedSeconds, itemUseCount);
        return Mathf.Clamp01(1f - usedTime / GetTimeLimit(rule, stageNumber));
    }

    /// <summary>스테이지의 제한 시간(초): 첫 스테이지 제한 시간 + (스테이지 번호 - 1) × 스테이지당 추가 시간</summary>
    public static float GetTimeLimit(GameRuleSO rule, int stageNumber)
    {
        return GetBaseTimeLimit(rule) + (stageNumber - 1) * rule.TimeLimitPerStage;
    }

    // 첫 스테이지의 제한 시간. 완성 점수가 시작값에서 최솟값까지 깎이는 시간이다.
    private static float GetBaseTimeLimit(GameRuleSO rule)
    {
        return (rule.ClearScoreBase - rule.ClearScoreMin) * rule.ClearScoreTimeUnit;
    }

    // 경과 시간에 아이템 사용으로 줄어든 시간을 더한다. 아이템 1회에 줄어드는 시간은 모든 스테이지에서 같다.
    private static float GetUsedTime(GameRuleSO rule, float elapsedSeconds, int itemUseCount)
    {
        return elapsedSeconds + itemUseCount * rule.ClearScoreItemPenalty * rule.ClearScoreTimeUnit;
    }
}
