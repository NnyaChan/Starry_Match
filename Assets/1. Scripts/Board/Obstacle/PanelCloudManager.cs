using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>패를 가리는 구름의 생성과 제거를 관리한다. 1쌍을 맞출 때마다 1턴으로 센다. 배경 구름(CloudView)과는 관계없다.</summary>
public class PanelCloudManager : MonoBehaviour
{
    [SerializeField] private BoardManager board;
    [SerializeField] private TrayManager tray;

    // 현재 스테이지에서 맞춘 쌍의 수
    private int turnCount;

    /// <summary>구름이 걷히면 발생한다. (구름이 있던 패의 월드 좌표) 흩어지는 연출은 ObstacleView가 맡는다.</summary>
    public event Action<Vector3> Scattered;

    private void OnEnable()
    {
        board.Built += HandleBuilt;
        board.PanelRemoved += HandlePanelRemoved;
        tray.Matched += HandleMatched;
    }

    private void OnDisable()
    {
        board.Built -= HandleBuilt;
        board.PanelRemoved -= HandlePanelRemoved;
        tray.Matched -= HandleMatched;
    }

    /// <summary>지정한 패에 구름을 붙인다. 튜토리얼에서 사용한다.</summary>
    public void AddCloud(Panel panel)
    {
        panel.SetObstacle(ObstacleType.Cloud);
    }

    // 스테이지를 시작하거나 재시작하면 보드가 새로 만들어지므로 턴 수도 함께 초기화한다.
    private void HandleBuilt()
    {
        turnCount = 0;
        for (int i = 0; i < board.CurrentConfig.CloudStartCount; i++)
        {
            AddRandomCloud(null);
        }
    }

    // 구름이 있는 패를 고르면 구름은 그 자리에서 흩어지고, 패는 기다리지 않고 트레이로 올라간다.
    private void HandlePanelRemoved(Panel panel)
    {
        if (panel.Obstacle == ObstacleType.Cloud)
        {
            Scatter(panel);
        }
    }

    // 제거와 생성이 겹치는 턴에는 제거를 먼저 한다.
    private void HandleMatched(Panel trayPanel, Panel enteredPanel)
    {
        BoardConfigSO config = board.CurrentConfig;
        if (config.CloudStartCount == 0)
        {
            return;
        }

        turnCount++;

        Panel clearedPanel = null;
        if (turnCount % config.CloudRemoveInterval == 0)
        {
            clearedPanel = RemoveRandomCloud();
        }

        if (turnCount % config.CloudAddInterval == 0)
        {
            AddRandomCloud(clearedPanel);
        }
    }

    // 구름이 없으면 null을 반환한다.
    private Panel RemoveRandomCloud()
    {
        Panel panel = PickRandom(candidate => candidate.Obstacle == ObstacleType.Cloud);
        if (panel != null)
        {
            Scatter(panel);
            Debug.Log($"[구름] {turnCount}턴: 1개 제거");
        }

        return panel;
    }

    // 위층에 가려진 패와 이미 방해요소가 있는 패에는 만들지 않는다. excluded는 이번 턴에 구름이 걷힌 패이다.
    private void AddRandomCloud(Panel excluded)
    {
        Panel panel = PickRandom(candidate =>
            candidate != excluded && candidate.Obstacle == ObstacleType.None && !candidate.IsCovered);
        if (panel == null)
        {
            Debug.Log("[구름] 구름을 만들 수 있는 패가 없습니다.");
            return;
        }

        panel.SetObstacle(ObstacleType.Cloud);
        Debug.Log($"[구름] {turnCount}턴: 1개 생성");
    }

    private Panel PickRandom(Predicate<Panel> match)
    {
        List<Panel> candidates = new List<Panel>();
        foreach (Panel panel in board.Panels)
        {
            if (match(panel))
            {
                candidates.Add(panel);
            }
        }

        return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
    }

    private void Scatter(Panel panel)
    {
        panel.SetObstacle(ObstacleType.None);
        Scattered?.Invoke(panel.transform.position);
    }
}
