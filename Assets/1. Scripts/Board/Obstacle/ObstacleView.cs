using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>얼음이 깨지고 구름이 흩어지는 이펙트를 재생한다. 판정은 하지 않는다.</summary>
public class ObstacleView : MonoBehaviour
{
    private const int BaseLayer = 0;

    [SerializeField] private BoardManager board;
    [SerializeField] private PanelCloudManager cloud;

    [Header("이펙트 프리팹 (루트에 Animator 필요)")]
    [Tooltip("얼음이 깨질 때 1번 재생한다. 비워 두면 이펙트 없이 사라진다.")]
    [SerializeField] private Animator iceBreakEffect;

    [Tooltip("구름이 걷힐 때 1번 재생한다. 비워 두면 이펙트 없이 사라진다.")]
    [SerializeField] private Animator cloudScatterEffect;

    private readonly List<Animator> playingEffects = new List<Animator>();

    /// <summary>이펙트가 시작되면 발생한다. 이펙트마다 EffectFinished와 1번씩 짝을 이룬다.</summary>
    public event Action EffectStarted;

    /// <summary>이펙트가 끝나거나 중단되면 발생한다.</summary>
    public event Action EffectFinished;

    private void OnEnable()
    {
        board.IceBroken += HandleIceBroken;
        cloud.Scattered += HandleCloudScattered;
    }

    private void OnDisable()
    {
        board.IceBroken -= HandleIceBroken;
        cloud.Scattered -= HandleCloudScattered;

        StopAllCoroutines();
        for (int i = playingEffects.Count - 1; i >= 0; i--)
        {
            Finish(playingEffects[i]);
        }
    }

    private void HandleIceBroken(Vector3 position)
    {
        Play(iceBreakEffect, position);
    }

    private void HandleCloudScattered(Vector3 position)
    {
        Play(cloudScatterEffect, position);
    }

    private void Play(Animator prefab, Vector3 position)
    {
        if (prefab == null)
        {
            return;
        }

        Animator effect = Instantiate(prefab, position, prefab.transform.rotation);
        playingEffects.Add(effect);
        EffectStarted?.Invoke();
        StartCoroutine(WaitForEnd(effect));
    }

    // 반복 재생으로 설정된 애니메이션도 1번만 보여 준다.
    private IEnumerator WaitForEnd(Animator effect)
    {
        // 애니메이터가 갱신된 뒤부터 진행도를 확인한다.
        yield return null;

        while (effect != null && effect.GetCurrentAnimatorStateInfo(BaseLayer).normalizedTime < 1f)
        {
            yield return null;
        }

        Finish(effect);
    }

    private void Finish(Animator effect)
    {
        playingEffects.Remove(effect);
        if (effect != null)
        {
            Destroy(effect.gameObject);
        }

        EffectFinished?.Invoke();
    }
}
