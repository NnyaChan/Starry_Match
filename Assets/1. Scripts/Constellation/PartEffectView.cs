using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 별자리 파츠가 활성화되면 그 파츠 위에 이펙트를 1번 재생한다. 항상 켜져 있는 오브젝트에 붙인다.
/// 파츠가 Canvas에 있어 SpriteRenderer는 그 뒤에 가려지므로, Image를 만들어 이미지를 순서대로 바꾼다.
/// </summary>
public class PartEffectView : MonoBehaviour
{
    [SerializeField] private ConstellationManager constellation;
    [SerializeField] private ConstellationView constellationView;

    [Tooltip("이펙트 이미지. 재생할 순서대로 넣는다. 비워 두면 이펙트가 나오지 않는다.")]
    [SerializeField] private Sprite[] frames = Array.Empty<Sprite>();

    [Tooltip("1초에 보여 줄 이미지 수")]
    [Min(1f)]
    [SerializeField] private float frameRate = 12f;

    [Tooltip("이펙트의 가로세로 크기 (Canvas 기준)")]
    [SerializeField] private Vector2 effectSize = new Vector2(500f, 500f);

    private readonly List<Image> playingEffects = new List<Image>();

    /// <summary>이펙트가 시작되면 발생한다. 이펙트마다 EffectFinished와 1번씩 짝을 이룬다.</summary>
    public event Action EffectStarted;

    /// <summary>이펙트가 끝나거나 중단되면 발생한다.</summary>
    public event Action EffectFinished;

    private void OnEnable()
    {
        constellationView.PartShown += Play;
        constellation.StageBegan += HandleStageBegan;
    }

    private void OnDisable()
    {
        constellationView.PartShown -= Play;
        constellation.StageBegan -= HandleStageBegan;
        StopEffects();
    }

    // 홈으로 나갔다가 바로 다시 시작해도 이전 이펙트가 남지 않게 한다.
    private void HandleStageBegan(ConstellationData data)
    {
        StopEffects();
    }

    private void Play(Image partImage)
    {
        if (frames.Length == 0)
        {
            return;
        }

        Image effect = CreateEffect(partImage);
        playingEffects.Add(effect);
        EffectStarted?.Invoke();
        StartCoroutine(PlayFrames(effect));
    }

    private Image CreateEffect(Image partImage)
    {
        Image effect = new GameObject("PartEffect", typeof(RectTransform)).AddComponent<Image>();
        effect.gameObject.layer = partImage.gameObject.layer;
        effect.raycastTarget = false;
        effect.sprite = frames[0];

        // 마지막 자식이 되므로 모든 파츠보다 위에 그려진다.
        RectTransform effectTransform = effect.rectTransform;
        effectTransform.SetParent(partImage.transform.parent, false);
        effectTransform.sizeDelta = effectSize;
        effectTransform.position = GetVisibleCenter(partImage);
        return effect;
    }

    private IEnumerator PlayFrames(Image effect)
    {
        WaitForSeconds interval = new WaitForSeconds(1f / frameRate);
        foreach (Sprite frame in frames)
        {
            effect.sprite = frame;
            yield return interval;
        }

        Finish(effect);
    }

    private void StopEffects()
    {
        StopAllCoroutines();
        for (int i = playingEffects.Count - 1; i >= 0; i--)
        {
            Finish(playingEffects[i]);
        }
    }

    private void Finish(Image effect)
    {
        playingEffects.Remove(effect);

        // 씬이 닫힐 때는 이펙트가 먼저 파괴되었을 수 있다.
        if (effect != null)
        {
            Destroy(effect.gameObject);
        }

        EffectFinished?.Invoke();
    }

    // 파츠 이미지는 모두 같은 크기의 틀 안에 그려져 있으므로, 틀이 아니라 그림이 보이는 부분의 중심을 구한다.
    // 스프라이트의 Mesh Type이 Tight이면 정점이 그림의 외곽을 따라간다.
    private static Vector3 GetVisibleCenter(Image image)
    {
        Sprite sprite = image.sprite;
        Rect rect = image.rectTransform.rect;
        if (sprite == null || sprite.vertices.Length == 0)
        {
            return image.transform.TransformPoint(rect.center);
        }

        Vector2[] vertices = sprite.vertices;
        Vector2 min = vertices[0];
        Vector2 max = vertices[0];
        foreach (Vector2 vertex in vertices)
        {
            min = Vector2.Min(min, vertex);
            max = Vector2.Max(max, vertex);
        }

        // 정점은 피벗이 원점이므로, 이미지 전체에서의 비율(0~1)로 바꾼 뒤 화면의 틀에 맞춘다.
        Vector2 center = (min + max) * 0.5f * sprite.pixelsPerUnit + sprite.pivot;
        Vector2 ratio = new Vector2(center.x / sprite.rect.width, center.y / sprite.rect.height);
        return image.transform.TransformPoint(rect.min + Vector2.Scale(rect.size, ratio));
    }
}
