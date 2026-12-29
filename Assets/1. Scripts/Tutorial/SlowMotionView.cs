using System.Collections;
using UnityEngine;

/// <summary>매치된 두 패가 겹쳐지는 순간 시간이 잠깐 느려지는 연출을 재생한다. 켜 둔 동안에만 동작한다.</summary>
public class SlowMotionView : MonoBehaviour
{
    private const float NormalTimeScale = 1f;

    [SerializeField] private TrayView trayView;

    [Tooltip("느려졌을 때의 시간 배율. 작을수록 느리다.")]
    [Range(0.05f, 1f)]
    [SerializeField] private float slowTimeScale = 0.25f;

    [Tooltip("느린 상태를 유지하는 실제 시간(초)")]
    [Min(0f)]
    [SerializeField] private float slowDuration = 0.4f;

    [Tooltip("원래 속도로 돌아오는 실제 시간(초)")]
    [Min(0f)]
    [SerializeField] private float recoverDuration = 0.3f;

    /// <summary>true인 동안에만 매치할 때 느려진다.</summary>
    public bool IsActive { get; set; }

    private void OnEnable()
    {
        trayView.PairOverlapped += HandlePairOverlapped;
    }

    private void OnDisable()
    {
        trayView.PairOverlapped -= HandlePairOverlapped;
        Stop();
    }

    /// <summary>연출을 중단하고 원래 속도로 되돌린다.</summary>
    public void Stop()
    {
        IsActive = false;
        StopAllCoroutines();
        Time.timeScale = NormalTimeScale;
    }

    private void HandlePairOverlapped(Vector3 position)
    {
        if (IsActive)
        {
            StopAllCoroutines();
            StartCoroutine(PlaySlow());
        }
    }

    private IEnumerator PlaySlow()
    {
        Time.timeScale = slowTimeScale;
        yield return new WaitForSecondsRealtime(slowDuration);

        for (float time = 0f; time < recoverDuration; time += Time.unscaledDeltaTime)
        {
            Time.timeScale = Mathf.Lerp(slowTimeScale, NormalTimeScale, time / recoverDuration);
            yield return null;
        }

        Time.timeScale = NormalTimeScale;
    }
}
