using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>남은 제한 시간을 게이지로 표시한다. 계산은 하지 않는다.</summary>
public class ClearTimerView : MonoBehaviour
{
    [SerializeField] private ScoreManager score;

    [Tooltip("줄어드는 게이지 이미지. Image Type을 Filled로 설정한다.")]
    [SerializeField] private Image fillImage;

    [Tooltip("아이템 사용으로 게이지가 깎일 때 1초에 줄어드는 비율. 작을수록 천천히 줄어든다. 시간이 흐르는 속도보다 커야 한다.")]
    [Min(0.05f)]
    [SerializeField] private float dropSpeed = 0.5f;

    [Header("스테이지 클리어 연출")]
    [Tooltip("별자리를 완성한 뒤 남은 게이지가 0까지 줄어드는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float drainDuration = 0.8f;

    [SerializeField] private Ease drainEase = Ease.InOutQuad;

    // 화면에 표시 중인 비율. 아이템을 쓴 직후에는 실제 비율보다 크다.
    private float shownRatio;

    // 클리어 연출로 게이지를 비우는 중이거나 비운 상태인지 여부. 이 동안은 실제 남은 시간을 표시하지 않는다.
    private bool isDrained;

    private void Update()
    {
        if (isDrained)
        {
            return;
        }

        float ratio = score.ClearTimeRatio;

        // 스테이지를 시작해 게이지가 다시 찰 때는 바로 표시하고, 줄어들 때만 부드럽게 따라간다.
        shownRatio = ratio > shownRatio
            ? ratio
            : Mathf.MoveTowards(shownRatio, ratio, dropSpeed * Time.deltaTime);
        fillImage.fillAmount = shownRatio;
    }

    /// <summary>남은 게이지를 0까지 빠르게 줄이는 연출을 만든다. 표시만 바꾸며 실제 남은 시간과 점수에는 영향이 없다.</summary>
    public Tween CreateDrainTween()
    {
        return DOTween.To(() => shownRatio, ShowDrain, 0f, drainDuration).SetEase(drainEase);
    }

    /// <summary>비운 게이지를 다시 실제 남은 시간에 맞춘다.</summary>
    public void ResetDrain()
    {
        isDrained = false;
    }

    private void ShowDrain(float ratio)
    {
        isDrained = true;
        shownRatio = ratio;
        fillImage.fillAmount = ratio;
    }
}
