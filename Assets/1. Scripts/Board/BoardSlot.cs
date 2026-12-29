using System;

/// <summary>층의 배열 종류. 맨 위층부터 Upper, Lower가 번갈아 나온다.</summary>
public enum LayerPattern
{
    Lower,
    Upper
}

/// <summary>보드의 자리 1개. 좌표는 반 칸 단위이며 패 1장은 2 × 2 크기다.</summary>
public readonly struct BoardSlot : IEquatable<BoardSlot>
{
    /// <summary>층 번호. 맨 아래가 0이며, 값이 클수록 위에 그려진다.</summary>
    public int Layer { get; }

    public int X { get; }
    public int Y { get; }

    public BoardSlot(int layer, int x, int y)
    {
        Layer = layer;
        X = x;
        Y = y;
    }

    public bool Equals(BoardSlot other) => Layer == other.Layer && X == other.X && Y == other.Y;
    public override bool Equals(object obj) => obj is BoardSlot other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Layer, X, Y);
    public override string ToString() => $"L{Layer}({X}, {Y})";
}
