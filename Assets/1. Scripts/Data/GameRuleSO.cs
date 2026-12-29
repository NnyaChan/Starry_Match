using UnityEngine;

/// <summary>트레이, 콤보, 점수에 쓰는 공통 수치.</summary>
[CreateAssetMenu(fileName = "GameRule", menuName = "Sheep Match/Game Rule")]
public class GameRuleSO : ScriptableObject
{
    [Header("트레이")]
    [Tooltip("트레이 최대 칸 수")]
    [Min(1)]
    [SerializeField] private int trayCapacity = 4;

    [Header("콤보")]
    [Tooltip("마지막 매칭 후 콤보가 유지되는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float comboDuration = 3f;

    [Tooltip("배율이 한 단계 오르는 콤보 수")]
    [Min(1)]
    [SerializeField] private int comboStep = 5;

    [Tooltip("한 단계마다 더해지는 배율")]
    [Min(0f)]
    [SerializeField] private float comboMultiplierPerStep = 0.1f;

    [Header("점수")]
    [Tooltip("일반 매치 1회 점수")]
    [Min(0)]
    [SerializeField] private int matchScore = 100;

    [Tooltip("별자리 완성 시 남은 패널 1장당 점수의 시작값")]
    [Min(0)]
    [SerializeField] private int clearScoreBase = 80;

    [Tooltip("별자리 완성 시 남은 패널 1장당 점수의 최솟값")]
    [Min(0)]
    [SerializeField] private int clearScoreMin = 20;

    [Tooltip("몇 초마다 1점씩 깎을지 (완성 점수의 패널 1장당 점수 기준)")]
    [Min(1)]
    [SerializeField] private int clearScoreTimeUnit = 10;

    public int TrayCapacity => trayCapacity;
    public float ComboDuration => comboDuration;
    public int ComboStep => comboStep;
    public float ComboMultiplierPerStep => comboMultiplierPerStep;
    public int MatchScore => matchScore;
    public int ClearScoreBase => clearScoreBase;
    public int ClearScoreMin => clearScoreMin;
    public int ClearScoreTimeUnit => clearScoreTimeUnit;
}
