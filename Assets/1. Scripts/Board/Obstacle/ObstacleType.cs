/// <summary>패에 붙는 방해요소의 종류. 패 1장에는 1개만 붙을 수 있다.</summary>
public enum ObstacleType
{
    None,

    /// <summary>이웃 패가 빠져 깨질 때까지 고를 수 없다.</summary>
    Ice,

    /// <summary>그림만 가린다. 고를 수 있으며, 고르면 걷힌다.</summary>
    Cloud
}
