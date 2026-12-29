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

    // 화면에 표시 중인 비율. 아이템을 쓴 직후에는 실제 비율보다 크다.
    private float shownRatio;

    private void Update()
    {
        float ratio = score.ClearTimeRatio;

        // 스테이지를 시작해 게이지가 다시 찰 때는 바로 표시하고, 줄어들 때만 부드럽게 따라간다.
        shownRatio = ratio > shownRatio
            ? ratio
            : Mathf.MoveTowards(shownRatio, ratio, dropSpeed * Time.deltaTime);
        fillImage.fillAmount = shownRatio;
    }
}
