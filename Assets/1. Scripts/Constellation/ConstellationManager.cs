using System;
using UnityEngine;

/// <summary>현재 별자리의 파츠별 매칭 횟수를 세고 활성화와 완성을 판정한다. 표시는 ConstellationView가 맡는다.</summary>
public class ConstellationManager : MonoBehaviour
{
    [SerializeField] private TrayManager tray;

    private ConstellationData current;

    // 파츠별 매칭 횟수. 순서는 현재 별자리의 파츠 배열과 같다.
    private int[] matchCounts = Array.Empty<int>();

    /// <summary>새 별자리를 시작하거나 재시작하면 발생한다. 모든 파츠는 비활성화 상태이다.</summary>
    public event Action<ConstellationData> StageBegan;

    /// <summary>파츠가 필요 매칭 횟수를 채우면 1번 발생한다. (파츠 배열의 순번)</summary>
    public event Action<int> PartActivated;

    /// <summary>모든 파츠가 활성화되면 1번 발생한다.</summary>
    public event Action Completed;

    private void OnEnable()
    {
        tray.Matched += HandleMatched;
    }

    private void OnDisable()
    {
        tray.Matched -= HandleMatched;
    }

    /// <summary>별자리를 처음 상태로 시작한다. 스테이지를 시작하거나 재시작할 때 호출한다.</summary>
    public void BeginStage(ConstellationData constellation)
    {
        current = constellation;
        matchCounts = new int[constellation.Parts.Count];
        StageBegan?.Invoke(constellation);
    }

    // 일반 패널과 이미 활성화된 파츠의 패널은 세지 않는다.
    private void HandleMatched(Panel trayPanel, Panel enteredPanel)
    {
        int index = FindPartIndex(enteredPanel.Data);
        if (index < 0 || IsActivated(index))
        {
            return;
        }

        matchCounts[index]++;
        ConstellationPart part = current.Parts[index];
        Debug.Log($"[별자리] {part.PartName} 매칭 {matchCounts[index]}/{part.RequiredMatchCount}");

        if (!IsActivated(index))
        {
            return;
        }

        PartActivated?.Invoke(index);

        if (IsCompleted())
        {
            Debug.Log($"[별자리] {current.ConstellationName} 완성");
            Completed?.Invoke();
        }
    }

    private int FindPartIndex(PanelSO panel)
    {
        for (int i = 0; i < matchCounts.Length; i++)
        {
            if (current.Parts[i].Panel == panel)
            {
                return i;
            }
        }

        return -1;
    }

    private bool IsActivated(int index)
    {
        return matchCounts[index] >= current.Parts[index].RequiredMatchCount;
    }

    private bool IsCompleted()
    {
        for (int i = 0; i < matchCounts.Length; i++)
        {
            if (!IsActivated(i))
            {
                return false;
            }
        }

        return true;
    }
}
