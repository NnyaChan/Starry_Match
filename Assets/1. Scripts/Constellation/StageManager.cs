using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>별자리 에셋을 모두 모아 진행 순서와 현재 스테이지를 관리한다. 별자리 1개가 스테이지 1개이다.</summary>
public class StageManager : MonoBehaviour
{
    [Tooltip("진행할 별자리 에셋. 위에서부터 순서대로 진행하며, 에셋 1개에 별자리가 여러 개면 그 배열 순서도 따른다.")]
    [SerializeField] private ConstellationSO[] constellationAssets = Array.Empty<ConstellationSO>();

    // 모든 에셋의 별자리를 진행 순서대로 펼친 목록
    private readonly List<ConstellationData> stages = new List<ConstellationData>();

    private int stageIndex;

    /// <summary>현재 스테이지 번호 (1부터 시작)</summary>
    public int StageNumber => stageIndex + 1;

    private void Awake()
    {
        foreach (ConstellationSO asset in constellationAssets)
        {
            if (asset == null)
            {
                Debug.LogWarning("[스테이지] 비어 있는 별자리 에셋을 건너뜁니다.", this);
                continue;
            }

            stages.AddRange(asset.Constellations);
        }
    }

    /// <summary>첫 별자리로 되돌린다. 새 게임을 시작할 때 호출한다.</summary>
    public void ResetToFirst()
    {
        stageIndex = 0;
    }

    /// <summary>현재 별자리를 가져온다. 등록된 별자리가 없으면 false를 반환한다.</summary>
    public bool TryGetCurrent(out ConstellationData constellation)
    {
        if (stageIndex < stages.Count)
        {
            constellation = stages[stageIndex];
            return true;
        }

        constellation = default;
        return false;
    }

    /// <summary>다음 별자리로 바꾼다. 현재가 마지막 별자리이면 바꾸지 않고 false를 반환한다.</summary>
    public bool TryMoveNext()
    {
        if (stageIndex + 1 >= stages.Count)
        {
            return false;
        }

        stageIndex++;
        return true;
    }
}
