using UnityEngine;
using UnityEngine.UI;

/// <summary>영역의 왼쪽과 오른쪽 가장자리에 안쪽으로 갈수록 옅어지는 빛을 그린다. 위쪽과 아래쪽은 켜고 끌 수 있다. 화면 전체 크기의 Canvas 오브젝트에 붙인다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class ScreenEdgeGraphic : MaskableGraphic
{
    [Tooltip("가장자리에서 안쪽으로 빛이 퍼지는 거리 (Canvas 기준)")]
    [Min(0f)]
    [SerializeField] private float edgeWidth = 250f;

    [Tooltip("체크하면 위쪽과 아래쪽 가장자리에도 같은 빛을 그린다.")]
    [SerializeField] private bool showTopBottom = true;

#if UNITY_EDITOR
    // 화면을 덮는 이미지이므로, 컴포넌트를 붙일 때 터치를 막지 않게 한다.
    protected override void Reset()
    {
        base.Reset();
        color = Color.white;
        raycastTarget = false;
    }
#endif

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = GetPixelAdjustedRect();

        // 마주 보는 빛이 가운데에서 겹치지 않게 한다.
        float width = Mathf.Min(edgeWidth, rect.width * 0.5f);
        Vector2 bottomLeft = new Vector2(rect.xMin, rect.yMin);
        Vector2 topLeft = new Vector2(rect.xMin, rect.yMax);
        Vector2 topRight = new Vector2(rect.xMax, rect.yMax);
        Vector2 bottomRight = new Vector2(rect.xMax, rect.yMin);

        AddEdge(vh, bottomLeft, topLeft, Vector2.right * width);
        AddEdge(vh, topRight, bottomRight, Vector2.left * width);

        if (showTopBottom)
        {
            float height = Mathf.Min(edgeWidth, rect.height * 0.5f);
            AddEdge(vh, topLeft, topRight, Vector2.down * height);
            AddEdge(vh, bottomRight, bottomLeft, Vector2.up * height);
        }
    }

    // from과 to를 잇는 변은 설정한 색, inward만큼 안쪽은 투명한 사각형 1개를 그린다.
    private void AddEdge(VertexHelper vh, Vector2 from, Vector2 to, Vector2 inward)
    {
        Color clearColor = color;
        clearColor.a = 0f;

        int start = vh.currentVertCount;
        vh.AddVert(from, color, Vector2.zero);
        vh.AddVert(to, color, Vector2.zero);
        vh.AddVert(to + inward, clearColor, Vector2.zero);
        vh.AddVert(from + inward, clearColor, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
