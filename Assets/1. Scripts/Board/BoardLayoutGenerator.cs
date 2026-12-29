using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 패를 놓을 자리와 종류를 정한다. 배치 방식은 이 클래스에서만 관리한다.
/// 현재 방식: 위층을 가로세로 반 칸씩 밀어 아래층 네 칸의 가운데에 올린다.
/// 층이 3개 이상이면 위층, 아래층과 똑같은 배열을 그 밑에 번갈아 반복한다. (맨 위부터 위-아래-위-아래)
/// </summary>
public static class BoardLayoutGenerator
{
    // 위층을 미는 거리 (반 칸 단위)
    private const int UpperLayerOffset = 1;

    /// <summary>해당 배열의 층 1개에 놓을 수 있는 최대 장수를 반환한다.</summary>
    public static int GetCapacity(BoardConfigSO config, LayerPattern pattern)
    {
        return GetColumnCount(config, pattern) * GetRowCount(config, pattern);
    }

    /// <summary>
    /// 배열의 칸 번호를 보드 좌표로 바꾼다. 화면의 왼쪽 위가 0열 0행이며, 층은 맨 위의 두 층을 기준으로 한다.
    /// 배치가 정해진 튜토리얼 보드에서 사용한다.
    /// </summary>
    public static BoardSlot GetSlot(BoardConfigSO config, LayerPattern pattern, int column, int row)
    {
        int offset = pattern == LayerPattern.Upper ? UpperLayerOffset : 0;
        int layer = pattern == LayerPattern.Upper ? config.LayerCount - 1 : config.LayerCount - 2;
        int rowFromBottom = GetRowCount(config, pattern) - 1 - row;
        return new BoardSlot(
            layer,
            column * BoardRule.SlotSize + offset,
            rowFromBottom * BoardRule.SlotSize + offset);
    }

    /// <summary>모든 층을 합친 장수를 반환한다.</summary>
    public static int GetTotalPanelCount(BoardConfigSO config)
    {
        int total = 0;
        for (int layer = 0; layer < config.LayerCount; layer++)
        {
            total += GetPattern(config, layer) == LayerPattern.Upper
                ? config.UpperPanelCount
                : config.LowerPanelCount;
        }

        return total;
    }

    /// <summary>위층과 아래층의 배열을 무작위로 1개씩 정하고, 층마다 번갈아 반복해 자리 목록을 만든다.</summary>
    public static List<BoardSlot> CreateSlots(BoardConfigSO config)
    {
        List<Vector2Int> lower = PickRandomPositions(config, LayerPattern.Lower, config.LowerPanelCount);
        List<Vector2Int> upper = PickRandomPositions(config, LayerPattern.Upper, config.UpperPanelCount);

        List<BoardSlot> slots = new List<BoardSlot>(config.TotalPanelCount);
        for (int layer = 0; layer < config.LayerCount; layer++)
        {
            List<Vector2Int> positions = GetPattern(config, layer) == LayerPattern.Upper ? upper : lower;
            foreach (Vector2Int position in positions)
            {
                slots.Add(new BoardSlot(layer, position.x, position.y));
            }
        }

        return slots;
    }

    /// <summary>보드를 처음 만들 때 패 종류를 섞는다. 트레이가 비어 있는 것으로 본다.</summary>
    public static bool ShufflePanels(
        IReadOnlyList<BoardSlot> slots, List<PanelSO> panels, HashSet<BoardSlot> iceSlots)
    {
        return ShufflePanels(slots, panels, iceSlots, Array.Empty<PanelSO>(), false);
    }

    /// <summary>
    /// 패 종류를 섞는다. panels[i]가 slots[i]에 놓인다.
    /// 선택 가능한 패로 맞출 수 있는 짝을 1쌍 이상 만들며, 만들 수 없으면 false를 반환한다.
    /// 보드 안에서 짝을 만들 수 없으면 트레이의 패와 맞는 패를 선택 가능한 자리에 놓는다.
    /// 얼음 패는 고를 수 없으므로 맞출 수 있는 짝으로 치지 않는다.
    /// 트레이가 가득 차면 보드의 짝은 맞출 수 없으므로 처음부터 트레이의 패와 맞춘다.
    /// </summary>
    public static bool ShufflePanels(
        IReadOnlyList<BoardSlot> slots, List<PanelSO> panels, HashSet<BoardSlot> iceSlots,
        IReadOnlyCollection<PanelSO> trayPanels, bool isTrayFull)
    {
        Shuffle(panels);

        List<int> selectable = new List<int>();
        for (int i = 0; i < slots.Count; i++)
        {
            if (!iceSlots.Contains(slots[i]) && BoardRule.IsSelectable(slots[i], slots))
            {
                selectable.Add(i);
            }
        }

        if (isTrayFull)
        {
            return TryMakeTrayMatch(selectable, panels, trayPanels);
        }

        return HasPair(selectable, panels)
            || TryMakePair(selectable, panels)
            || TryMakeTrayMatch(selectable, panels, trayPanels);
    }

