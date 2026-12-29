using System;
using UnityEngine;

/// <summary>매치된 두 패가 겹쳐지면 그 자리에서 이펙트를 1번 재생한다. 씬에 배치한 이펙트 오브젝트에 붙인다.</summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class MatchEffectView : MonoBehaviour
{
    // Animator.Play에 0을 넘기면 현재 상태를 다시 재생한다.
    private const int CurrentStateHash = 0;
    private const int BaseLayer = 0;

    [SerializeField] private TrayView trayView;

    private Animator animator;
    private SpriteRenderer spriteRenderer;

    /// <summary>이펙트가 나타나면 발생한다. EffectFinished와 1번씩 짝을 이룬다.</summary>
    public event Action EffectStarted;

    /// <summary>이펙트가 끝나면 발생한다.</summary>
    public event Action EffectFinished;

    // 재생 중이 아닐 때는 이미지만 숨긴다.
    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.enabled = false;
    }

    private void OnEnable()
    {
        trayView.PairOverlapped += Play;
    }

    private void OnDisable()
    {
        trayView.PairOverlapped -= Play;
        Hide();
    }

    // 애니메이터가 갱신된 뒤에 확인해야 이전 재생의 진행도를 읽지 않는다.
    private void LateUpdate()
    {
        if (spriteRenderer.enabled && animator.GetCurrentAnimatorStateInfo(BaseLayer).normalizedTime >= 1f)
        {
            Hide();
        }
    }

    // 재생 중에 다시 매치되면 새 위치에서 처음부터 재생한다.
    private void Play(Vector3 position)
    {
        transform.position = position;
        animator.Play(CurrentStateHash, BaseLayer, 0f);

        if (!spriteRenderer.enabled)
        {
            spriteRenderer.enabled = true;
            trayView.SetMatchEffectPlaying(true);
            EffectStarted?.Invoke();
        }
    }

    private void Hide()
    {
        if (spriteRenderer.enabled)
        {
            spriteRenderer.enabled = false;
            trayView.SetMatchEffectPlaying(false);
            EffectFinished?.Invoke();
        }
    }
}
