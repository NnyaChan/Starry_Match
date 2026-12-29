using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

/// <summary>패널 프리팹의 표시와 클릭 알림을 담당한다. 선택 가능 여부는 외부에서 판정해 전달한다.</summary>
[RequireComponent(typeof(SortingGroup), typeof(BoxCollider2D))]
public class Panel : MonoBehaviour, IPointerClickHandler
{
    // 터지는 연출의 모양. 전체 시간 중 앞부분에서 부풀고, 나머지 시간에 조각이 흩어진다.
    private const float BurstSwellRatio = 0.25f;
    private const float BurstVanishRatio = 0.5f;
    private const float BurstSwellScale = 1.2f;
    private const float BurstVanishScale = 1.6f;
    private const float ShardMinScale = 0.15f;
    private const float ShardMaxScale = 0.3f;
    private const float ShardMinDistanceRatio = 0.4f;
    private const float ShardMaxRotation = 360f;

    // 조각이 배경, 아이콘, 방해요소보다 위에 그려지도록 하는 정렬 순서
    private const int ShardSortingOrder = 3;

    // 구름이 있는 패의 정렬 순서. 보드의 어떤 층보다 낮지 않고, 이동 중인 패보다는 아래이다.
    private const int CloudSortingOrder = BoardConfigSO.MaxLayerCount - 1;

    [SerializeField] private SpriteRenderer background;
    [SerializeField] private SpriteRenderer icon;

    [Tooltip("별자리 패널의 배경 이미지. 일반 패널은 Background에 넣어 둔 이미지를 쓴다. 비워 두면 별자리 패널도 같은 이미지를 쓴다.")]
    [SerializeField] private Sprite constellationBackground;

    [Tooltip("선택할 수 없는 맨 위층 패에 곱할 색상. 중간층은 맨 아래층 색상과의 사이 값을 쓴다.")]
    [SerializeField] private Color upperBlockedColor = new Color(0.7f, 0.7f, 0.7f, 1f);

    [Tooltip("선택할 수 없는 맨 아래층 패에 곱할 색상")]
    [SerializeField] private Color lowerBlockedColor = new Color(0.45f, 0.45f, 0.45f, 1f);

    [Header("방해요소")]
    [Tooltip("얼음과 구름을 표시할 자식 오브젝트. 정렬 순서는 Icon보다 커야 한다.")]
    [SerializeField] private SpriteRenderer obstacle;

    [Tooltip("이웃 패가 0, 1, 2방향 사라졌을 때의 얼음 이미지 (순서대로 3장)")]
    [SerializeField] private Sprite[] iceSprites = Array.Empty<Sprite>();

    [Tooltip("패를 덮는 구름 이미지")]
    [SerializeField] private Sprite cloudSprite;

    // 프리팹의 Background에 들어 있던 이미지. 일반 패널의 배경으로 쓴다.
    private Sprite normalBackground;
    private Color backgroundColor;
    private Color iconColor;

    // 선택할 수 없을 때 곱할 색상. 위층일수록 밝다.
    private Color blockedColor;

    // 선택 가능 여부에 따라 곱할 색상과, 나타나는 연출에서 쓰는 투명도
    private Color tint = Color.white;
    private float alpha = 1f;

    // 구름이 옆 패에 잘리지 않도록 정렬 순서를 올린 상태인지 여부
    private bool isRaised;

    public PanelSO Data { get; private set; }
    public BoardSlot Slot { get; private set; }
    public bool IsSelectable { get; private set; }

    /// <summary>위층 패에 가려져 있는지 여부</summary>
    public bool IsCovered { get; private set; }

    /// <summary>패에 붙은 방해요소. 패 종류를 섞어도 그대로 남는다.</summary>
    public ObstacleType Obstacle { get; private set; }

    /// <summary>패 배경의 가로세로 크기 (배율 1 기준). 보드 간격과 트레이 배율을 계산할 때 사용한다.</summary>
    public Vector2 Size { get; private set; }

    /// <summary>패를 누르면 발생한다. 선택 가능 여부는 받는 쪽에서 확인한다.</summary>
    public event Action<Panel> Clicked;

    private void Awake()
    {
        normalBackground = background.sprite;
        backgroundColor = background.color;
        iconColor = icon.color;

        // 배경 이미지의 크기가 바뀌어도 클릭 영역이 어긋나지 않도록 맞춘다.
        Size = Vector2.Scale(background.sprite.bounds.size, background.transform.localScale);
        GetComponent<BoxCollider2D>().size = Size;
    }

