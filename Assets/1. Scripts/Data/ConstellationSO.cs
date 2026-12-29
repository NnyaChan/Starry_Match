using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>별자리를 이루는 파츠 1개 (예: 양자리의 몸통, 뿔, 털).</summary>
[Serializable]
public struct ConstellationPart
{
    [SerializeField] private string partName;

    [Tooltip("이 파츠에 대응하는 별자리 패널")]
    [SerializeField] private PanelSO panel;

    [Tooltip("활성화에 필요한 매칭 횟수 (1쌍 제거 = 1회)")]
    [Min(1)]
    [SerializeField] private int requiredMatchCount;

    [SerializeField] private Sprite inactiveSprite;
    [SerializeField] private Sprite activeSprite;

    public string PartName => partName;
    public PanelSO Panel => panel;
    public int RequiredMatchCount => requiredMatchCount;
    public Sprite InactiveSprite => inactiveSprite;
    public Sprite ActiveSprite => activeSprite;
}

/// <summary>별자리 1개 = 스테이지 1개의 데이터.</summary>
[Serializable]
public struct ConstellationData
{
    [SerializeField] private string constellationName;

    [Tooltip("이 스테이지에서 사용할 보드 구성")]
    [SerializeField] private BoardConfigSO boardConfig;

    [SerializeField] private ConstellationPart[] parts;

    [Tooltip("별자리를 완성했을 때 서서히 나타나는 별 이미지")]
    [SerializeField] private Sprite completeSprite;

    [Tooltip("점수창에서 보여줄 대사의 시작 코드. 0이면 빈 대화창이 나온다.")]
    [Min(0)]
    [SerializeField] private int clearDialogueStartCode;

    [Tooltip("출력할 대사의 끝 코드 (이 코드까지 포함)")]
    [Min(0)]
    [SerializeField] private int clearDialogueEndCode;

    public string ConstellationName => constellationName;
    public BoardConfigSO BoardConfig => boardConfig;
    public IReadOnlyList<ConstellationPart> Parts => parts ?? Array.Empty<ConstellationPart>();
    public Sprite CompleteSprite => completeSprite;
    public int ClearDialogueStartCode => clearDialogueStartCode;
    public int ClearDialogueEndCode => clearDialogueEndCode;
}

/// <summary>전체 별자리 목록. 배열 순서대로 스테이지가 진행된다.</summary>
[CreateAssetMenu(fileName = "ConstellationList", menuName = "Sheep Match/Constellation List")]
public class ConstellationSO : ScriptableObject
{
    [SerializeField] private ConstellationData[] constellations = Array.Empty<ConstellationData>();

    public IReadOnlyList<ConstellationData> Constellations => constellations;

#if UNITY_EDITOR
    private void OnValidate()
    {
        ValidateData();
    }

    // 보드 구성만 수정했을 때는 자동 검증되지 않으므로 메뉴로도 실행할 수 있게 한다.
    [ContextMenu("데이터 검증")]
    private void ValidateData()
    {
        foreach (ConstellationData constellation in constellations)
        {
            ValidateConstellation(constellation);
        }
    }

    private void ValidateConstellation(ConstellationData constellation)
    {
        string label = constellation.ConstellationName;

        if (constellation.BoardConfig == null)
        {
            Warn($"'{label}'의 보드 구성이 비어 있습니다.");
        }

        if (constellation.Parts.Count == 0)
        {
            Warn($"'{label}'에 등록된 파츠가 없습니다.");
        }

        if (constellation.CompleteSprite == null)
        {
            Warn($"'{label}'의 완성 별 이미지가 비어 있습니다.");
        }

        HashSet<PanelSO> registered = new HashSet<PanelSO>();
        foreach (ConstellationPart part in constellation.Parts)
        {
            string partLabel = $"'{label}'의 '{part.PartName}' 파츠";

            if (part.RequiredMatchCount < 1)
            {
                Warn($"{partLabel}: 필요 매칭 횟수는 1 이상이어야 합니다.");
            }

            if (part.Panel == null)
            {
                Warn($"{partLabel}: 대응 패널이 비어 있습니다.");
                continue;
            }

            if (part.Panel.Category != PanelCategory.Constellation)
            {
                Warn($"{partLabel}: '{part.Panel.name}' 패널의 분류가 별자리가 아닙니다.");
            }

            if (!registered.Add(part.Panel))
            {
                Warn($"{partLabel}: '{part.Panel.name}' 패널이 다른 파츠와 중복됩니다.");
            }

            if (constellation.BoardConfig == null)
            {
                continue;
            }

            int pairCount = constellation.BoardConfig.GetPairCount(part.Panel);
            if (pairCount < part.RequiredMatchCount)
            {
                Warn($"{partLabel}: 보드에 든 패널({pairCount}쌍)이 필요 매칭 횟수({part.RequiredMatchCount}회)보다 적습니다.");
            }
        }
    }

    private void Warn(string message)
    {
        Debug.LogWarning($"[별자리] {name}: {message}", this);
    }
#endif
}
