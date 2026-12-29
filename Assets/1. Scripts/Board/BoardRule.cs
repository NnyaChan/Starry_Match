using System;
using System.Collections.Generic;

/// <summary>보드 좌표만으로 겹침과 선택 가능 여부를 판정한다.</summary>
public static class BoardRule
{
    // 패 1장의 한 변 길이 (반 칸 단위)
    public const int SlotSize = 2;

    /// <summary>상층 패에 가려지지 않고, 같은 층의 4면 중 1면 이상 열려 있으면 true.</summary>
    public static bool IsSelectable(BoardSlot target, IReadOnlyList<BoardSlot> occupiedSlots)
    {
        if (IsCovered(target, occupiedSlots))
        {
            return false;
        }

        bool leftBlocked = false;
        bool rightBlocked = false;
        bool downBlocked = false;
        bool upBlocked = false;

        foreach (BoardSlot other in occupiedSlots)
        {
            if (other.Layer != target.Layer)
            {
                continue;
            }

            int dx = other.X - target.X;
            int dy = other.Y - target.Y;

            if (Math.Abs(dy) < SlotSize)
            {
                leftBlocked |= dx == -SlotSize;
                rightBlocked |= dx == SlotSize;
            }

            if (Math.Abs(dx) < SlotSize)
            {
                downBlocked |= dy == -SlotSize;
                upBlocked |= dy == SlotSize;
            }
        }

        return !(leftBlocked && rightBlocked && downBlocked && upBlocked);
    }

    /// <summary>상층 패에 조금이라도 가려져 있으면 true.</summary>
    public static bool IsCovered(BoardSlot target, IReadOnlyList<BoardSlot> occupiedSlots)
    {
        foreach (BoardSlot other in occupiedSlots)
        {
            if (other.Layer > target.Layer && IsOverlapping(target, other))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>두 자리의 사각형이 겹치는지 판정한다. 변끼리 맞닿은 것은 겹침이 아니다.</summary>
    public static bool IsOverlapping(BoardSlot a, BoardSlot b)
    {
        return Math.Abs(a.X - b.X) < SlotSize && Math.Abs(a.Y - b.Y) < SlotSize;
    }
}
