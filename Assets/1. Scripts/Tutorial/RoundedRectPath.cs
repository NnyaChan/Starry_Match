using UnityEngine;

/// <summary>모서리가 둥근 사각형의 둘레에 있는 점을 계산한다. 튜토리얼의 강조 테두리와 구멍이 같은 모양을 쓰도록 한다.</summary>
public static class RoundedRectPath
{
    public const int CornerCount = 4;

    /// <summary>모서리 1개를 나누는 수. 클수록 매끄럽다.</summary>
    public const int CornerSegments = 8;

    private const float CornerAngle = 90f;

    // 왼쪽 아래 모서리가 시작되는 방향 (아래쪽)
    private const float StartAngle = 270f;

    /// <summary>
    /// 둘레의 점을 반환한다. 모서리는 왼쪽 아래(0)부터 시계 방향이고, segment는 0부터 CornerSegments까지이다.
    /// distance만큼 바깥으로(음수이면 안쪽으로) 떨어진 둘레를 구한다.
    /// </summary>
    public static Vector2 GetPoint(Rect rect, float radius, float distance, int corner, int segment)
    {
        // 안쪽으로 들어간 거리가 반지름보다 크면 각진 모서리가 된다.
        float inset = Mathf.Max(radius, -distance);
        bool isLeft = corner < 2;
        bool isBottom = corner == 0 || corner == 3;
        Vector2 center = new Vector2(
            isLeft ? rect.xMin + inset : rect.xMax - inset,
            isBottom ? rect.yMin + inset : rect.yMax - inset);

        float angle = (StartAngle - CornerAngle * (corner + (float)segment / CornerSegments)) * Mathf.Deg2Rad;
        return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Max(0f, radius + distance);
    }
}
