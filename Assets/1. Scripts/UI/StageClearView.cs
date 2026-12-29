using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>별자리를 완성하면 별 이미지를 서서히 보여준 뒤 점수창을 띄운다. 항상 켜져 있는 오브젝트에 붙인다.</summary>
public class StageClearView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private StageManager stage;
    [SerializeField] private ScoreManager score;

    [Header("별 이미지")]
    [Tooltip("별 이미지를 표시할 Image. 스프라이트는 현재 별자리의 Complete Sprite로 바뀐다.")]
    [SerializeField] private Image starImage;

    [Tooltip("별자리를 완성한 뒤 별 이미지가 나타나기 시작할 때까지의 시간(초). 마지막 매치 연출이 끝날 시간을 둔다.")]
    [Min(0f)]
    [SerializeField] private float startDelay = 1f;

    [Tooltip("별 이미지가 투명한 상태에서 완전히 나타나는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float fadeDuration = 1.5f;

    [SerializeField] private Ease fadeEase = Ease.InOutSine;

    [Tooltip("별 이미지가 완전히 나타난 뒤 점수창이 뜨기까지의 시간(초)")]
    [Min(0f)]
    [SerializeField] private float holdDuration = 1f;

    [Header("점수창")]
    [SerializeField] private GameObject scoreWindow;

    [Tooltip("이번 스테이지에서 매치로 얻은 점수 (비워 두면 표시하지 않는다)")]
    [SerializeField] private TMP_Text matchScoreText;

    [Tooltip("별자리 완성 점수 (비워 두면 표시하지 않는다)")]
    [SerializeField] private TMP_Text clearScoreText;

    [Tooltip("현재까지의 총점")]
    [SerializeField] private TMP_Text totalScoreText;

    private Sequence sequence;

    private void OnEnable()
    {
        game.StateChanged += HandleStateChanged;
        Hide();
    }

    private void OnDisable()
    {
        game.StateChanged -= HandleStateChanged;
        sequence?.Kill();
    }

    private void HandleStateChanged(GameState state)
    {
        Hide();

        if (state == GameState.BoardClear)
        {
            Play();
        }
    }

    // 별 이미지가 등록되지 않은 별자리는 별 연출을 건너뛰고 점수창만 띄운다.
    private void Play()
    {
        sequence = DOTween.Sequence()
            .SetLink(gameObject)
            .AppendInterval(startDelay);

        if (stage.TryGetCurrent(out ConstellationData constellation) && constellation.CompleteSprite != null)
        {
            starImage.sprite = constellation.CompleteSprite;
            SetStarAlpha(0f);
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
        SetScoreText(totalScoreText, score.Score);
        scoreWindow.SetActive(true);
    }

    private void Hide()
    {
        sequence?.Kill();
        sequence = null;
        starImage.gameObject.SetActive(false);
        scoreWindow.SetActive(false);
    }

    private void SetStarAlpha(float alpha)
    {
        Color color = starImage.color;
        color.a = alpha;
        starImage.color = color;
    }

    private static void SetScoreText(TMP_Text text, int value)
    {
        if (text != null)
        {
            text.text = value.ToString("N0");
        }
    }
}
