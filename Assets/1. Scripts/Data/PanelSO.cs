using UnityEngine;

/// <summary>패널 분류. 별자리 패널만 파츠 매칭 횟수에 반영된다.</summary>
public enum PanelCategory
{
    [InspectorName("일반")] Normal,
    [InspectorName("별자리")] Constellation
}

/// <summary>패널 1종의 데이터. 같은 에셋이면 동일 타입으로 취급한다.</summary>
[CreateAssetMenu(fileName = "Panel_", menuName = "Sheep Match/Panel")]
public class PanelSO : ScriptableObject
{
    [Tooltip("로그와 확인용 이름")]
    [SerializeField] private string panelName;

    [Tooltip("패널 배경 위에 표시할 아이콘")]
    [SerializeField] private Sprite icon;

    [Tooltip("일반 / 별자리 분류")]
    [SerializeField] private PanelCategory category;

    public string PanelName => panelName;
    public Sprite Icon => icon;
    public PanelCategory Category => category;
}
