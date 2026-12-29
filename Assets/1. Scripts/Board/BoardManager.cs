using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>보드 구성 데이터로 패널을 생성하고 관리한다.</summary>
public class BoardManager : MonoBehaviour
{
    [SerializeField] private Panel panelPrefab;

    [Tooltip("보드의 중심이 될 오브젝트. 생성된 패는 이 오브젝트의 자식이 된다.")]
    [SerializeField] private Transform boardRoot;

    [Tooltip("이웃한 패 사이의 가로세로 틈 (boardRoot 기준). 0이면 맞닿는다. 칸 간격은 패 크기에 이 값을 더해 정한다.")]
    [SerializeField] private Vector2 cellGap = Vector2.zero;

    // 겹친 패를 누를 때 위층이 먼저 선택되도록 층마다 카메라 쪽으로 당기는 거리
    private const float LayerDepth = 0.1f;

    private readonly List<Panel> panels = new List<Panel>();

    // 보드를 만들 때 패가 있던 자리. 얼음 주위에서 사라진 방향을 셀 때 사용한다.
    private readonly HashSet<BoardSlot> initialSlots = new HashSet<BoardSlot>();

    /// <summary>현재 보드의 구성</summary>
    public BoardConfigSO CurrentConfig { get; private set; }

    public IReadOnlyList<Panel> Panels => panels;

    private bool isInputAllowed;

    /// <summary>보드가 나타나는 연출이 재생 중인지 여부. BoardView가 알려 준다.</summary>
    public bool IsAppearing { get; set; }

    /// <summary>false이면 패를 눌러도 반응하지 않는다. 허용된 상태여도 보드가 나타나는 동안에는 false다.</summary>
    public bool IsInputEnabled
    {
        get => isInputAllowed && !IsAppearing;
        set => isInputAllowed = value;
    }

    /// <summary>고를 수 있는 패를 제한하는 조건. null이면 제한하지 않는다. 튜토리얼에서 사용한다.</summary>
    public Predicate<Panel> SelectionFilter { get; set; }

    /// <summary>패 섞기의 결과로 쓸 배치. null이면 무작위로 섞는다. 튜토리얼에서 사용한다.</summary>
    public IReadOnlyDictionary<BoardSlot, PanelSO> FixedShuffleResult { get; set; }

    /// <summary>새 보드의 패가 모두 생성되면 발생한다. 나타나는 연출은 BoardView가 맡는다.</summary>
    public event Action Built;

    /// <summary>선택한 패가 보드에서 빠지면 발생한다. 이후 패의 관리는 받는 쪽이 맡는다.</summary>
    public event Action<Panel> PanelRemoved;

    /// <summary>패가 보드로 돌아오면 발생한다. (돌아온 패, boardRoot 기준 목적지) 이동 연출은 BoardView가 맡는다.</summary>
    public event Action<Panel, Vector3> PanelReturned;

    /// <summary>보드에 남은 패의 종류를 섞으면 발생한다.</summary>
    public event Action Shuffled;

    /// <summary>얼음이 깨지면 발생한다. (얼음이 있던 패의 월드 좌표) 깨지는 연출은 ObstacleView가 맡는다.</summary>
    public event Action<Vector3> IceBroken;

    /// <summary>별자리를 완성해 남은 패가 한꺼번에 빠지면 발생한다.
    /// 패들은 이미 목록에서 빠진 상태이며, 연출과 파괴는 BoardView가 맡는다.</summary>
    public event Action<IReadOnlyList<Panel>> PanelsBurst;

    /// <summary>기존 보드를 지우고 새 보드를 생성한다. 데이터가 잘못되면 false를 반환한다.</summary>
    public bool BuildBoard(BoardConfigSO config)
    {
        ClearBoard();

        List<PanelSO> panelTypes = ExpandPanelTypes(config);
        if (!IsValid(config, panelTypes.Count))
        {
            return false;
        }

        List<BoardSlot> slots = BoardLayoutGenerator.CreateSlots(config);

        // 맞출 수 있는 짝에서 얼음 패를 빼야 하므로, 종류를 섞기 전에 얼음 자리를 먼저 정한다.
        HashSet<BoardSlot> iceSlots = IceRule.PickIceSlots(slots, config.IceCount);
        if (iceSlots.Count < config.IceCount)
        {
            Debug.LogWarning($"[보드] {config.name}: 얼음을 놓을 자리가 모자라 {iceSlots.Count}/{config.IceCount}개만 만들었습니다.", config);
        }

        if (!BoardLayoutGenerator.ShufflePanels(slots, panelTypes, iceSlots))
        {
            Debug.LogWarning($"[보드] {config.name}: 선택 가능한 짝을 만들 수 없는 구성입니다.", config);
        }

        CreatePanels(config, slots, panelTypes, iceSlots);
        return true;
    }

