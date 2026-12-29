using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>아이템(패 섞기, 되돌리기)의 사용 가능 여부와 사용 횟수를 관리한다. 수량 제한은 없다.</summary>
public class ItemManager : MonoBehaviour
{
    [SerializeField] private BoardManager board;
    [SerializeField] private TrayManager tray;

    /// <summary>현재 스테이지에서 아이템을 사용한 횟수. 별자리 완성 점수에 사용한다.</summary>
    public int UseCount { get; private set; }

    /// <summary>아이템이 실제로 적용되면 발생한다. 무효 처리된 사용은 알리지 않는다. 콤보 리셋에서 구독한다.</summary>
    public event Action ItemUsed;

    /// <summary>보드에 남은 패의 종류를 섞는다. 패 섞기 버튼의 OnClick에 연결한다.</summary>
    public void UseShuffle()
    {
        if (!board.IsInputEnabled)
        {
            return;
        }

        List<PanelSO> trayPanels = new List<PanelSO>(tray.Panels.Count);
        foreach (Panel panel in tray.Panels)
        {
            trayPanels.Add(panel.Data);
        }

        if (!board.ShufflePanels(trayPanels, trayPanels.Count >= tray.Capacity))
        {
            Debug.Log("[아이템] 패 섞기 무효: 보드에 남은 패가 없습니다.");
            return;
        }

        CompleteUse("패 섞기");
    }

    /// <summary>트레이의 마지막 패를 보드로 되돌린다. 되돌리기 버튼의 OnClick에 연결한다.</summary>
    public void UseUndo()
    {
        if (!board.IsInputEnabled)
        {
            return;
        }

        // 매치된 패는 고르는 즉시 트레이에서 빠지므로 되돌리기 대상이 되지 않는다.
        if (!tray.TryTakeLast(out Panel panel))
        {
            Debug.Log("[아이템] 되돌리기 무효: 트레이에 되돌릴 패가 없습니다.");
            return;
        }

        board.ReturnPanel(panel);
        CompleteUse("되돌리기");
    }

    /// <summary>사용 횟수를 초기화한다. 스테이지를 시작할 때 호출한다.</summary>
    public void ResetUseCount()
    {
        UseCount = 0;
    }

    private void CompleteUse(string itemName)
    {
        UseCount++;
        Debug.Log($"[아이템] {itemName} 사용, 누적 {UseCount}회");
        ItemUsed?.Invoke();
    }
}
