using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>보드가 나타나는 연출, 보드로 돌아오는 패의 이동, 패 섞기, 남은 패가 터지는 연출을 담당한다. 판정은 하지 않는다.</summary>
public class BoardView : MonoBehaviour
{
    // 돌아오는 패가 보드의 패보다 위에 그려지도록 하는 정렬 순서
    private const int ReturningSortingOrder = 10;

    [SerializeField] private BoardManager board;

    [Header("보드 생성 연출")]
    [Tooltip("새 보드의 패가 투명한 상태에서 완전히 나타나는 시간(초). 이 동안에는 패와 아이템을 사용할 수 없다.")]
    [Min(0f)]
    [SerializeField] private float appearDuration = 0.6f;

    [SerializeField] private Ease appearEase = Ease.InOutSine;

    [Header("되돌리기 연출")]
    [Tooltip("패가 보드로 돌아오는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float returnDuration = 0.25f;

    [SerializeField] private Ease returnEase = Ease.OutQuad;

    [Header("패 섞기 연출")]
    [Tooltip("섞인 패가 커지며 나타나는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float shuffleDuration = 0.25f;

    [SerializeField] private Ease shuffleEase = Ease.OutBack;

    [Header("별자리 완성 연출")]
    [Tooltip("남은 패가 부풀었다가 조각으로 터져 사라지는 전체 시간(초)")]
    [Min(0f)]
    [SerializeField] private float burstDuration = 0.7f;

    [Tooltip("패 1장이 터질 때 튀어 나가는 조각 수")]
    [Min(0)]
    [SerializeField] private int burstShardCount = 6;

    [Tooltip("조각이 날아가는 최대 거리 (패의 세로 크기 기준 배수)")]
    [Min(0f)]
    [SerializeField] private float burstShardDistance = 1.5f;

    private Tween appearTween;

    /// <summary>연출이 시작되면 발생한다. 연출마다 EffectFinished와 1번씩 짝을 이룬다.</summary>
    public event Action EffectStarted;

    /// <summary>연출이 끝나거나 중단되면 발생한다.</summary>
    public event Action EffectFinished;

    private void OnEnable()
    {
        board.Built += HandleBuilt;
        board.PanelReturned += HandlePanelReturned;
        board.Shuffled += HandleShuffled;
        board.PanelsBurst += HandlePanelsBurst;
    }

    private void OnDisable()
    {
        board.Built -= HandleBuilt;
        board.PanelReturned -= HandlePanelReturned;
        board.Shuffled -= HandleShuffled;
        board.PanelsBurst -= HandlePanelsBurst;
        appearTween?.Kill();
    }

    // 모든 패가 함께 나타나고, 끝날 때까지 입력을 막는다. 중단되어도 입력은 다시 풀린다.
    private void HandleBuilt()
    {
        appearTween?.Kill();

        foreach (Panel panel in board.Panels)
        {
            panel.PlayFadeIn(appearDuration, appearEase);
        }

        board.IsAppearing = true;
        EffectStarted?.Invoke();
        appearTween = DOTween.Sequence()
            .AppendInterval(appearDuration)
            .SetLink(gameObject)
            .OnKill(FinishAppear);
    }

    private void FinishAppear()
    {
        appearTween = null;
        board.IsAppearing = false;
        EffectFinished?.Invoke();
    }

    // 이동 중에 패를 다시 고르면 TrayView가 이 이동을 중단하고 이어받는다.
    private void HandlePanelReturned(Panel panel, Vector3 localPosition)
    {
        EffectStarted?.Invoke();
        panel.SetSortingOrder(ReturningSortingOrder);
        panel.PlayResize(1f, returnDuration, returnEase);
        panel.transform.DOLocalMove(localPosition, returnDuration)
            .SetEase(returnEase)
            .SetLink(panel.gameObject)
            .OnComplete(panel.ResetSortingOrder)
            .OnKill(() => EffectFinished?.Invoke());
    }

    private void HandleShuffled()
    {
        foreach (Panel panel in board.Panels)
        {
            panel.PlayAppear(shuffleDuration, shuffleEase);
        }

        NotifyEffect(shuffleDuration);
    }

    // 모든 패가 동시에 터진다. 패는 연출이 끝나면 스스로 파괴된다.
    private void HandlePanelsBurst(IReadOnlyList<Panel> panels)
    {
        foreach (Panel panel in panels)
        {
            panel.PlayBurst(burstDuration, burstShardCount, burstShardDistance);
        }

        NotifyEffect(burstDuration);
    }

    // 패마다 따로 재생되는 연출은 전체 시간을 별도로 재서 시작과 끝을 알린다.
    private void NotifyEffect(float duration)
    {
        EffectStarted?.Invoke();
        DOTween.Sequence()
            .AppendInterval(duration)
            .SetLink(gameObject)
            .OnKill(() => EffectFinished?.Invoke());
    }
}
