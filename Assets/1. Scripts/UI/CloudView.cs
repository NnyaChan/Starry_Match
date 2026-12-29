using DG.Tweening;
using UnityEngine;

/// <summary>배경 구름 1개가 배치된 자리를 중심으로 천천히 떠다니게 한다. 구름 오브젝트마다 하나씩 붙인다.</summary>
public class CloudView : MonoBehaviour
{
    [Tooltip("배치된 자리에서 좌우·상하로 움직이는 최대 거리 (로컬 좌표). 크게 하면 그림이 잘린 가장자리가 화면에 보일 수 있다.")]
    [SerializeField] private Vector2 moveRange = new Vector2(0.15f, 0.06f);

    [Tooltip("왼쪽 끝에서 오른쪽 끝까지 가는 시간(초)")]
    [Min(0.1f)]
    [SerializeField] private float horizontalDuration = 6f;

    [Tooltip("아래쪽 끝에서 위쪽 끝까지 가는 시간(초). 좌우 시간과 다르게 두면 움직임이 자연스럽다.")]
    [Min(0.1f)]
    [SerializeField] private float verticalDuration = 4.5f;

    // 에디터에서 배치한 자리
    private Vector3 origin;

    private Tween horizontalTween;
    private Tween verticalTween;

    private void Awake()
    {
        origin = transform.localPosition;
    }

    private void OnEnable()
    {
        transform.localPosition = origin - (Vector3)moveRange;

        horizontalTween = PlayLoop(
            transform.DOLocalMoveX(origin.x + moveRange.x, horizontalDuration), horizontalDuration);
        verticalTween = PlayLoop(
            transform.DOLocalMoveY(origin.y + moveRange.y, verticalDuration), verticalDuration);
    }

    private void OnDisable()
    {
        horizontalTween?.Kill();
        verticalTween?.Kill();
        transform.localPosition = origin;
    }

    // 왕복을 무한히 반복한다. 구름끼리 똑같이 움직이지 않도록 무작위 시점에서 시작한다.
    private Tween PlayLoop(Tween tween, float duration)
    {
        tween.SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject);
        tween.Goto(Random.Range(0f, duration * 2f), true);
        return tween;
    }
}
