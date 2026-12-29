using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>씬에 배치된 파츠 이미지의 스프라이트를 활성화 상태에 맞게 바꾼다. 판정은 하지 않는다.</summary>
public class ConstellationView : MonoBehaviour
{
    [SerializeField] private ConstellationManager constellation;

    [Tooltip("씬에 배치한 파츠 이미지. 별자리 데이터의 파츠 배열과 같은 순서로 넣는다.")]
    [SerializeField] private Image[] partImages;

    private ConstellationData current;

    /// <summary>파츠가 활성화 이미지로 바뀐 직후에 발생한다. (바뀐 파츠 이미지) 이펙트는 PartEffectView가 맡는다.</summary>
    public event Action<Image> PartShown;

    private void OnEnable()
    {
        constellation.StageBegan += HandleStageBegan;
        constellation.PartActivated += HandlePartActivated;
    }

    private void OnDisable()
    {
        constellation.StageBegan -= HandleStageBegan;
        constellation.PartActivated -= HandlePartActivated;
    }

    private void HandleStageBegan(ConstellationData data)
    {
        current = data;

        if (partImages.Length < data.Parts.Count)
        {
            Debug.LogWarning($"[별자리] {data.ConstellationName}: 파츠 이미지({partImages.Length}개)가 파츠({data.Parts.Count}개)보다 적습니다.", this);
        }

        // 별자리마다 파츠 수가 다를 수 있으므로 남는 이미지는 숨긴다.
        for (int i = 0; i < partImages.Length; i++)
        {
            partImages[i].enabled = i < data.Parts.Count;
        }

        for (int i = 0; i < data.Parts.Count; i++)
        {
            SetSprite(i, data.Parts[i].InactiveSprite);
        }
    }

    private void HandlePartActivated(int index)
    {
        SetSprite(index, current.Parts[index].ActiveSprite);

        if (index < partImages.Length)
        {
            PartShown?.Invoke(partImages[index]);
        }
    }

    private void SetSprite(int index, Sprite sprite)
    {
        if (index < partImages.Length)
        {
            partImages[index].sprite = sprite;
        }
    }
}