    /// <summary>기존 보드를 지우고 정해진 배치로 새 보드를 생성한다. 무작위 요소가 없으며, 튜토리얼에서 사용한다.</summary>
    public void BuildFixedBoard(
        BoardConfigSO config, IReadOnlyDictionary<BoardSlot, PanelSO> layout, HashSet<BoardSlot> iceSlots)
    {
        ClearBoard();
        CreatePanels(config, new List<BoardSlot>(layout.Keys), new List<PanelSO>(layout.Values), iceSlots);
    }

    // panelTypes[i]를 slots[i]에 놓는다.
    private void CreatePanels(
        BoardConfigSO config, List<BoardSlot> slots, List<PanelSO> panelTypes, HashSet<BoardSlot> iceSlots)
    {
        CurrentConfig = config;
        initialSlots.Clear();
        initialSlots.UnionWith(slots);

        for (int i = 0; i < slots.Count; i++)
        {
            Panel panel = Instantiate(panelPrefab, boardRoot);
            panel.Initialize(panelTypes[i], slots[i], config.LayerCount);
            panel.transform.localPosition = GetLocalPosition(panel);
            panel.Clicked += HandlePanelClicked;
            if (iceSlots.Contains(slots[i]))
            {
                panel.SetObstacle(ObstacleType.Ice);
            }

            panels.Add(panel);
        }

        RefreshSelectable();
        Built?.Invoke();
        Debug.Log($"[보드] {config.name} 생성 완료: {config.LayerCount}층, 총 {slots.Count}장");
    }

    /// <summary>
    /// 보드에 남은 패의 종류를 섞는다. 자리는 바뀌지 않으며, 남은 패가 없으면 false를 반환한다.
    /// 얼음과 구름은 패에 붙어 있으므로 그대로 남는다.
    /// 트레이의 패는 맞출 수 있는 짝을 보장할 때만 참고한다.
    /// </summary>
    public bool ShufflePanels(IReadOnlyCollection<PanelSO> trayPanels, bool isTrayFull)
    {
        if (panels.Count == 0)
        {
            return false;
        }

        if (FixedShuffleResult != null)
        {
            ApplyFixedShuffle();
            Shuffled?.Invoke();
            return true;
        }

        List<BoardSlot> slots = panels.ConvertAll(panel => panel.Slot);
        List<PanelSO> panelTypes = panels.ConvertAll(panel => panel.Data);
        HashSet<BoardSlot> iceSlots = new HashSet<BoardSlot>();
        foreach (Panel panel in panels)
        {
            if (panel.Obstacle == ObstacleType.Ice)
            {
                iceSlots.Add(panel.Slot);
            }
        }

        if (!BoardLayoutGenerator.ShufflePanels(slots, panelTypes, iceSlots, trayPanels, isTrayFull))
        {
            Debug.LogWarning("[보드] 남은 자리로는 바로 맞출 수 있는 짝을 만들 수 없습니다.");
        }

        for (int i = 0; i < panels.Count; i++)
        {
            panels[i].SetData(panelTypes[i]);
        }

        Shuffled?.Invoke();
        return true;
    }

    // 결과에 없는 자리의 패는 그대로 둔다.
    private void ApplyFixedShuffle()
    {
        foreach (Panel panel in panels)
        {
            if (FixedShuffleResult.TryGetValue(panel.Slot, out PanelSO data))
            {
                panel.SetData(data);
            }
        }
    }

    /// <summary>
    /// 보드에서 빠졌던 패를 원래 자리로 되돌린다.
    /// 섞기는 자리를 바꾸지 않으므로, 섞은 뒤에도 원래 자리는 항상 비어 있다.
    /// </summary>
    public void ReturnPanel(Panel panel)
    {
        panel.transform.SetParent(boardRoot, true);
        panel.Clicked += HandlePanelClicked;
        panel.SetClickable(true);
        panels.Add(panel);
        RefreshSelectable();
        PanelReturned?.Invoke(panel, GetLocalPosition(panel));
    }

    /// <summary>보드에 남은 패를 한꺼번에 터뜨린다. 별자리를 완성했을 때 호출한다.</summary>
    public void BurstPanels()
    {
        if (panels.Count == 0)
        {
            return;
        }

        List<Panel> burstPanels = new List<Panel>(panels);
        panels.Clear();

        foreach (Panel panel in burstPanels)
        {
            panel.Clicked -= HandlePanelClicked;
            panel.SetClickable(false);
        }

        PanelsBurst?.Invoke(burstPanels);
    }

    private void HandlePanelClicked(Panel panel)
    {
        if (!IsInputEnabled || !panel.IsSelectable)
        {
            return;
        }

        if (SelectionFilter != null && !SelectionFilter(panel))
        {
            return;
        }

        panel.Clicked -= HandlePanelClicked;
        panel.SetClickable(false);
        panels.Remove(panel);
        RefreshSelectable();
        PanelRemoved?.Invoke(panel);
    }

