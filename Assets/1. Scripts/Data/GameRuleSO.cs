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

    [Tooltip("첫 스테이지에서 몇 초마다 1점씩 깎을지 (완성 점수의 패널 1장당 점수 기준). 제한 시간이 늘어난 스테이지에서는 그만큼 천천히 깎인다.")]
    [Min(1)]
    [SerializeField] private int clearScoreTimeUnit = 1;

    [Tooltip("아이템을 1회 사용할 때마다 깎을 점수 (첫 스테이지의 패널 1장당 점수 기준). 같은 점수가 깎이는 만큼 제한 시간도 줄어든다.")]
    [Min(0)]
    [SerializeField] private int clearScoreItemPenalty = 10;

    [Header("제한 시간")]
    [Tooltip("스테이지가 1개 넘어갈 때마다 늘어나는 제한 시간(초). 첫 스테이지에는 더하지 않는다.")]
    [Min(0f)]
    [SerializeField] private float timeLimitPerStage = 15f;

    public int TrayCapacity => trayCapacity;
    public float ComboDuration => comboDuration;
    public int ComboStep => comboStep;
    public float ComboMultiplierPerStep => comboMultiplierPerStep;
    public int MatchScore => matchScore;
    public int ClearScoreBase => clearScoreBase;
    public int ClearScoreMin => clearScoreMin;
    public int ClearScoreTimeUnit => clearScoreTimeUnit;
    public int ClearScoreItemPenalty => clearScoreItemPenalty;
    public float TimeLimitPerStage => timeLimitPerStage;
}
