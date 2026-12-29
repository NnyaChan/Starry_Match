using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>보드에 들어갈 패널 종류와 개수.</summary>
[Serializable]
public struct PanelCount
{
    [SerializeField] private PanelSO panel;

    [Tooltip("보드에 들어갈 장수 (짝수)")]
    [Min(0)]
    [SerializeField] private int count;

    public PanelSO Panel => panel;
    public int Count => count;
}

/// <summary>보드 1개의 구성 데이터.</summary>
[CreateAssetMenu(fileName = "BoardConfig_", menuName = "Sheep Match/Board Config")]
public class BoardConfigSO : ScriptableObject
{
    // 동일 타입 2장이 한 쌍
    public const int PanelsPerPair = 2;

    private const int MinLayerCount = 2;

    // 이동 중인 패와 트레이의 패(정렬 순서 10)가 항상 보드보다 위에 그려지는 최대 층수
    public const int MaxLayerCount = 10;

    [Tooltip("보드 가로 칸 수")]
    [Min(1)]
    [SerializeField] private int boardWidth = 1;

    [Tooltip("보드 세로 칸 수")]
    [Min(1)]
    [SerializeField] private int boardHeight = 1;

    [Tooltip("층수. 맨 위부터 2이면 위-아래, 3이면 위-아래-위, 4이면 위-아래-위-아래 순서로 같은 배열이 반복된다.")]
    [Range(MinLayerCount, MaxLayerCount)]
    [SerializeField] private int layerCount = MinLayerCount;

    [Tooltip("위층 1개의 패널 개수")]
    [Min(0)]
    [SerializeField] private int upperPanelCount;

    [Tooltip("아래층 1개의 패널 개수")]
    [Min(0)]
    [SerializeField] private int lowerPanelCount;

    [Tooltip("패널 종류별 개수")]
    [SerializeField] private PanelCount[] panels = Array.Empty<PanelCount>();

    [Header("얼음")]
    [Tooltip("보드를 만들 때 생기는 얼음 개수. 0이면 나오지 않는다. 놓을 자리가 모자라면 입력한 값보다 적게 나온다.")]
    [Min(0)]
    [SerializeField] private int iceCount;

    [Header("구름")]
    [Tooltip("시작할 때 구름이 덮는 패의 수. 0이면 이 스테이지에는 구름이 나오지 않는다.")]
    [Min(0)]
    [SerializeField] private int cloudStartCount;

    [Tooltip("몇 쌍을 맞출 때마다 구름 1개를 없앨지")]
    [Min(1)]
    [SerializeField] private int cloudRemoveInterval = 3;

    [Tooltip("몇 쌍을 맞출 때마다 구름 1개를 더 만들지")]
    [Min(1)]
    [SerializeField] private int cloudAddInterval = 5;

    public int BoardWidth => boardWidth;
    public int BoardHeight => boardHeight;
    public int LayerCount => layerCount;

    /// <summary>위층 1개의 장수</summary>
    public int UpperPanelCount => upperPanelCount;

    /// <summary>아래층 1개의 장수</summary>
    public int LowerPanelCount => lowerPanelCount;

    /// <summary>모든 층을 합친 장수</summary>
    public int TotalPanelCount => BoardLayoutGenerator.GetTotalPanelCount(this);

    public IReadOnlyList<PanelCount> Panels => panels;

    public int IceCount => iceCount;
    public int CloudStartCount => cloudStartCount;
    public int CloudRemoveInterval => cloudRemoveInterval;
    public int CloudAddInterval => cloudAddInterval;

    /// <summary>보드에 든 해당 패널의 쌍 수를 반환한다.</summary>
    public int GetPairCount(PanelSO panel)
    {
        int count = 0;
        foreach (PanelCount entry in panels)
        {
            if (entry.Panel == panel)
            {
                count += entry.Count;
            }
        }

        return count / PanelsPerPair;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // 값을 입력하기 전의 새 에셋은 검증하지 않는다.
        if (panels != null && panels.Length > 0)
        {
            ValidateData();
        }
    }

    [ContextMenu("데이터 검증")]
    private void ValidateData()
    {
        int upperCapacity = BoardLayoutGenerator.GetCapacity(this, LayerPattern.Upper);
        int lowerCapacity = BoardLayoutGenerator.GetCapacity(this, LayerPattern.Lower);
        if (upperPanelCount > upperCapacity || lowerPanelCount > lowerCapacity)
        {
            Warn($"층별 최대 장수를 초과합니다. 위층 {upperPanelCount}/{upperCapacity}, 아래층 {lowerPanelCount}/{lowerCapacity}");
        }

        int sum = 0;
        HashSet<PanelSO> registered = new HashSet<PanelSO>();
        for (int i = 0; i < panels.Length; i++)
        {
            PanelCount entry = panels[i];
            sum += entry.Count;

            if (entry.Panel == null)
            {
                Warn($"패널 목록 {i}번이 비어 있습니다.");
                continue;
            }

            if (!registered.Add(entry.Panel))
            {
                Warn($"'{entry.Panel.name}' 패널이 중복 등록되었습니다.");
            }

            if (entry.Count % PanelsPerPair != 0)
            {
                Warn($"'{entry.Panel.name}' 패널의 개수({entry.Count})가 짝수가 아닙니다.");
            }
        }

        if (sum != TotalPanelCount)
        {
            Warn($"종류별 개수의 합({sum})이 {layerCount}개 층의 전체 장수({TotalPanelCount})와 다릅니다.");
        }
    }

    private void Warn(string message)
    {
        Debug.LogWarning($"[보드 구성] {name}: {message}", this);
    }
#endif
}
