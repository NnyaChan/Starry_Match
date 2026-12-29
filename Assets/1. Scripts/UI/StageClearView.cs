using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

/// <summary>별자리를 완성하면 남은 시간 게이지를 비우고, 별 이미지를 서서히 보여준다. 그다음 점수창을 띄우고 그 안에서 대사를 보여준다. 항상 켜져 있는 오브젝트에 ClearTimerView와 함께 붙인다.</summary>
[RequireComponent(typeof(ClearTimerView))]
public class StageClearView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private StageManager stage;
    [SerializeField] private ScoreManager score;

    [Header("별 이미지")]
    [Tooltip("별 이미지를 표시할 Image. 스프라이트는 현재 별자리의 Complete Sprite로 바뀐다.")]
    [SerializeField] private Image starImage;

    [Tooltip("남은 패가 터지기 시작한 뒤 시간 게이지가 줄어들기까지의 시간(초). BoardView의 Burst Duration보다 길게 둔다. 별 이미지는 게이지가 다 줄어든 뒤에 나타난다.")]
    [Min(0f)]
    [SerializeField] private float startDelay = 1f;

    [Tooltip("별 이미지가 투명한 상태에서 완전히 나타나는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float fadeDuration = 3f;

    [SerializeField] private Ease fadeEase = Ease.InOutSine;

    [Tooltip("별 이미지가 완전히 나타난 뒤 점수창이 뜨기까지의 시간(초)")]
    [Min(0f)]
    [SerializeField] private float holdDuration = 1f;

    [Header("점수창")]
    [SerializeField] private GameObject scoreWindow;

    [Tooltip("점수창 안의 대화창. 튜토리얼의 대화창과 다른 것을 넣는다. 비워 두면 대사를 바꾸지 않는다. 대사 코드는 별자리 데이터에서 정한다.")]
    [SerializeField] private DialogueView scoreDialogue;

    [Tooltip("점수창에 배치한 별자리 오브젝트 (Image 필요). 스테이지 진행 순서대로 넣는다. 이번에 완성한 별자리는 서서히 선명해지고, 아직 완성하지 않은 별자리는 흐리게 보인다.")]
    [SerializeField] private GameObject[] stageStars = new GameObject[0];

    [Tooltip("아직 완성하지 않은 별자리의 불투명도")]
    [Range(0f, 1f)]
    [SerializeField] private float lockedStarAlpha = 0.2f;

    [Tooltip("이번에 완성한 별자리가 흐린 상태에서 완전히 선명해지는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float stageStarFadeDuration = 1f;

    [Tooltip("이번 스테이지에서 매치로 얻은 점수 (비워 두면 표시하지 않는다)")]
    [SerializeField] private TMP_Text matchScoreText;

    [Tooltip("별자리 완성 점수 (비워 두면 표시하지 않는다)")]
    [SerializeField] private TMP_Text clearScoreText;

    [Tooltip("이번 스테이지에서 얻은 점수 (매치 + 별자리 완성). 모든 스테이지의 합계는 종료 창에 표시한다.")]
    [FormerlySerializedAs("totalScoreText")]
    [SerializeField] private TMP_Text stageScoreText;

    private ClearTimerView clearTimer;
    private Sequence sequence;

    // 점수창에서 이번에 완성한 별자리가 선명해지는 연출
    private Tween stageStarTween;

    private void Awake()
    {
        clearTimer = GetComponent<ClearTimerView>();
    }

    private void OnEnable()
    {
        game.StateChanged += HandleStateChanged;
        Hide();
    }

    private void OnDisable()
    {
        game.StateChanged -= HandleStateChanged;
        sequence?.Kill();
        stageStarTween?.Kill();
    }

    private void HandleStateChanged(GameState state)
    {
        Hide();

        // 엔딩에서는 비운 게이지를 그대로 두고, 새로 시작할 때만 다시 채운다.
        if (state != GameState.Ending)
        {
            clearTimer.ResetDrain();
        }

        if (state == GameState.BoardClear)
        {
            Play();
        }
    }

    // 별 이미지가 등록되지 않은 별자리는 별 연출을 건너뛰고 게이지가 줄어든 뒤 바로 점수창을 띄운다.
    private void Play()
    {
        sequence = DOTween.Sequence()
            .SetLink(gameObject)
            .AppendInterval(startDelay)
            .Append(clearTimer.CreateDrainTween());

        if (stage.TryGetCurrent(out ConstellationData constellation) && constellation.CompleteSprite != null)
        {
            starImage.sprite = constellation.CompleteSprite;
            SetAlpha(starImage, 0f);
            starImage.gameObject.SetActive(true);

            sequence
                .Append(starImage.DOFade(1f, fadeDuration).SetEase(fadeEase))
                .AppendInterval(holdDuration);
        }

        sequence.OnComplete(ShowScoreWindow);
    }

    private void ShowScoreWindow()
    {
        SetScoreText(matchScoreText, score.StageMatchScore);
        SetScoreText(clearScoreText, score.StageClearScore);
        SetScoreText(stageScoreText, score.StageScore);
        ShowStageStars();
        scoreWindow.SetActive(true);
        ShowDialogue();
    }

    // 마지막 대사를 누르면 다음 스테이지로 넘어간다. 표정을 재생할 수 있도록 점수창을 켠 뒤에 호출한다.
    private void ShowDialogue()
    {
        if (scoreDialogue != null && stage.TryGetCurrent(out ConstellationData constellation))
        {
            scoreDialogue.PlayAndStay(constellation.ClearDialogueStartCode, constellation.ClearDialogueEndCode, game.GoToNextStage);
        }
    }

    // 이전에 완성한 별자리는 선명하게, 아직 완성하지 않은 별자리는 흐리게 보여주고, 이번 별자리는 흐린 상태에서 선명해진다.
    private void ShowStageStars()
    {
        int currentIndex = stage.StageNumber - 1;
        if (currentIndex >= stageStars.Length)
        {
            Debug.LogWarning($"[스테이지 클리어] {stage.StageNumber}번째 스테이지의 별자리 오브젝트가 Stage Stars에 없습니다.", this);
        }

        for (int i = 0; i < stageStars.Length; i++)
        {
            stageStars[i].SetActive(true);
            if (!stageStars[i].TryGetComponent(out Image image))
            {
                Debug.LogWarning($"[스테이지 클리어] '{stageStars[i].name}'에 Image가 없어 투명도를 바꿀 수 없습니다.", this);
                continue;
            }

            SetAlpha(image, i < currentIndex ? 1f : lockedStarAlpha);
            if (i == currentIndex)
            {
                stageStarTween = image.DOFade(1f, stageStarFadeDuration)
                    .SetEase(fadeEase)
                    .SetLink(image.gameObject);
            }
        }
    }

    private void Hide()
    {
        sequence?.Kill();
        sequence = null;
        stageStarTween?.Kill();
        stageStarTween = null;

        if (scoreDialogue != null)
        {
            scoreDialogue.Close();
        }

        starImage.gameObject.SetActive(false);
        scoreWindow.SetActive(false);
    }

    private static void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    private static void SetScoreText(TMP_Text text, int value)
    {
        if (text != null)
        {
            text.text = value.ToString("N0");
        }
    }
}
