using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 캐릭터의 표정을 보여준다. 평소에는 Idle 애니메이션을 반복하고, 표정이 지정되면 그 애니메이션을 1번 재생한 뒤 Idle로 돌아간다.
/// 대화창의 캐릭터 Image와, 플레이 중에 보이는 액자 속 얼굴 Image에 붙인다. 애니메이터에는 Idle과, 표정과 같은 이름의 상태가 있어야 한다.
/// </summary>
[RequireComponent(typeof(Image), typeof(Animator))]
public class DialogueCharacterView : MonoBehaviour
{
    private const int BaseLayer = 0;
    private const string IdleStateName = "Idle";

    [Tooltip("애니메이션을 재생할 수 없을 때 보여줄 기본 표정 이미지")]
    [SerializeField] private Sprite neutralSprite;

    [Tooltip("Idle을 1번 재생한 뒤 다시 재생할 때까지 쉬는 시간(초). 쉬는 동안 마지막 장면을 보여준다. 0이면 쉬지 않고 반복한다.")]
    [Min(0f)]
    [SerializeField] private float idleInterval = 2f;

    private Image image;
    private Animator animator;

    private bool isIdle;
    private bool isPlaying;
    private float nextIdleTime;

    private void Awake()
    {
        image = GetComponent<Image>();
        animator = GetComponent<Animator>();

        // 튜토리얼의 느려지는 연출과 관계없이 같은 속도로 재생한다.
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        Stop();
    }

    // 켜지면 Idle을 시작한다. 같은 프레임에 표정이 지정될 수 있으므로 재생은 LateUpdate에서 한다.
    private void OnEnable()
    {
        isIdle = true;
        nextIdleTime = Time.unscaledTime;
    }

    // 재생 중에 대화창이 닫혀도 다음에는 기본 표정에서 시작한다.
    private void OnDisable()
    {
        Stop();
    }

    // 애니메이터가 갱신된 뒤에 확인해야 이전 재생의 진행도를 읽지 않는다.
    // 클립의 반복(Loop Time) 설정과 관계없이, 1번 재생이 끝나는 시점을 여기서 정한다.
    private void LateUpdate()
    {
        if (isPlaying)
        {
            if (animator.GetCurrentAnimatorStateInfo(BaseLayer).normalizedTime < 1f)
            {
                return;
            }

            if (!isIdle)
            {
                PlayIdle();
                return;
            }

            // 애니메이터를 끄면 마지막 장면이 그대로 남는다.
            isPlaying = false;
            animator.enabled = false;
            nextIdleTime = Time.unscaledTime + idleInterval;
        }

        if (isIdle && Time.unscaledTime >= nextIdleTime)
        {
            PlayIdle();
        }
    }

    /// <summary>표정을 바꾼다. 대화창이 켜진 상태에서 호출한다. 재생 중이면 새 표정을 처음부터 재생한다.</summary>
    public void Show(CharacterExpression expression)
    {
        if (expression == CharacterExpression.Neutral)
        {
            // 기본 표정의 대사가 이어질 때 Idle이 끊기지 않도록 그대로 둔다.
            if (!isIdle)
            {
                PlayIdle();
            }

            return;
        }

        isIdle = false;
        if (!TryPlay(expression.ToString()))
        {
            PlayIdle();
        }
    }

    private void PlayIdle()
    {
        isIdle = TryPlay(IdleStateName);
    }

    // 재생할 수 없으면 기본 표정 이미지를 보여주고 false를 반환한다.
    private bool TryPlay(string stateName)
    {
        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning("[대사] 캐릭터의 Animator에 컨트롤러가 없어 기본 표정으로 보여줍니다.", this);
            Stop();
            return false;
        }

        animator.enabled = true;
        int stateHash = Animator.StringToHash(stateName);
        if (!animator.HasState(BaseLayer, stateHash))
        {
            Debug.LogWarning($"[대사] 캐릭터의 Animator에 '{stateName}' 상태가 없어 기본 표정으로 보여줍니다.", this);
            Stop();
            return false;
        }

        // 이전 표정이 한 프레임 더 보이지 않도록 첫 장면을 바로 적용한다.
        isPlaying = true;
        animator.Play(stateHash, BaseLayer, 0f);
        animator.Update(0f);
        return true;
    }

    // 애니메이터가 켜져 있으면 이미지를 다시 덮어쓰므로 함께 끈다.
    private void Stop()
    {
        isIdle = false;
        isPlaying = false;
        animator.enabled = false;
        image.sprite = neutralSprite;
    }
}
