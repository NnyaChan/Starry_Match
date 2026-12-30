using UnityEngine;

/// <summary>스테이지 플레이 중 남은 제한 시간이 적으면 화면 가장자리의 빛을 깜빡인다. 색과 위치는 같은 오브젝트의 ScreenEdgeGraphic에서 정한다.</summary>
[RequireComponent(typeof(ScreenEdgeGraphic))]
public class TimeWarningView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ScoreManager score;

    [Tooltip("남은 시간의 비율이 이 값 이하이면 깜빡인다. 0.2이면 20%이다.")]
    [Range(0f, 1f)]
    [SerializeField] private float warningRatio = 0.2f;

    [Tooltip("1배속일 때 한 번 깜빡이는 시간(초). 나타났다가 사라질 때까지의 시간이며, 작을수록 빠르게 깜빡인다.")]
    [Min(0.1f)]
    [SerializeField] private float blinkDuration = 1f;

    [Tooltip("가장 선명할 때의 불투명도. 0.5이면 0 ~ 50% 사이에서 깜빡인다.")]
    [Range(0f, 1f)]
    [SerializeField] private float maxAlpha = 0.5f;

    [Header("시간이 줄어들수록 빨라지는 깜빡임")]
    [Tooltip("가장 빠를 때의 배속. 깜빡이기 시작할 때는 1배속이고, 시간이 줄어들수록 이 값까지 점점 빨라진다.")]
    [Min(1f)]
    [SerializeField] private float maxSpeedMultiplier = 2.5f;

    [Tooltip("남은 시간의 비율이 이 값이 되면 가장 빠르게 깜빡인다. 0.02이면 2%이다. Warning Ratio보다 작아야 한다.")]
    [Range(0f, 1f)]
    [SerializeField] private float maxSpeedRatio = 0.02f;

    private ScreenEdgeGraphic edge;

    // 현재 깜빡임의 진행도 (0 → 1)
    private float blinkProgress;

    private void Awake()
    {
        edge = GetComponent<ScreenEdgeGraphic>();

        // 화면 전체를 덮으므로 터치를 막지 않게 한다.
        edge.raycastTarget = false;
    }

    private void OnEnable()
    {
        StopBlink();
    }

    private void Update()
    {
        // 튜토리얼과 클리어, 게임 오버 창에서는 깜빡이지 않는다.
        if (game.State != GameState.Playing || score.ClearTimeRatio > warningRatio)
        {
            StopBlink();
            return;
        }

        blinkProgress = Mathf.Repeat(blinkProgress + Time.deltaTime * GetSpeedMultiplier() / blinkDuration, 1f);

        // 투명 → 선명 → 투명으로 부드럽게 이어진다. 인스펙터에서 정한 색은 바꾸지 않는다.
        float alpha = (1f - Mathf.Cos(blinkProgress * 2f * Mathf.PI)) * 0.5f;
        edge.canvasRenderer.SetAlpha(alpha * maxAlpha);
    }

    // 깜빡이기 시작하는 비율에서 1배속, maxSpeedRatio에서 최대 배속이 되도록 고르게 올린다.
    private float GetSpeedMultiplier()
    {
        float urgency = Mathf.InverseLerp(warningRatio, maxSpeedRatio, score.ClearTimeRatio);
        return Mathf.Lerp(1f, maxSpeedMultiplier, urgency);
    }

    private void StopBlink()
    {
        blinkProgress = 0f;
        edge.canvasRenderer.SetAlpha(0f);
    }
}
