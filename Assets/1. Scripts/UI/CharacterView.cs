using UnityEngine;

/// <summary>
/// 플레이 중에는 액자 속 상반신을 계속 보여주고, 별자리 파츠가 활성화될 때마다 상반신을 숨긴 채 내리치는 애니메이션을 1번 재생한다.
/// 내리치는 캐릭터 오브젝트에 붙인다. 상반신의 눈 깜빡임은 상반신 오브젝트의 Animator가 맡는다.
/// </summary>
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class CharacterView : MonoBehaviour
{
    // Animator.Play에 0을 넘기면 현재 상태를 다시 재생한다.
    private const int CurrentStateHash = 0;
    private const int BaseLayer = 0;

    [SerializeField] private GameManager game;
    [SerializeField] private ConstellationManager constellation;

    [Tooltip("액자와 상반신을 묶은 부모 오브젝트. 플레이 중에만 켜지고, 내리치는 동안에는 꺼진다.")]
    [SerializeField] private GameObject portrait;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private bool isPlaying;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning("[캐릭터] Animator에 컨트롤러가 없어 애니메이션을 재생할 수 없습니다.", this);
        }
    }

    // 재생 중이 아닐 때는 이미지만 숨긴다. 오브젝트를 끄면 파츠 활성화 이벤트를 받을 수 없다.
    private void OnEnable()
    {
        SetPlaying(false);
        animator.speed = 0f;
        constellation.PartActivated += HandlePartActivated;
        game.StateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        constellation.PartActivated -= HandlePartActivated;
        game.StateChanged -= HandleStateChanged;
    }

    // 애니메이터가 갱신된 뒤에 확인해야 이전 재생의 진행도를 읽지 않는다.
    // 클립에 반복(Loop Time)이 켜져 있어도 1번만 재생되도록 여기서 멈춘다.
    private void LateUpdate()
    {
        if (isPlaying && animator.GetCurrentAnimatorStateInfo(BaseLayer).normalizedTime >= 1f)
        {
            StopPlaying();
        }
    }

    // 별자리를 완성하면 마지막 애니메이션은 끝까지 재생하고, 홈으로 나가면 바로 멈춘다.
    private void HandleStateChanged(GameState state)
    {
        if (isPlaying && state == GameState.Title)
        {
            StopPlaying();
        }

        UpdatePortrait();
    }

    // 재생 중에 다른 파츠가 활성화되면 처음부터 다시 재생한다.
    private void HandlePartActivated(int index)
    {
        if (animator.runtimeAnimatorController == null)
        {
            return;
        }

        SetPlaying(true);
        PlayFromStart(1f);
    }

    private void SetPlaying(bool playing)
    {
        isPlaying = playing;
        spriteRenderer.enabled = playing;
        UpdatePortrait();
    }

    private void StopPlaying()
    {
        SetPlaying(false);
        PlayFromStart(0f);
    }

    // 튜토리얼에서는 대화창에 캐릭터가 나오므로 상반신을 보여주지 않는다.
    private void UpdatePortrait()
    {
        portrait.SetActive(game.State == GameState.Playing && !isPlaying);
    }

    // 속도가 0이면 첫 장면에서 멈춘다.
    private void PlayFromStart(float speed)
    {
        animator.speed = speed;
        animator.Play(CurrentStateHash, BaseLayer, 0f);
    }
}