    public void Initialize(PanelSO data, BoardSlot slot, int layerCount)
    {
        Slot = slot;
        float height = Mathf.InverseLerp(0, layerCount - 1, slot.Layer);
        blockedColor = Color.Lerp(lowerBlockedColor, upperBlockedColor, height);
        ResetSortingOrder();
        SetData(data);
    }

    /// <summary>패 종류를 바꾼다. 패 섞기에서도 사용한다.</summary>
    public void SetData(PanelSO data)
    {
        Data = data;
        icon.sprite = data.Icon;
        background.sprite = GetBackground(data.Category);
        name = $"Panel_{data.name}_{Slot}";
    }

    public void SetSortingOrder(int sortingOrder)
    {
        isRaised = false;
        GetComponent<SortingGroup>().sortingOrder = sortingOrder;
    }

    /// <summary>정렬 순서를 보드의 층에 맞게 되돌린다. 구름이 있는 패는 보드의 다른 패보다 위에 그린다.</summary>
    public void ResetSortingOrder()
    {
        bool shouldRaise = ShouldRaise();
        SetSortingOrder(shouldRaise ? CloudSortingOrder : Slot.Layer);
        isRaised = shouldRaise;
    }

    /// <summary>
    /// 배경과 아이콘이 커지며 나타나는 연출을 재생한다.
    /// 루트는 건드리지 않으므로 재생 중에 패를 골라도 이동 연출과 충돌하지 않는다.
    /// </summary>
    public void PlayAppear(float duration, Ease ease)
    {
        PlayAppear(background.transform, duration, ease);
        PlayAppear(icon.transform, duration, ease);
    }

    /// <summary>
    /// 패 전체의 크기를 부모 기준 배율로 바꾼다. 트레이에 들어가거나 보드로 돌아올 때 사용한다.
    /// 이동 연출을 중단해도 크기 연출은 이어지도록 대상을 transform이 아닌 Panel로 지정한다.
    /// </summary>
    public void PlayResize(float scale, float duration, Ease ease)
    {
        DOTween.Kill(this);
        transform.DOScale(scale, duration)
            .SetEase(ease)
            .SetTarget(this)
            .SetLink(gameObject);
    }

    /// <summary>false이면 클릭을 받지 않고, 뒤에 있는 패가 대신 눌린다.</summary>
    public void SetClickable(bool isClickable)
    {
        GetComponent<Collider2D>().enabled = isClickable;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        Clicked?.Invoke(this);
    }

    public void SetSelectable(bool isSelectable, bool isCovered)
    {
        IsSelectable = isSelectable;
        IsCovered = isCovered;
        RefreshRaised();
        tint = isSelectable ? Color.white : blockedColor;
        ApplyColor();
    }

    /// <summary>방해요소를 붙이거나 뗀다. 구름이 있는 동안에는 아이콘을 숨긴다.</summary>
    public void SetObstacle(ObstacleType type)
    {
        Obstacle = type;
        icon.enabled = type != ObstacleType.Cloud;
        RefreshRaised();

        switch (type)
        {
            case ObstacleType.Ice:
                SetIceStage(0);
                break;
            case ObstacleType.Cloud:
                SetObstacleSprite(cloudSprite);
                break;
            default:
                SetObstacleSprite(null);
                break;
        }

        ApplyColor();
    }

    /// <summary>사라진 방향의 수에 맞는 얼음 이미지로 바꾼다.</summary>
    public void SetIceStage(int removedSideCount)
    {
        SetObstacleSprite(removedSideCount < iceSprites.Length ? iceSprites[removedSideCount] : null);
    }

    /// <summary>투명한 상태에서 서서히 나타나는 연출을 재생한다. 보드가 새로 생길 때 사용한다.</summary>
    public void PlayFadeIn(float duration, Ease ease)
    {
        SetAlpha(0f);
        DOTween.To(() => alpha, SetAlpha, 1f, duration)
            .SetEase(ease)
            .SetLink(gameObject);
    }

