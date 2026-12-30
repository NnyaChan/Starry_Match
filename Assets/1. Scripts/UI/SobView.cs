using DG.Tweening;
using UnityEngine;

/// <summary>캐릭터 머리가 훌쩍이며 우는 것처럼 띠용하고 흔들리기를 반복하게 한다. Canvas의 머리 이미지 오브젝트에 붙인다.</summary>
[RequireComponent(typeof(RectTransform))]
public class SobView : MonoBehaviour
{
    [Tooltip("흔들릴 때 고정되는 지점. 머리 이미지의 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이며 턱(목) 위치에 맞춘다.")]
    [SerializeField] private Vector2 neckPoint = new Vector2(0.33f, 0.15f);

    [Tooltip("훌쩍일 때 좌우로 기우는 각도")]
    [Min(0f)]
    [SerializeField] private float tiltAngle = 3f;

    [Tooltip("훌쩍일 때 눌리는 정도. x는 옆으로 늘어나는 비율, y는 위아래로 눌리는 비율이다.")]
    [SerializeField] private Vector2 squash = new Vector2(0.03f, 0.05f);

    [Tooltip("훌쩍임 1번의 시간(초)")]
    [Min(0.1f)]
    [SerializeField] private float sobDuration = 0.7f;

    [Tooltip("훌쩍임 1번 동안 떨리는 정도. 클수록 빠르게 떨린다.")]
    [Min(1)]
    [SerializeField] private int vibrato = 5;

    [Tooltip("이어서 훌쩍이는 횟수. 번갈아 반대쪽으로 기운다.")]
    [Min(1)]
    [SerializeField] private int sobCount = 2;

    [Tooltip("이어서 훌쩍인 뒤 쉬는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float restDuration = 0.8f;

    private RectTransform head;
    private Vector3 originScale;
    private Quaternion originRotation;
    private Sequence sobSequence;

    private void Awake()
    {
        head = (RectTransform)transform;
        originScale = head.localScale;
        originRotation = head.localRotation;
        MovePivotToNeck();
    }

    // 창이 다시 열릴 때마다 처음부터 훌쩍인다.
    private void OnEnable()
    {
        ResetPose();

        Vector3 punchScale = new Vector3(originScale.x * squash.x, -originScale.y * squash.y, 0f);
        sobSequence = DOTween.Sequence();

        for (int i = 0; i < sobCount; i++)
        {
            float angle = i % 2 == 0 ? tiltAngle : -tiltAngle;
            sobSequence.Append(head.DOPunchScale(punchScale, sobDuration, vibrato));
            sobSequence.Join(head.DOPunchRotation(new Vector3(0f, 0f, angle), sobDuration, vibrato));
        }

        sobSequence.AppendInterval(restDuration)
            .SetLoops(-1)
            .SetLink(gameObject);
    }

    private void OnDisable()
    {
        sobSequence?.Kill();
        ResetPose();
    }

    // 기준점만 목으로 옮기고, 화면에 보이는 위치는 그대로 둔다.
    private void MovePivotToNeck()
    {
        Vector2 offset = Vector2.Scale(neckPoint - head.pivot, head.rect.size);
        Vector3 worldNeck = head.TransformPoint(offset);
        head.pivot = neckPoint;
        head.position = worldNeck;
    }

    private void ResetPose()
    {
        head.localScale = originScale;
        head.localRotation = originRotation;
    }
}
