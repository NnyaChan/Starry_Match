using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

/// <summary>트레이에 담긴 패의 배치와 이동·제거 연출을 담당한다. 판정은 하지 않는다.</summary>
public class TrayView : MonoBehaviour
{
    // 이동하는 패가 보드의 패보다 위에 그려지도록 하는 정렬 순서
    private const int TraySortingOrder = 10;
    private const int MatchedSortingOrder = 11;

    [SerializeField] private TrayManager tray;

    [Tooltip("트레이의 중심이 될 오브젝트. 담긴 패는 이 오브젝트의 자식이 된다.")]
    [SerializeField] private Transform trayRoot;

    [Tooltip("칸 중심 사이의 가로 간격 (trayRoot 기준)")]
    [Min(0f)]
    [SerializeField] private float slotSpacing = 0.4f;

    [Tooltip("칸에 들어간 패의 세로 크기 (trayRoot 기준). 보드의 패 크기가 바뀌어도 칸 안에서는 이 크기로 보인다.")]
    [Min(0f)]
    [SerializeField] private float slotPanelHeight = 0.55f;

    [Header("연출")]
    [Tooltip("패가 칸으로 이동하는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float moveDuration = 0.25f;

    [SerializeField] private Ease moveEase = Ease.OutQuad;

    [Tooltip("매치된 두 패가 작아지며 사라지는 시간(초)")]
    [Min(0f)]
    [SerializeField] private float vanishDuration = 0.15f;

    [SerializeField] private Ease vanishEase = Ease.InBack;

    // 화면에서 칸을 차지하는 패. 매치된 패는 사라지는 연출이 끝날 때까지 남는다.
    private readonly List<Panel> slotPanels = new List<Panel>();

    // 사라지는 중인 짝 (트레이에 있던 패 → 새로 들어온 패)
    private readonly Dictionary<Panel, Panel> vanishingPairs = new Dictionary<Panel, Panel>();

    // 두 패가 겹쳐져 사라지는 연출이 시작된 짝 (트레이에 있던 패)
    private readonly HashSet<Panel> overlappedPanels = new HashSet<Panel>();

    // 완전히 사라졌지만 매치 이펙트가 끝나기를 기다리며 칸을 차지하는 짝 (트레이에 있던 패)
    private readonly List<Panel> vanishedPanels = new List<Panel>();

    private bool isMatchEffectPlaying;

    // 패마다 이동 중인 목적지. 목적지가 같으면 이동을 다시 시작하지 않는다.
    private readonly Dictionary<Panel, Vector3> destinations = new Dictionary<Panel, Vector3>();

    /// <summary>패의 이동이나 매치 연출이 시작되면 발생한다. 연출마다 EffectFinished와 1번씩 짝을 이룬다.</summary>
    public event Action EffectStarted;

    /// <summary>패의 이동이나 매치 연출이 끝나거나 중단되면 발생한다.</summary>
    public event Action EffectFinished;

    /// <summary>매치된 두 패가 완전히 겹쳐지면 짝마다 1번 발생한다. (겹쳐진 패의 중앙, 월드 좌표)</summary>
    public event Action<Vector3> PairOverlapped;

    private void OnEnable()
    {
        tray.Matched += HandleMatched;
        tray.Changed += HandleChanged;
    }

    private void OnDisable()
    {
        tray.Matched -= HandleMatched;
        tray.Changed -= HandleChanged;
    }

    // 매치 이펙트가 모두 끝난 뒤에 사라진 짝의 칸을 비우고 남은 패를 정렬한다.
    private void Update()
    {
        if (!isMatchEffectPlaying && vanishedPanels.Count > 0)
        {
            ReleaseVanishedPanels();
        }
    }

    /// <summary>매치 이펙트의 재생 여부를 전달받는다. 재생 중에는 사라진 짝의 칸을 비워 둔 채 정렬을 미룬다.</summary>
    public void SetMatchEffectPlaying(bool isPlaying)
    {
        isMatchEffectPlaying = isPlaying;
    }

    // 새로 들어온 패가 짝 위로 이동한 뒤, 두 패가 함께 사라진다.
    private void HandleMatched(Panel trayPanel, Panel enteredPanel)
    {
        vanishingPairs.Add(trayPanel, enteredPanel);
        AttachToTray(enteredPanel, MatchedSortingOrder);
    }

    // 새로 들어온 패가 짝의 자리에 도착하면 호출된다. 사라지는 중에 칸이 당겨져 다시 도착한 경우는 무시한다.
    private void HandlePairOverlapped(Panel trayPanel, Panel enteredPanel)
    {
        if (!overlappedPanels.Add(trayPanel))
        {
            return;
        }

        EffectStarted?.Invoke();
        PairOverlapped?.Invoke(trayPanel.transform.position);

        DOTween.Sequence()
            .Append(trayPanel.transform.DOScale(Vector3.zero, vanishDuration).SetEase(vanishEase))
            .Join(enteredPanel.transform.DOScale(Vector3.zero, vanishDuration).SetEase(vanishEase))
            .SetLink(enteredPanel.gameObject)
            .OnComplete(() => vanishedPanels.Add(trayPanel))
            .OnKill(() => EffectFinished?.Invoke());
    }

    private void HandleChanged()
    {
        ReleaseMissingPanels();

        foreach (Panel panel in tray.Panels)
        {
            if (!slotPanels.Contains(panel))
            {
                slotPanels.Add(panel);
                AttachToTray(panel, TraySortingOrder);
            }
        }

        ArrangePanels();
    }

    // 되돌리기나 비우기로 트레이를 떠난 패는 더 이상 움직이지 않는다.
    private void ReleaseMissingPanels()
    {
        HashSet<Panel> trayPanels = new HashSet<Panel>(tray.Panels);
        for (int i = slotPanels.Count - 1; i >= 0; i--)
        {
            Panel panel = slotPanels[i];
            if (!trayPanels.Contains(panel) && !vanishingPairs.ContainsKey(panel))
            {
                slotPanels.RemoveAt(i);
                StopMove(panel);
            }
        }
    }

    private void ReleaseVanishedPanels()
    {
        foreach (Panel trayPanel in vanishedPanels)
        {
            Panel enteredPanel = vanishingPairs[trayPanel];
            vanishingPairs.Remove(trayPanel);
            overlappedPanels.Remove(trayPanel);
            slotPanels.Remove(trayPanel);
            StopMove(trayPanel);
            StopMove(enteredPanel);

            Destroy(trayPanel.gameObject);
            Destroy(enteredPanel.gameObject);
        }

        vanishedPanels.Clear();
        ArrangePanels();
    }

    private void AttachToTray(Panel panel, int sortingOrder)
    {
        panel.transform.SetParent(trayRoot, true);
        panel.SetSortingOrder(sortingOrder);
        panel.PlayResize(slotPanelHeight / panel.Size.y, moveDuration, moveEase);
    }

    private void ArrangePanels()
    {
        for (int i = 0; i < slotPanels.Count; i++)
        {
            Vector3 position = GetSlotPosition(i);
            MoveTo(slotPanels[i], position);

            if (vanishingPairs.TryGetValue(slotPanels[i], out Panel enteredPanel))
            {
                Panel trayPanel = slotPanels[i];
                MoveTo(enteredPanel, position, () => HandlePairOverlapped(trayPanel, enteredPanel));
            }
        }
    }

    private void MoveTo(Panel panel, Vector3 position, TweenCallback onArrived = null)
    {
        if (destinations.TryGetValue(panel, out Vector3 current) && current == position)
        {
            return;
        }

        StopMove(panel);
        destinations[panel] = position;
        EffectStarted?.Invoke();
        panel.transform.DOLocalMove(position, moveDuration)
            .SetEase(moveEase)
            .SetLink(panel.gameObject)
            .OnComplete(onArrived)
            .OnKill(() => EffectFinished?.Invoke());
    }

    private void StopMove(Panel panel)
    {
        destinations.Remove(panel);
        panel.transform.DOKill();
    }

    // 전체 칸의 중심이 trayRoot에 온다. 칸 수를 넘은 패는 마지막 칸의 오른쪽에 놓인다.
    private Vector3 GetSlotPosition(int index)
    {
        float offset = index - (tray.Capacity - 1) * 0.5f;
        return new Vector3(offset * slotSpacing, 0f, 0f);
    }
}