    /// <summary>
    /// 패가 부풀었다가 조각으로 흩어지는 연출을 재생하고, 끝나면 패를 파괴한다. 별자리를 완성했을 때 사용한다.
    /// </summary>
    public void PlayBurst(float duration, int shardCount, float shardDistance)
    {
        // 섞기 연출 중이었다면 원래 크기로 맞춘 뒤 시작한다. 어둡던 패도 밝게 터진다.
        background.transform.DOKill(true);
        icon.transform.DOKill(true);
        tint = Color.white;
        SetObstacle(ObstacleType.None);

        Vector3 backgroundScale = background.transform.localScale;
        Vector3 iconScale = icon.transform.localScale;
        float swellDuration = duration * BurstSwellRatio;
        float scatterDuration = duration - swellDuration;
        float vanishDuration = scatterDuration * BurstVanishRatio;

        // 루트의 크기를 바꾸면 조각까지 함께 커지므로 배경과 아이콘만 바꾼다.
        DOTween.Sequence()
            .Append(background.transform.DOScale(backgroundScale * BurstSwellScale, swellDuration))
            .Join(icon.transform.DOScale(iconScale * BurstSwellScale, swellDuration))
            .AppendCallback(() => SpawnShards(scatterDuration, shardCount, shardDistance))
            .Append(background.transform.DOScale(backgroundScale * BurstVanishScale, vanishDuration))
            .Join(icon.transform.DOScale(iconScale * BurstVanishScale, vanishDuration))
            .Join(DOTween.To(() => alpha, SetAlpha, 0f, vanishDuration))
            .AppendInterval(scatterDuration - vanishDuration)
            .SetLink(gameObject)
            .OnComplete(() => Destroy(gameObject));
    }

    // 패의 배경 이미지를 작게 줄인 조각을 사방으로 날린다. 조각은 패의 자식이므로 패와 함께 파괴된다.
    private void SpawnShards(float duration, int count, float distance)
    {
        for (int i = 0; i < count; i++)
        {
            SpriteRenderer shard = new GameObject("Shard").AddComponent<SpriteRenderer>();
            shard.gameObject.layer = gameObject.layer;
            shard.sprite = background.sprite;
            shard.sharedMaterial = background.sharedMaterial;
            shard.color = backgroundColor;
            shard.sortingLayerID = background.sortingLayerID;
            shard.sortingOrder = ShardSortingOrder;

            Transform shardTransform = shard.transform;
            shardTransform.SetParent(transform, false);
            shardTransform.localScale = background.transform.localScale * Random.Range(ShardMinScale, ShardMaxScale);

            // 방향을 고르게 나눈 뒤 조금씩 흩뜨려 한쪽으로 몰리지 않게 한다.
            float angle = (i + Random.value) / count * Mathf.PI * 2f;
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
            float flyDistance = Size.y * distance * Random.Range(ShardMinDistanceRatio, 1f);
            Vector3 rotation = new Vector3(0f, 0f, Random.Range(-ShardMaxRotation, ShardMaxRotation));

            shardTransform.DOLocalMove(direction * flyDistance, duration).SetEase(Ease.OutCubic).SetLink(shard.gameObject);
            shardTransform.DOLocalRotate(rotation, duration, RotateMode.FastBeyond360).SetLink(shard.gameObject);

            Color endColor = backgroundColor;
            endColor.a = 0f;
            DOTween.To(() => shard.color, value => shard.color = value, endColor, duration)
                .SetEase(Ease.InQuad)
                .SetLink(shard.gameObject);
        }
    }

    private Sprite GetBackground(PanelCategory category)
    {
        return category == PanelCategory.Constellation && constellationBackground != null
            ? constellationBackground
            : normalBackground;
    }

    // 되돌리기로 위층 패가 돌아와 가려지면 구름도 그 패의 아래로 내려간다.
    private bool ShouldRaise()
    {
        return Obstacle == ObstacleType.Cloud && !IsCovered;
    }

    // 상태가 바뀔 때만 적용해 이동 중인 패의 정렬 순서를 건드리지 않는다.
    private void RefreshRaised()
    {
        if (isRaised != ShouldRaise())
        {
            ResetSortingOrder();
        }
    }

    private void SetObstacleSprite(Sprite sprite)
    {
        if (obstacle != null)
        {
            obstacle.sprite = sprite;
        }
    }

    private void SetAlpha(float value)
    {
        alpha = value;
        ApplyColor();
    }

    private void ApplyColor()
    {
        Color color = tint;
        color.a *= alpha;
        background.color = backgroundColor * color;
        icon.color = iconColor * color;

        if (obstacle != null)
        {
            // 얼음 패는 항상 어두우므로, 얼음 이미지는 위층에 가려졌을 때만 어둡게 한다.
            Color obstacleColor = Obstacle == ObstacleType.Ice && !IsCovered ? Color.white : tint;
            obstacleColor.a *= alpha;
            obstacle.color = obstacleColor;
        }
    }

    private void PlayAppear(Transform target, float duration, Ease ease)
    {
        // 연속으로 섞어도 원래 크기를 잃지 않도록 이전 연출을 끝낸 뒤 시작한다.
        target.DOKill(true);
        target.DOScale(Vector3.zero, duration)
            .From()
            .SetEase(ease)
            .SetLink(gameObject);
    }
}
