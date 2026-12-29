using System;
using UnityEngine;

/// <summary>콤보 수와 유지 시간을 관리한다. 매치, 아이템 사용, 연출은 이벤트로만 전달받는다.</summary>
public class ComboManager : MonoBehaviour
{
    [SerializeField] private GameRuleSO gameRule;
    [SerializeField] private TrayManager tray;
    [SerializeField] private ItemManager item;

    [Header("연출 신호")]
    [SerializeField] private TrayView trayView;
    [SerializeField] private BoardView boardView;
    [SerializeField] private MatchEffectView matchEffectView;

    [Tooltip("얼음과 구름 이펙트. 비워 두면 이펙트 중에도 콤보 시간이 흐른다.")]
    [SerializeField] private ObstacleView obstacleView;

    [Tooltip("별자리 파츠 이펙트. 비워 두면 이펙트 중에도 콤보 시간이 흐른다.")]
    [SerializeField] private PartEffectView partEffectView;

    // 재생 중인 연출 수. 연출이 겹칠 수 있으므로 모두 끝났을 때만 타이머를 재개한다.
    private int playingEffectCount;
    private float remainingTime;

    public int Combo { get; private set; }

    /// <summary>true이면 콤보 유지 시간이 흐르지 않는다. 튜토리얼에서 사용한다.</summary>
    public bool IsTimerPaused { get; set; }

    /// <summary>패 이동, 매치, 보드 생성 등의 연출이 재생 중인지 여부</summary>
    public bool IsEffectPlaying => playingEffectCount > 0;

    /// <summary>매치로 콤보가 오르면 발생한다. (이번 매치를 포함한 콤보)</summary>
    public event Action<int> Increased;

    /// <summary>콤보가 오르거나 리셋되면 발생한다. 화면 표시에 사용한다.</summary>
    public event Action<int> Changed;

    private void OnEnable()
    {
        tray.Matched += HandleMatched;
        item.ItemUsed += ResetCombo;
        trayView.EffectStarted += HandleEffectStarted;
        trayView.EffectFinished += HandleEffectFinished;
        boardView.EffectStarted += HandleEffectStarted;
        boardView.EffectFinished += HandleEffectFinished;
        matchEffectView.EffectStarted += HandleEffectStarted;
        matchEffectView.EffectFinished += HandleEffectFinished;

        if (obstacleView != null)
        {
            obstacleView.EffectStarted += HandleEffectStarted;
            obstacleView.EffectFinished += HandleEffectFinished;
        }

        if (partEffectView != null)
        {
            partEffectView.EffectStarted += HandleEffectStarted;
            partEffectView.EffectFinished += HandleEffectFinished;
        }
    }

    private void OnDisable()
    {
        tray.Matched -= HandleMatched;
        item.ItemUsed -= ResetCombo;
        trayView.EffectStarted -= HandleEffectStarted;
        trayView.EffectFinished -= HandleEffectFinished;
        boardView.EffectStarted -= HandleEffectStarted;
        boardView.EffectFinished -= HandleEffectFinished;
        matchEffectView.EffectStarted -= HandleEffectStarted;
        matchEffectView.EffectFinished -= HandleEffectFinished;

        if (obstacleView != null)
        {
            obstacleView.EffectStarted -= HandleEffectStarted;
            obstacleView.EffectFinished -= HandleEffectFinished;
        }

        if (partEffectView != null)
        {
            partEffectView.EffectStarted -= HandleEffectStarted;
            partEffectView.EffectFinished -= HandleEffectFinished;
        }

        playingEffectCount = 0;
    }

    private void Update()
    {
        if (Combo == 0 || IsTimerPaused || IsEffectPlaying)
        {
            return;
        }

        remainingTime -= Time.deltaTime;
        if (remainingTime <= 0f)
        {
            ResetCombo();
        }
    }

    /// <summary>콤보를 0으로 되돌린다. 스테이지를 시작할 때도 호출한다.</summary>
    public void ResetCombo()
    {
        if (Combo == 0)
        {
            return;
        }

        Debug.Log($"[콤보] 리셋: {Combo}콤보에서 종료");
        Combo = 0;
        Changed?.Invoke(Combo);
    }

    private void HandleMatched(Panel trayPanel, Panel enteredPanel)
    {
        Combo++;
        remainingTime = gameRule.ComboDuration;
        Increased?.Invoke(Combo);
        Changed?.Invoke(Combo);
    }

    private void HandleEffectStarted()
    {
        playingEffectCount++;
    }

    private void HandleEffectFinished()
    {
        playingEffectCount = Mathf.Max(0, playingEffectCount - 1);
    }
}
