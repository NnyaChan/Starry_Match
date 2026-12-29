using System.Collections.Generic;

/// <summary>얼음을 놓을 자리를 정하고, 얼음 주위에서 사라진 방향의 수를 센다. 보드 좌표만 사용한다.</summary>
public static class IceRule
{
    /// <summary>얼음이 깨지는 데 필요한 사라진 방향의 수</summary>
    public const int BreakSideCount = 3;

    // 얼음을 놓을 수 있는 이웃 패의 수. 상하좌우 4면이 모두 막힌 자리에만 놓는다.
    private const int RequiredSideCount = 4;

    // 얼음 1개당 자리를 다시 뽑는 최대 횟수. 모두 실패하면 얼음을 1개 줄인다.
    private const int MaxPickAttempts = 20;

    // 같은 층에서 상하좌우로 맞닿은 자리까지의 거리
    private static readonly (int X, int Y)[] SideOffsets =
    {
        (-BoardRule.SlotSize, 0),
        (BoardRule.SlotSize, 0),
        (0, -BoardRule.SlotSize),
        (0, BoardRule.SlotSize)
    };

    /// <summary>처음에는 패가 있었지만 지금은 비어 있는 방향의 수를 반환한다. 처음부터 빈 방향은 세지 않는다.</summary>
    public static int CountRemovedSides(
        BoardSlot target, HashSet<BoardSlot> initialSlots, HashSet<BoardSlot> occupiedSlots)
    {
        int count = 0;
        foreach (BoardSlot side in GetSides(target))
        {
            if (initialSlots.Contains(side) && !occupiedSlots.Contains(side))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// 얼음을 놓을 자리를 무작위로 정한다. 같은 층의 4면이 모두 막힌 자리에만 놓고, 얼음끼리는 붙이지 않는다.
    /// 모든 패를 보드에서 뺄 수 있는 배치만 반환하므로, 자리가 모자라면 요청보다 적을 수 있다.
    /// </summary>
    public static HashSet<BoardSlot> PickIceSlots(IReadOnlyList<BoardSlot> slots, int count)
    {
        HashSet<BoardSlot> initialSlots = new HashSet<BoardSlot>(slots);
        List<BoardSlot> candidates = new List<BoardSlot>();
        foreach (BoardSlot slot in slots)
        {
            if (CountSides(slot, initialSlots) == RequiredSideCount)
            {
                candidates.Add(slot);
            }
        }

        for (int target = System.Math.Min(count, candidates.Count); target > 0; target--)
        {
            for (int attempt = 0; attempt < MaxPickAttempts; attempt++)
            {
                HashSet<BoardSlot> iceSlots = PickSeparated(candidates, target);
                if (iceSlots.Count == target && IsClearable(slots, iceSlots))
                {
                    return iceSlots;
                }
            }
        }

        return new HashSet<BoardSlot>();
    }

    private static HashSet<BoardSlot> PickSeparated(List<BoardSlot> candidates, int count)
    {
        BoardLayoutGenerator.Shuffle(candidates);

        HashSet<BoardSlot> picked = new HashSet<BoardSlot>();
        foreach (BoardSlot candidate in candidates)
        {
            if (picked.Count == count)
            {
                break;
            }

            if (CountSides(candidate, picked) == 0)
            {
                picked.Add(candidate);
            }
        }

        return picked;
    }

    // 고를 수 있는 패를 계속 빼서 보드가 비는지 확인한다.
    // 패를 빼면 고를 수 있는 패가 늘기만 하므로, 빼는 순서와 관계없이 결과가 같다.
    private static bool IsClearable(IReadOnlyList<BoardSlot> slots, HashSet<BoardSlot> iceSlots)
    {
        HashSet<BoardSlot> initialSlots = new HashSet<BoardSlot>(slots);
        HashSet<BoardSlot> occupiedSlots = new HashSet<BoardSlot>(slots);
        List<BoardSlot> remaining = new List<BoardSlot>(slots);

        while (remaining.Count > 0)
        {
            List<BoardSlot> removable = remaining.FindAll(slot =>
                BoardRule.IsSelectable(slot, remaining)
                && (!iceSlots.Contains(slot)
                    || CountRemovedSides(slot, initialSlots, occupiedSlots) >= BreakSideCount));

            if (removable.Count == 0)
            {
                return false;
            }

            occupiedSlots.ExceptWith(removable);
            remaining.RemoveAll(slot => !occupiedSlots.Contains(slot));
        }

        return true;
    }

    private static int CountSides(BoardSlot target, HashSet<BoardSlot> slots)
    {
        int count = 0;
        foreach (BoardSlot side in GetSides(target))
        {
            if (slots.Contains(side))
            {
                count++;
            }
        }

        return count;
    }

    private static IEnumerable<BoardSlot> GetSides(BoardSlot target)
    {
        foreach ((int x, int y) in SideOffsets)
        {
            yield return new BoardSlot(target.Layer, target.X + x, target.Y + y);
        }
    }
}
