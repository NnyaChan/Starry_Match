using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>강조할 대상의 위치와 크기에 맞춰 오버레이의 구멍, 테두리, 손가락을 표시한다. 오버레이 오브젝트에 붙인다.</summary>
[RequireComponent(typeof(TutorialOverlayGraphic), typeof(CanvasGroup))]
public class TutorialHighlightView : MonoBehaviour
{
    // 사각형의 꼭짓점 수
    private const int CornerCount = 4;

    [Tooltip("패와 트레이를 비추는 카메라")]
    [SerializeField] private Camera worldCamera;

    [Tooltip("테두리. 이 오브젝트의 자식으로 두고, 화면 전체를 덮는 크기로 만든다.")]
    [SerializeField] private TutorialFrameGraphic frame;

    [Tooltip("손가락 아이콘. 이 오브젝트의 자식으로 두고, 앵커는 가운데로 한다. 피벗을 손가락 끝에 맞춘다. 비워 두면 표시하지 않는다.")]
    [SerializeField] private Image finger;

    [Tooltip("트레이와 UI를 강조할 때 대상과 테두리 사이의 여유 (Canvas 기준). 패는 여유 없이 패의 크기에 맞춘다.")]
    [Min(0f)]
    [SerializeField] private float padding = 6f;

    [Tooltip("패를 강조할 때 모서리의 둥근 정도 (패의 가로 길이 대비). 패 배경 이미지의 모서리에 맞춘다.")]
    [Range(0f, 0.5f)]
    [SerializeField] private float panelCornerRatio = 0.11f;

    [Tooltip("강조가 서서히 나타나는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float fadeDuration = 0.2f;

    [Header("손가락")]
    [Tooltip("대상의 중심에서 손가락 끝까지의 거리 (Canvas 기준)")]
    [SerializeField] private Vector2 fingerOffset = new Vector2(20f, -20f);

    [Tooltip("손가락이 움직이는 거리 (Canvas 기준)")]
    [SerializeField] private Vector2 fingerMove = new Vector2(30f, -30f);

    [Tooltip("손가락이 한 번 움직이는 시간(초)")]
    [Min(0.1f)]
    [SerializeField] private float fingerMoveDuration = 0.5f;

    private readonly Vector3[] corners = new Vector3[CornerCount];

    private RectTransform rectTransform;
    private TutorialOverlayGraphic overlay;
    private CanvasGroup canvasGroup;

    // 강조 중인 대상의 월드 좌표 꼭짓점을 채우는 동작과, 대상을 비추는 카메라 (Canvas의 대상은 null)
    private Action<Vector3[]> fillCorners;
    private Camera targetCamera;

    private bool isTouchable;
    private bool isPanelTarget;
    private float shownTime;

    /// <summary>'보기' 대상을 강조하는 동안 화면을 누르면 발생한다.</summary>
    public event Action Tapped;

    // 처음에 꺼진 상태로 시작할 수 있으므로 쓰기 전에 직접 준비한다.
    private void Prepare()
    {
        if (overlay != null)
        {
            return;
        }

        rectTransform = (RectTransform)transform;
        overlay = GetComponent<TutorialOverlayGraphic>();
        canvasGroup = GetComponent<CanvasGroup>();
        overlay.Clicked += HandleClicked;
        frame.raycastTarget = false;
        if (finger != null)
        {
            finger.raycastTarget = false;
        }
    }

    /// <summary>보드의 패를 강조한다. touchable이면 패를 누를 수 있고 손가락을 표시한다.</summary>
    public void ShowPanel(Panel panel, bool touchable)
    {
        Vector2 half = panel.Size * 0.5f;
        Show(worldCamera, touchable, true, points =>
        {
            Transform target = panel.transform;
            points[0] = target.TransformPoint(-half.x, -half.y, 0f);
            points[1] = target.TransformPoint(-half.x, half.y, 0f);
            points[2] = target.TransformPoint(half.x, half.y, 0f);
            points[3] = target.TransformPoint(half.x, -half.y, 0f);
        });
    }

    /// <summary>트레이처럼 Canvas 밖에 있는 이미지를 강조한다. 누를 수는 없다.</summary>
    public void ShowRenderer(Renderer target)
    {
        Show(worldCamera, false, false, points =>
        {
            Bounds bounds = target.bounds;
            points[0] = bounds.min;
            points[1] = new Vector3(bounds.min.x, bounds.max.y, bounds.min.z);
            points[2] = bounds.max;
            points[3] = new Vector3(bounds.max.x, bounds.min.y, bounds.min.z);
        });
    }

    /// <summary>Canvas의 대상을 강조한다. touchable이면 대상을 누를 수 있고 손가락을 표시한다.</summary>
    public void ShowUI(RectTransform target, bool touchable)
    {
        Show(null, touchable, false, target.GetWorldCorners);
    }

    /// <summary>강조를 끈다.</summary>
    public void Hide()
    {
        fillCorners = null;
        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
        }

        if (finger != null)
        {
            finger.rectTransform.DOKill();
        }

        gameObject.SetActive(false);
    }

    private void Show(Camera camera, bool touchable, bool isPanel, Action<Vector3[]> fill)
    {
        Prepare();
        Hide();

        targetCamera = camera;
        isTouchable = touchable;
        isPanelTarget = isPanel;
        fillCorners = fill;
        shownTime = Time.unscaledTime;
        gameObject.SetActive(true);

        canvasGroup.alpha = 0f;
        canvasGroup.DOFade(1f, fadeDuration).SetUpdate(true).SetLink(gameObject);

        if (finger != null)
        {
            finger.enabled = touchable && finger.sprite != null;
        }

        Vector2 center = Refresh();
        PlayFinger(center);
    }

    // 해상도가 바뀌거나 대상이 움직여도 어긋나지 않도록 매 프레임 맞춘다.
    private void LateUpdate()
    {
        if (fillCorners != null)
        {
            Refresh();
        }
    }

    // 대상의 자리를 다시 계산하고, 그 중심을 반환한다.
    private Vector2 Refresh()
    {
        fillCorners(corners);

        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (Vector3 corner in corners)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(targetCamera, corner);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, null, out Vector2 point);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }

        // 패는 테두리의 바깥 선을 패의 가장자리에 맞추고, 나머지는 테두리가 대상을 가리지 않도록 바깥에 두른다.
        float margin = isPanelTarget ? 0f : padding + frame.Thickness;
        float radius = isPanelTarget ? (max.x - min.x) * panelCornerRatio : 0f;
        Rect rect = Rect.MinMaxRect(min.x - margin, min.y - margin, max.x + margin, max.y + margin);
        overlay.SetHole(rect, radius, isTouchable);
        frame.SetTarget(rect, radius);
        return rect.center;
    }

    private void PlayFinger(Vector2 center)
    {
        if (finger == null || !finger.enabled)
        {
            return;
        }

        RectTransform fingerTransform = finger.rectTransform;
        fingerTransform.anchoredPosition = center + fingerOffset + fingerMove;
        fingerTransform.DOAnchorPos(center + fingerOffset, fingerMoveDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    // 강조가 다 나타나기 전의 터치는 이전 화면을 누른 것일 수 있으므로 무시한다.
    private void HandleClicked()
    {
        if (!isTouchable && Time.unscaledTime - shownTime >= fadeDuration)
        {
            Tapped?.Invoke();
        }
    }
}