    // 맨 위층은 항상 Upper이고, 한 층 내려갈 때마다 번갈아 바뀐다.
    private static LayerPattern GetPattern(BoardConfigSO config, int layer)
    {
        int depth = config.LayerCount - 1 - layer;
        return depth % 2 == 0 ? LayerPattern.Upper : LayerPattern.Lower;
    }

    /// <summary>해당 배열의 가로 칸 수를 반환한다.</summary>
    public static int GetColumnCount(BoardConfigSO config, LayerPattern pattern)
    {
        return pattern == LayerPattern.Upper ? config.BoardWidth - 1 : config.BoardWidth;
    }

    /// <summary>해당 배열의 세로 칸 수를 반환한다.</summary>
    public static int GetRowCount(BoardConfigSO config, LayerPattern pattern)
    {
        return pattern == LayerPattern.Upper ? config.BoardHeight - 1 : config.BoardHeight;
    }

    private static List<Vector2Int> PickRandomPositions(BoardConfigSO config, LayerPattern pattern, int count)
    {
        int offset = pattern == LayerPattern.Upper ? UpperLayerOffset : 0;
        int columns = GetColumnCount(config, pattern);
        int rows = GetRowCount(config, pattern);

        List<Vector2Int> positions = new List<Vector2Int>(columns * rows);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                positions.Add(new Vector2Int(
                    column * BoardRule.SlotSize + offset,
                    row * BoardRule.SlotSize + offset));
            }
        }

        Shuffle(positions);
        if (positions.Count > count)
        {
            positions.RemoveRange(count, positions.Count - count);
        }

        return positions;
    }

    private static bool HasPair(List<int> indices, List<PanelSO> panels)
    {
        HashSet<PanelSO> found = new HashSet<PanelSO>();
        foreach (int index in indices)
        {
            if (!found.Add(panels[index]))
            {
                return true;
            }
        }

        return false;
    }

    // 선택 가능한 패 중에 짝이 없을 때만 호출한다.
    private static bool TryMakePair(List<int> selectable, List<PanelSO> panels)
    {
        if (selectable.Count < BoardConfigSO.PanelsPerPair)
        {
            return false;
        }

        // 막혀 있는 짝을 선택 가능한 자리로 옮긴다.
        foreach (int index in selectable)
        {
            int partner = FindSamePanel(panels, index);
            if (partner >= 0)
            {
                int destination = selectable[0] == index ? selectable[1] : selectable[0];
                Swap(panels, partner, destination);
                return true;
            }
        }

        // 선택 가능한 패의 짝이 보드에 없으면, 막혀 있는 한 쌍을 통째로 옮긴다.
        for (int i = 0; i < panels.Count; i++)
        {
            int partner = FindSamePanel(panels, i);
            if (partner >= 0)
            {
                Swap(panels, i, selectable[0]);
                Swap(panels, partner, selectable[1]);
                return true;
            }
        }

        return false;
    }

    // 트레이의 패와 맞는 패를 선택 가능한 자리에 1장 이상 둔다.
    private static bool TryMakeTrayMatch(
        List<int> selectable, List<PanelSO> panels, IReadOnlyCollection<PanelSO> trayPanels)
    {
        if (selectable.Count == 0)
        {
            return false;
        }

        HashSet<PanelSO> trayTypes = new HashSet<PanelSO>(trayPanels);
        if (selectable.Exists(index => trayTypes.Contains(panels[index])))
        {
            return true;
        }

        int match = panels.FindIndex(trayTypes.Contains);
        if (match < 0)
        {
            return false;
        }

        Swap(panels, match, selectable[Random.Range(0, selectable.Count)]);
        return true;
    }

    private static int FindSamePanel(List<PanelSO> panels, int index)
    {
        for (int i = 0; i < panels.Count; i++)
        {
            if (i != index && panels[i] == panels[index])
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>목록의 순서를 무작위로 섞는다.</summary>
    public static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            Swap(list, i, Random.Range(0, i + 1));
        }
    }

    private static void Swap<T>(List<T> list, int a, int b)
    {
        (list[a], list[b]) = (list[b], list[a]);
    }
}
