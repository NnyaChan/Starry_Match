using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>대사 1줄. 표정은 줄마다 정한다.</summary>
[Serializable]
public struct DialogueLine
{
    [Tooltip("대사 코드. 튜토리얼은 101~999, 스테이지 클리어는 스테이지 번호 × 1000 + 1부터 쓴다. (예: 1스테이지 1001)")]
    [SerializeField] private int code;

    [SerializeField] private string characterName;

    [Tooltip("이 대사에서 보여 줄 표정. Neutral은 이미지이고, 나머지는 같은 이름의 애니메이션을 1번 재생한 뒤 Neutral로 돌아간다.")]
    [SerializeField] private CharacterExpression expression;

    [TextArea(2, 4)]
    [SerializeField] private string text;

    [Tooltip("대사와 함께 보여 줄 안내 이미지 (얼음, 구름 등). 비워 두면 표시하지 않는다.")]
    [SerializeField] private Sprite guideSprite;

    public int Code => code;
    public string CharacterName => characterName;
    public CharacterExpression Expression => expression;
    public string Text => text;
    public Sprite GuideSprite => guideSprite;
}

/// <summary>게임에서 쓰는 대사 목록. 시작 코드와 끝 코드로 범위를 지정해 꺼내 쓴다.</summary>
[CreateAssetMenu(fileName = "DialogueList", menuName = "Sheep Match/Dialogue List")]
public class DialogueSO : ScriptableObject
{
    [Tooltip("대사 목록. 위에서부터 순서대로 출력한다.")]
    [SerializeField] private DialogueLine[] lines = Array.Empty<DialogueLine>();

    /// <summary>코드가 시작 코드 이상, 끝 코드 이하인 대사를 목록 순서대로 반환한다.</summary>
    public List<DialogueLine> GetLines(int startCode, int endCode)
    {
        List<DialogueLine> found = new List<DialogueLine>();
        foreach (DialogueLine line in lines)
        {
            if (line.Code >= startCode && line.Code <= endCode)
            {
                found.Add(line);
            }
        }

        return found;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        HashSet<int> registered = new HashSet<int>();
        foreach (DialogueLine line in lines)
        {
            // 값을 입력하기 전의 새 줄은 검증하지 않는다.
            if (line.Code != 0 && !registered.Add(line.Code))
            {
                Debug.LogWarning($"[대사] {name}: 코드 {line.Code}이(가) 중복 등록되었습니다.", this);
            }
        }
    }
#endif
}
