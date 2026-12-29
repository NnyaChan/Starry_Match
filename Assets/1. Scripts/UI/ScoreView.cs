using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>점수와 콤보를 화면에 표시한다. 계산은 하지 않는다.</summary>
public class ScoreView : MonoBehaviour
{
    [SerializeField] private ScoreManager score;
    [SerializeField] private ComboManager combo;

    [SerializeField] private TMP_Text scoreText;

    [Tooltip("콤보가 0이면 숨긴다.")]
    [SerializeField] private TMP_Text comboText;

    [Header("별자리 완성 점수 연출")]
    [Tooltip("완성 점수가 더해질 때 숫자가 올라가는 시간(초). StageClearView의 Start Delay보다 짧게 둔다.")]
    [Min(0f)]
    [SerializeField] private float countDuration = 0.9f;

    [Tooltip("숫자가 올라가는 동안 점수 글자의 확대 배율")]
    [Min(1f)]
    [SerializeField] private float countScale = 1.4f;

    [Tooltip("글자가 커지거나 원래 크기로 돌아오는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float countScaleDuration = 0.15f;

    // 화면에 표시 중인 점수. 연출 중에는 실제 점수보다 작다.
    private int shownScore;

    private Vector3 scoreTextScale;
    private Sequence countSequence;

    private void Awake()
    {
        scoreTextScale = scoreText.transform.localScale;
    }

    private void OnEnable()
    {
        score.Changed += ShowScore;
        combo.Changed += ShowCombo;
        SetScoreText(score.Score);
        ShowCombo(combo.Combo);
    }

    private void OnDisable()
    {
        score.Changed -= ShowScore;
        combo.Changed -= ShowCombo;
        StopCount();
    }

    // 별자리 완성 점수만 숫자가 올라가는 연출로 보여주고, 나머지는 바로 표시한다.
    private void ShowScore(int value)
    {
        StopCount();

        if (score.StageClearScore > 0 && value > shownScore)
        {
            PlayCount(value);
        }
        else
        {
            SetScoreText(value);
        }
    }

    private void PlayCount(int value)
    {
        Transform textTransform = scoreText.transform;
        countSequence = DOTween.Sequence()
            .Append(DOTween.To(() => shownScore, SetScoreText, value, countDuration).SetEase(Ease.OutQuad))
            .Insert(0f, textTransform.DOScale(scoreTextScale * countScale, countScaleDuration))
            .Append(textTransform.DOScale(scoreTextScale, countScaleDuration))
            .SetLink(gameObject);
    }

    private void StopCount()
    {
        countSequence?.Kill();
        countSequence = null;

        // 씬이 닫힐 때는 점수 글자가 먼저 파괴되었을 수 있다.
        if (scoreText != null)
        {
            scoreText.transform.localScale = scoreTextScale;
        }
    }

    private void SetScoreText(int value)
    {
        shownScore = value;
        scoreText.text = value.ToString("N0");
    }

    private void ShowCombo(int value)
    {
        comboText.enabled = value > 0;
        comboText.text = $"{value} Combo";
    }
}
