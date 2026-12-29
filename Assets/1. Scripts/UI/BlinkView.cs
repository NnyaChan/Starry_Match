using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>글자나 이미지가 천천히 흐려졌다가 선명해지기를 반복하게 한다. Canvas의 글자나 이미지 오브젝트에 붙인다.</summary>
[RequireComponent(typeof(Graphic))]
public class BlinkView : MonoBehaviour
{
    [Tooltip("가장 흐려졌을 때의 불투명도")]
    [Range(0f, 1f)]
    [SerializeField] private float minAlpha = 0.2f;

    [Tooltip("선명한 상태에서 가장 흐려질 때까지의 시간(초). 한 번 깜빡이는 시간은 이 값의 2배이다.")]
    [Min(0.1f)]
    [SerializeField] private float fadeDuration = 1f;

    [SerializeField] private Ease fadeEase = Ease.InOutSine;

    private Graphic graphic;

    // 에디터에서 설정한 불투명도. 가장 선명할 때의 값이다.
    private float originAlpha;

    private Tween blinkTween;

    private void Awake()
    {
        graphic = GetComponent<Graphic>();
        originAlpha = graphic.color.a;
    }

    // 창이 다시 열릴 때마다 선명한 상태에서 시작한다.
    private void OnEnable()
    {
        SetAlpha(originAlpha);
        blinkTween = graphic.DOFade(minAlpha, fadeDuration)
            .SetEase(fadeEase)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
    }

    private void OnDisable()
    {
        blinkTween?.Kill();
        SetAlpha(originAlpha);
    }

    private void SetAlpha(float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
