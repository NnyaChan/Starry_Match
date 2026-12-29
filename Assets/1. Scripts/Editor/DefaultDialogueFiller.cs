using UnityEditor;
using UnityEngine;

/// <summary>
/// 대사 에셋에 준비한 대사를 한 번에 채우는 에디터 전용 기능. 게임에는 포함되지 않는다.
/// 다른 코드에서 참조하지 않으므로, 대사를 채운 뒤에는 이 파일만 지워도 된다. 채운 대사는 에셋에 남는다.
/// 사용법: 대사 에셋의 인스펙터 오른쪽 위 ⋮ 메뉴 → 기본 대사 채우기
/// </summary>
public static class DefaultDialogueFiller
{
    private const string MenuPath = "CONTEXT/DialogueSO/기본 대사 채우기";
    private const string CharacterName = "아리";

    private static readonly (int Code, CharacterExpression Expression, string Text)[] Lines =
    {
        // 기본 매칭
        (101, CharacterExpression.Smile, "안녕! 나는 양 요정 아리야! 앞으로 나와 함께 별자리를 완성해 보자!"),
        (102, CharacterExpression.Neutral, "반짝이는 패가 보이지? 먼저 패 하나를 선택해 봐!"),
        (103, CharacterExpression.Neutral, "잘했어! 이제 방금 선택한 패와 똑같은 문양을 찾아봐!"),
        (104, CharacterExpression.Smile, "정답이야! 같은 문양의 패 2개를 맞추면 이렇게 사라져!"),

        // 고를 수 있는 패
        (201, CharacterExpression.Neutral, "모든 패를 마음대로 고를 수 있는 건 아니야!"),
        (202, CharacterExpression.Neutral, "다른 패에 가려져 있거나, 네 방향이 모두 막혀 있다면 선택할 수 없어."),
        (203, CharacterExpression.Smile, "가운데에 있는 패는 선택할 수 없지만, 이 패는 선택할 수 있어!"),
        (204, CharacterExpression.Neutral, "밝게 표시된 패를 선택해 봐!"),

        // 2층 구조와 별자리
        (301, CharacterExpression.Neutral, "우리 보드는 위층과 아래층, 두 개의 층으로 이루어져 있어!"),
        (302, CharacterExpression.Neutral, "위층 패가 아래층 패를 가리고 있으면 아래쪽 패는 선택할 수 없어."),
        (303, CharacterExpression.Smile, "위층 패를 먼저 없애서 아래쪽 공간을 열어보자!"),
        (304, CharacterExpression.Smile, "좋아! 위층 패가 사라지면서 아래쪽 패가 드러났어!"),
        (351, CharacterExpression.Smile, "멋져! 별자리의 뿔이 빛나기 시작했어! 제한 시간 안에 모든 부분을 밝히면 별자리가 완성돼!"),

        // 트레이
        (401, CharacterExpression.Smile, "패를 선택하면 이곳에 보관돼! 여기가 바로 트레이야."),
        (402, CharacterExpression.Neutral, "트레이에는 최대 4개의 패를 보관할 수 있어."),
        (403, CharacterExpression.Smile, "같은 문양의 패 2개가 모이면 자동으로 짝을 맞춰 사라져!"),
        (404, CharacterExpression.Cry, "조심해! 트레이가 가득 찬 상태에서 짝을 맞추지 못하면 게임 오버가 될 수 있어."),

        // 콤보와 점수
        (501, CharacterExpression.Smile, "연속으로 패를 맞추면 콤보가 쌓여!"),
        (502, CharacterExpression.Smile, "콤보가 높아질수록 점수도 더 많이 얻을 수 있어!"),
        (503, CharacterExpression.Neutral, "3초 안에 다음 짝을 맞추면 콤보를 계속 유지할 수 있어!"),
        (551, CharacterExpression.Smile, "대단해! 콤보를 높이면 점수도 쑥쑥 올라가!"),

        // 되돌리기
        (601, CharacterExpression.Neutral, "앗! 패를 잘못 골랐을 때는 걱정하지 마! 되돌리기 기능을 사용하면 돼!"),
        (602, CharacterExpression.Smile, "이 버튼을 누르면 마지막에 선택한 패를 다시 돌려놓을 수 있어!"),
        (603, CharacterExpression.Neutral, "한번 직접 사용해 볼까?"),

        // 패 섞기
        (701, CharacterExpression.Cry, "더 이상 짝을 찾기 어려울 때는 섞기 기능을 사용해 봐!"),
        (702, CharacterExpression.Smile, "섞기 버튼을 누르면 패의 배치가 새롭게 바뀌어!"),
        (703, CharacterExpression.Neutral, "직접 한번 섞어 볼까?"),
        (704, CharacterExpression.Smile, "좋아! 새로운 배치에서 다시 짝을 찾아보자!"),

        // 구름
        (801, CharacterExpression.Neutral, "어? 구름이 패를 가리고 있어! 그래도 걱정하지 마!"),
        (802, CharacterExpression.Smile, "구름에 가려져 있어도 이 패는 선택할 수 있어!"),
        (803, CharacterExpression.Neutral, "직접 선택해 보면 구름이 사라질 거야!"),
        (804, CharacterExpression.Smile, "우와! 구름이 걷히면서 패가 나타났어!"),

        // 얼음
        (901, CharacterExpression.Neutral, "앗! 이번에는 패가 얼음에 갇혀버렸어!"),
        (902, CharacterExpression.Cry, "얼음에 갇힌 패는 바로 선택할 수 없어."),
        (903, CharacterExpression.Neutral, "하지만 걱정 마! 얼음 주변의 네 방향 중 세 방향의 패를 제거하면 얼음이 깨져!"),
        (904, CharacterExpression.Neutral, "주변 패를 하나씩 없애 보자!"),
        (905, CharacterExpression.Neutral, "좋아! 주변 패가 사라지면서 얼음에 금이 가기 시작했어!"),
        (906, CharacterExpression.Neutral, "마지막 패까지 제거하면 얼음이 완전히 깨져!"),
        (907, CharacterExpression.Smile, "성공이야! 이제 얼음에 갇혀 있던 패도 선택할 수 있어!"),

        // 마무리
        (951, CharacterExpression.Smile, "우와! 이제 모든 준비가 끝났어! 나와 함께 별자리를 완성하러 가자!"),

        // 스테이지 클리어
        (1001, CharacterExpression.Smile, "양자리 복원에 성공했어! 정말 멋져! 다음 별자리도 함께 완성해 보자!"),
        (2001, CharacterExpression.Smile, "사수자리도 완성했어! 점점 더 멋진 별자리가 되어가고 있어!"),
        (3001, CharacterExpression.Smile, "전갈자리까지 완성하다니! 정말 대단해! 우리의 모험은 계속될 거야!")
    };

