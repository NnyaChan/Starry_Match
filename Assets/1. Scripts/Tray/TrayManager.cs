using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>트레이에 담긴 패를 관리하고 매치와 칸 초과를 판정한다.</summary>
public class TrayManager : MonoBehaviour
{
    [SerializeField] private GameRuleSO gameRule;

    // 들어온 순서대로 담는다. 마지막 패가 되돌리기 대상이다.
    private readonly List<Panel> panels = new List<Panel>();

    public IReadOnlyList<Panel> Panels => panels;
    public int Capacity => gameRule.TrayCapacity;

    /// <summary>담긴 패가 바뀌면 발생한다.</summary>
    public event Action Changed;

    /// <summary>동일 타입 2장이 제거되면 발생한다. (트레이에 있던 패, 새로 들어온 패)
    /// 두 패는 이미 목록에서 빠진 상태이며, 연출과 파괴는 TrayView가 맡는다.</summary>
    public event Action<Panel, Panel> Matched;

    /// <summary>매치 판정 후에도 칸 수를 초과하면 발생한다.</summary>
    public event Action Overflowed;

    /// <summary>패를 담는다. 매치를 먼저 판정하고, 매치가 없을 때만 칸 수를 판정한다.</summary>
    public void AddPanel(Panel panel)
    {
        int matchIndex = panels.FindIndex(other => other.Data == panel.Data);
        if (matchIndex >= 0)
        {
            RemoveMatch(matchIndex, panel);
            return;
        }

        panels.Add(panel);
        Changed?.Invoke();

        if (panels.Count > Capacity)
        {
            Debug.Log($"[트레이] 칸 초과: {panels.Count}/{Capacity}");
            Overflowed?.Invoke();
        }
    }

    /// <summary>마지막 패를 꺼낸다. 꺼낼 패가 없으면 false를 반환한다. 되돌리기에서 사용한다.</summary>
    public bool TryTakeLast(out Panel panel)
    {
        if (panels.Count == 0)
        {
            panel = null;
            return false;
        }

        int lastIndex = panels.Count - 1;
        panel = panels[lastIndex];
        panels.RemoveAt(lastIndex);
        Changed?.Invoke();
        return true;
    }

    /// <summary>담긴 패를 모두 제거한다. 재시작과 스테이지 전환에서 사용한다.</summary>
    public void Clear()
    {
        foreach (Panel panel in panels)
        {
            Destroy(panel.gameObject);
        }

        panels.Clear();
        Changed?.Invoke();
    }

    private void RemoveMatch(int matchIndex, Panel enteredPanel)
    {
        Panel trayPanel = panels[matchIndex];
        panels.RemoveAt(matchIndex);

        Debug.Log($"[트레이] 매치: {enteredPanel.Data.PanelName}, 남은 패 {panels.Count}/{Capacity}");
        Matched?.Invoke(trayPanel, enteredPanel);
        Changed?.Invoke();
    }
}
