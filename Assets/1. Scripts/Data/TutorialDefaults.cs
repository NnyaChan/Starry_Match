/// <summary>튜토리얼 에셋을 새로 만들 때 채워지는 기본 구성. 만든 뒤에는 에셋의 값을 쓴다.</summary>
public static class TutorialDefaults
{
    /// <summary>보드 배치에 쓰는 패 이름. 실제 패널은 에셋에서 연결한다.</summary>
    public static TutorialPanelName[] CreatePanelNames()
    {
        return new[]
        {
            new TutorialPanelName("별"),
            new TutorialPanelName("달"),
            new TutorialPanelName("해"),
            new TutorialPanelName("행성"),
            new TutorialPanelName("꽃"),
            new TutorialPanelName("뿔"),
            new TutorialPanelName("얼굴"),
            new TutorialPanelName("털")
        };
    }

    /// <summary>1번은 기본 규칙과 콤보, 2번은 아이템과 방해요소를 배우는 보드이다.</summary>
    public static TutorialBoard[] CreateBoards()
    {
        return new[]
        {
            new TutorialBoard(
                "별 달 해\n행성 털 행성\n해 달 별",
                "뿔 꽃 해 얼굴\n. . . .\n. 털 . .\n얼굴 해 꽃 뿔"),

            new TutorialBoard(
                "해 행성 달\n별 꽃 해\n달 꽃 행성",
                ". . . .\n. . . .\n. 별 . .\n. . . .")
                .WithIce(Upper(2, 2))
                .WithShuffleResult(
                    "별 달 해\n행성 행성 꽃\n해 달 별",
                    ". . . .\n. . . .\n. 꽃 . .\n. . . .")
        };
    }

    /// <summary>진행 단계. 대사와 행동이 번갈아 나오도록 나누며, 코드 범위 안에 있는 대사만 출력한다.</summary>
    public static TutorialStep[] CreateSteps()
    {
        return new[]
        {
            // 위층 모서리의 짝
            new TutorialStep("기본 매칭: 첫 번째 패", 101, 103, Select(Upper(3, 1))).WithBoard(1),
            new TutorialStep("기본 매칭: 같은 문양", 104, 104, Select(Upper(1, 3))),
            new TutorialStep("기본 매칭: 성공", 105, 105),

            // 가려진 패와 네 방향이 막힌 패를 본 뒤, 고를 수 있는 패를 고른다.
            new TutorialStep("고를 수 없는 패", 201, 202, Look(Lower(4, 4)), Look(Upper(2, 2))),
            new TutorialStep("고를 수 있는 패", 203, 204, Select(Upper(1, 1))),

            // 앞에서 고른 패의 짝을 치우면 그 아래의 별자리 패가 열린다.
            new TutorialStep("2층 구조", 301, 302, Look(Upper(3, 3))),
            new TutorialStep("2층 구조: 위층 치우기", 303, 303, Select(Upper(3, 3))),
            new TutorialStep("2층 구조: 아래층 고르기", 304, 304, Select(Lower(1, 1)), Select(Lower(4, 4))),
            new TutorialStep("별자리와 제한 시간", 351, 399,
                new TutorialAction(TutorialActionType.LookAtPart),
                new TutorialAction(TutorialActionType.LookAtTimer)),

            new TutorialStep("트레이", 401, 402, new TutorialAction(TutorialActionType.LookAtTray)),
            new TutorialStep("트레이: 자동 매칭", 403, 403, Select(Upper(2, 1)), Select(Upper(2, 3))),
            new TutorialStep("트레이: 가득 참 주의", 404, 404, new TutorialAction(TutorialActionType.LookAtTray)),

            // 콤보가 0이면 글자가 보이지 않으므로, 대사 없이 1쌍을 먼저 맞춘다.
            new TutorialStep("콤보: 첫 매칭", 0, 0, Select(Lower(2, 1)), Select(Lower(3, 4))).WithCombo(),
            new TutorialStep("콤보: 소개", 501, 502, new TutorialAction(TutorialActionType.LookAtCombo)).WithCombo(),
            new TutorialStep("콤보: 이어 맞추기", 503, 503,
                Select(Lower(3, 1)), Select(Lower(2, 4)),
                Select(Upper(1, 2)), Select(Upper(3, 2))).WithCombo(),
            new TutorialStep("콤보: 마무리", 551, 599, new TutorialAction(TutorialActionType.LookAtCombo)).WithCombo(),

            // 패를 하나 고른 뒤에 되돌리기를 소개한다.
            new TutorialStep("되돌리기: 패 고르기", 0, 0, Select(Upper(1, 1))).WithBoard(2),
            new TutorialStep("되돌리기", 601, 603, new TutorialAction(TutorialActionType.UseUndo)),

            // 되돌리기와 섞기는 사용한 뒤 줄어든 게이지를 먼저 보여주므로, 시간 감소 대사를 다음 단계에 둔다.
            new TutorialStep("되돌리기: 시간 감소", 604, 604),

            new TutorialStep("패 섞기", 701, 703, new TutorialAction(TutorialActionType.UseShuffle)),
            new TutorialStep("패 섞기: 완료", 704, 705, Select(Upper(1, 1)), Select(Upper(3, 3))),

            new TutorialStep("구름", 801, 803, Select(Upper(3, 1))).WithClouds(Upper(3, 1)),
            new TutorialStep("구름: 제거", 804, 804, Select(Upper(1, 3))),

            new TutorialStep("얼음", 901, 902, Look(Upper(2, 2))),
            new TutorialStep("얼음: 주변 패 치우기", 903, 904, Select(Upper(2, 1)), Select(Upper(2, 3))),
            new TutorialStep("얼음: 마지막 방향", 905, 906, Select(Upper(1, 2))),
            new TutorialStep("얼음: 해제", 907, 907, Select(Upper(2, 2))),

            new TutorialStep("마무리", 951, 951)
        };
    }

    private static TutorialCell Upper(int column, int row)
    {
        return new TutorialCell(LayerPattern.Upper, column, row);
    }

    private static TutorialCell Lower(int column, int row)
    {
        return new TutorialCell(LayerPattern.Lower, column, row);
    }

    private static TutorialAction Select(TutorialCell cell)
    {
        return new TutorialAction(TutorialActionType.SelectPanel, cell);
    }

    private static TutorialAction Look(TutorialCell cell)
    {
        return new TutorialAction(TutorialActionType.LookAtPanel, cell);
    }
}
