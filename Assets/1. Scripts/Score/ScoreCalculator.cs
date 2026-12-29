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

    /// <summary>별자리 완성 점수: 남은 패널 수 × max(최솟값, 시작값 - (경과 시간 감점 + 아이템 사용 수))</summary>
    public static int GetClearScore(GameRuleSO rule, int remainingPanelCount, float elapsedSeconds, int itemUseCount)
    {
        int timePenalty = Mathf.FloorToInt(elapsedSeconds / rule.ClearScoreTimeUnit);
        int scorePerPanel = Mathf.Max(rule.ClearScoreMin, rule.ClearScoreBase - (timePenalty + itemUseCount));
        return remainingPanelCount * scorePerPanel;
    }
}
