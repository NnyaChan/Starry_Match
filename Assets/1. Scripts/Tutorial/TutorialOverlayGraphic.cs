using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 화면을 어둡게 덮고, 강조할 대상의 자리만 뚫는다. 화면 전체를 덮는 Canvas 오브젝트에 붙인다.
/// 패와 트레이는 Canvas보다 뒤에 그려져 위로 올릴 수 없으므로, 구멍을 뚫어 보여준다.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class TutorialOverlayGraphic : MaskableGraphic, ICanvasRaycastFilter, IPointerClickHandler
{
    // 뚫을 자리 (이 오브젝트 기준). 크기가 0이면 뚫지 않는다.
    private Rect hole;
    private float holeRadius;

    private bool isPassThrough;

    /// <summary>어두운 부분을 누르면 발생한다. 구멍을 눌러도 통과시키지 않는 상태이면 함께 발생한다.</summary>
    public event Action Clicked;

    /// <summary>구멍의 자리와 모서리의 반지름을 정한다. passThrough이면 구멍 안의 터치를 뒤에 있는 패나 버튼으로 보낸다.</summary>
    public void SetHole(Rect localRect, float cornerRadius, bool passThrough)
    {
        isPassThrough = passThrough;
        if (hole != localRect || holeRadius != cornerRadius)
        {
            hole = localRect;
            holeRadius = cornerRadius;
            SetVerticesDirty();
        }
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        return !isPassThrough
            || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 point)
            || !hole.Contains(point);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Clicked?.Invoke();
    }

#if UNITY_EDITOR
    // 컴포넌트를 붙일 때 기본 색을 반투명 검은색으로 정한다.
    protected override void Reset()
    {
        base.Reset();
        color = new Color(0f, 0f, 0f, 0.7f);
    }
#endif

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        // 구멍의 위, 아래, 왼쪽, 오른쪽을 사각형 4개로 채운다.
        Rect area = GetPixelAdjustedRect();
        float left = Mathf.Clamp(hole.xMin, area.xMin, area.xMax);
        float right = Mathf.Clamp(hole.xMax, area.xMin, area.xMax);
        float bottom = Mathf.Clamp(hole.yMin, area.yMin, area.yMax);
        float top = Mathf.Clamp(hole.yMax, area.yMin, area.yMax);

        AddQuad(vh, area.xMin, top, area.xMax, area.yMax);
        AddQuad(vh, area.xMin, area.yMin, area.xMax, bottom);
        AddQuad(vh, area.xMin, bottom, left, top);
        AddQuad(vh, right, bottom, area.xMax, top);

        if (holeRadius > 0f)
        {
            for (int corner = 0; corner < RoundedRectPath.CornerCount; corner++)
            {
                AddCorner(vh, corner);
            }
        }
    }

    // 사각형으로 뚫은 구멍의 모서리를 채워 둥글게 만든다.
    private void AddCorner(VertexHelper vh, int corner)
    {
        int start = vh.currentVertCount;
        vh.AddVert(RoundedRectPath.GetPoint(hole, 0f, 0f, corner, 0), color, Vector2.zero);
        for (int segment = 0; segment <= RoundedRectPath.CornerSegments; segment++)
        {
            vh.AddVert(RoundedRectPath.GetPoint(hole, holeRadius, 0f, corner, segment), color, Vector2.zero);
        }

        for (int i = 1; i <= RoundedRectPath.CornerSegments; i++)
        {
            vh.AddTriangle(start, start + i, start + i + 1);
        }
    }

    private void AddQuad(VertexHelper vh, float xMin, float yMin, float xMax, float yMax)
    {
        int start = vh.currentVertCount;
        vh.AddVert(new Vector3(xMin, yMin), color, Vector2.zero);
        vh.AddVert(new Vector3(xMin, yMax), color, Vector2.up);
        vh.AddVert(new Vector3(xMax, yMax), color, Vector2.one);
        vh.AddVert(new Vector3(xMax, yMin), color, Vector2.right);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