    [MenuItem(MenuPath)]
    private static void Fill(MenuCommand command)
    {
        SerializedObject target = new SerializedObject(command.context);
        SerializedProperty lines = target.FindProperty("lines");

        if (lines.arraySize > 0 && !EditorUtility.DisplayDialog(
            "기본 대사 채우기",
            $"이미 입력된 대사 {lines.arraySize}줄을 지우고 기본 대사 {Lines.Length}줄로 바꿉니다.",
            "바꾸기",
            "취소"))
        {
            return;
        }

        FillLines(target, lines);
    }

    private static void FillLines(SerializedObject target, SerializedProperty lines)
    {
        lines.arraySize = Lines.Length;
        for (int i = 0; i < Lines.Length; i++)
        {
            SerializedProperty line = lines.GetArrayElementAtIndex(i);
            line.FindPropertyRelative("code").intValue = Lines[i].Code;
            line.FindPropertyRelative("characterName").stringValue = CharacterName;
            line.FindPropertyRelative("expression").intValue = (int)Lines[i].Expression;
            line.FindPropertyRelative("text").stringValue = Lines[i].Text;
            line.FindPropertyRelative("guideSprite").objectReferenceValue = null;
        }

        // 실행 취소(Ctrl+Z)로 되돌릴 수 있다.
        target.ApplyModifiedProperties();
        AssetDatabase.SaveAssetIfDirty(target.targetObject);
        Debug.Log($"[대사] {target.targetObject.name}: 기본 대사 {Lines.Length}줄을 채웠습니다.", target.targetObject);
    }
}