    /// <summary>얼음의 상태를 갱신한 뒤, 모든 패의 선택 가능 여부를 다시 판정한다.</summary>
    private void RefreshSelectable()
    {
        List<BoardSlot> occupiedSlots = new List<BoardSlot>(panels.Count);
        foreach (Panel panel in panels)
        {
            occupiedSlots.Add(panel.Slot);
        }

        RefreshIce(new HashSet<BoardSlot>(occupiedSlots));

        foreach (Panel panel in panels)
        {
            bool isSelectable = panel.Obstacle != ObstacleType.Ice
                && BoardRule.IsSelectable(panel.Slot, occupiedSlots);
            panel.SetSelectable(isSelectable, BoardRule.IsCovered(panel.Slot, occupiedSlots));
        }
    }

    // 되돌리기로 이웃 패가 돌아오면 단계도 돌아간다. 이미 깨진 얼음은 다시 얼지 않는다.
    private void RefreshIce(HashSet<BoardSlot> occupiedSlots)
    {
        foreach (Panel panel in panels)
        {
            if (panel.Obstacle != ObstacleType.Ice)
            {
                continue;
            }

            int removedSideCount = IceRule.CountRemovedSides(panel.Slot, initialSlots, occupiedSlots);
            if (removedSideCount < IceRule.BreakSideCount)
            {
                panel.SetIceStage(removedSideCount);
                continue;
            }

            panel.SetObstacle(ObstacleType.None);
            Debug.Log($"[얼음] {panel.Slot} 깨짐");
            IceBroken?.Invoke(panel.transform.position);
        }
    }

    /// <summary>보드에 남은 패를 연출 없이 모두 제거한다. 새 보드를 만들거나 시작 창으로 돌아갈 때 사용한다.</summary>
    public void ClearBoard()
    {
        foreach (Panel panel in panels)
        {
            Destroy(panel.gameObject);
        }

        panels.Clear();
    }

    // 보드의 중심이 boardRoot의 위치에 오도록 계산한다.
    private Vector3 GetLocalPosition(Panel panel)
    {
        BoardSlot slot = panel.Slot;
        Vector2 cellSize = panel.Size + cellGap;
        float column = (float)slot.X / BoardRule.SlotSize - (CurrentConfig.BoardWidth - 1) * 0.5f;
        float row = (float)slot.Y / BoardRule.SlotSize - (CurrentConfig.BoardHeight - 1) * 0.5f;
        return new Vector3(column * cellSize.x, row * cellSize.y, -(slot.Layer + GetDepthRatio(slot)) * LayerDepth);
    }

    // 정렬 순서가 같은 패는 카메라에 가까울수록 위에 그려진다.
    // 아래쪽 줄일수록, 같은 줄에서는 오른쪽일수록 앞에 오도록 층 안에서의 깊이(0 이상 1 미만)를 정한다.
    private float GetDepthRatio(BoardSlot slot)
    {
        int columns = CurrentConfig.BoardWidth * BoardRule.SlotSize;
        int rows = CurrentConfig.BoardHeight * BoardRule.SlotSize;
        int rank = (rows - 1 - slot.Y) * columns + slot.X;
        return (float)rank / (rows * columns);
    }

    private static List<PanelSO> ExpandPanelTypes(BoardConfigSO config)
    {
        List<PanelSO> panelTypes = new List<PanelSO>(config.TotalPanelCount);
        foreach (PanelCount entry in config.Panels)
        {
            if (entry.Panel == null)
            {
                continue;
            }

            for (int i = 0; i < entry.Count; i++)
            {
                panelTypes.Add(entry.Panel);
            }
        }

        return panelTypes;
    }

    private static bool IsValid(BoardConfigSO config, int panelTypeCount)
    {
        if (panelTypeCount != config.TotalPanelCount)
        {
            Debug.LogError($"[보드] {config.name}: 등록된 패널({panelTypeCount}장)이 {config.LayerCount}개 층의 전체 장수({config.TotalPanelCount}장)와 달라 보드를 만들 수 없습니다.", config);
            return false;
        }

        int upperCapacity = BoardLayoutGenerator.GetCapacity(config, LayerPattern.Upper);
        int lowerCapacity = BoardLayoutGenerator.GetCapacity(config, LayerPattern.Lower);
        if (config.UpperPanelCount > upperCapacity || config.LowerPanelCount > lowerCapacity)
        {
            Debug.LogError($"[보드] {config.name}: 층별 최대 장수(위층 {upperCapacity}, 아래층 {lowerCapacity})를 초과해 보드를 만들 수 없습니다.", config);
            return false;
        }

        return true;
    }
}
