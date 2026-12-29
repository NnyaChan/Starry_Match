using UnityEngine;
using UnityEngine.UI;

/// <summary>강조할 대상의 둘레에 테두리와 바깥으로 옅어지는 빛을 그린다. 깜빡임은 같은 오브젝트에 붙인 BlinkView가 맡는다.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class TutorialFrameGraphic : MaskableGraphic
{
    [Tooltip("테두리의 두께 (Canvas 기준). 바깥 선에서 안쪽으로 두꺼워진다.")]
    [Min(0f)]
    [SerializeField] private float thickness = 8f;

    [Tooltip("테두리 바깥으로 빛이 퍼지는 거리 (Canvas 기준)")]
    [Min(0f)]
    [SerializeField] private float glowSize = 30f;

    [Tooltip("테두리와 맞닿은 부분의 빛의 불투명도")]
    [Range(0f, 1f)]
    [SerializeField] private float glowAlpha = 0.6f;

    // 테두리의 바깥 선과 모서리의 반지름 (이 오브젝트 기준)
    private Rect target;
    private float radius;

    public float Thickness => thickness;

    /// <summary>테두리의 바깥 선이 놓일 자리와 모서리의 반지름을 정한다.</summary>
    public void SetTarget(Rect localRect, float cornerRadius)
    {
        if (target != localRect || radius != cornerRadius)
        {
            target = localRect;
            radius = cornerRadius;
            SetVerticesDirty();
        }
    }

#if UNITY_EDITOR
    // 컴포넌트를 붙일 때 기본 색을 골드색으로 정한다.
    protected override void Reset()
    {
        base.Reset();
        color = new Color(1f, 0.82f, 0.35f, 1f);
    }
#endif

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Color glowColor = color;
        glowColor.a *= glowAlpha;
        Color clearColor = color;
        clearColor.a = 0f;

        AddRing(vh, -thickness, 0f, color, color);
        AddRing(vh, 0f, glowSize, glowColor, clearColor);
    }

    // 바깥 선에서 inner만큼 떨어진 둘레와 outer만큼 떨어진 둘레의 사이를 채운다.
    private void AddRing(VertexHelper vh, float inner, float outer, Color innerColor, Color outerColor)
    {
        int start = vh.currentVertCount;
        for (int corner = 0; corner < RoundedRectPath.CornerCount; corner++)
        {
            for (int segment = 0; segment <= RoundedRectPath.CornerSegments; segment++)
            {
                vh.AddVert(RoundedRectPath.GetPoint(target, radius, inner, corner, segment), innerColor, Vector2.zero);
                vh.AddVert(RoundedRectPath.GetPoint(target, radius, outer, corner, segment), outerColor, Vector2.zero);
            }
        }

        int vertexCount = vh.currentVertCount - start;
        for (int i = 0; i < vertexCount; i += 2)
        {
            int current = start + i;
            int next = start + (i + 2) % vertexCount;
            vh.AddTriangle(current, current + 1, next + 1);
            vh.AddTriangle(next + 1, next, current);
        }
    }
}
