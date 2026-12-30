using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>튜토리얼에서 플레이어가 할 행동. '보기'는 대상을 강조하고 화면을 터치하면 넘어간다.</summary>
public enum TutorialActionType
{
    [InspectorName("패 고르기")] SelectPanel,
    [InspectorName("보기: 패")] LookAtPanel,
    [InspectorName("보기: 트레이")] LookAtTray,
    [InspectorName("보기: 별자리 파츠")] LookAtPart,
    [InspectorName("보기: 제한 시간")] LookAtTimer,
    [InspectorName("보기: 콤보")] LookAtCombo,
    [InspectorName("되돌리기 버튼 누르기")] UseUndo,
    [InspectorName("섞기 버튼 누르기")] UseShuffle
}

/// <summary>튜토리얼 보드의 칸 1개. 왼쪽 위가 1열 1행이다.</summary>
[Serializable]
public struct TutorialCell
{
    [SerializeField] private LayerPattern layer;

    [Tooltip("왼쪽부터 1")]
    [Min(1)]
    [SerializeField] private int column;

    [Tooltip("위에서부터 1")]
    [Min(1)]
    [SerializeField] private int row;

    public LayerPattern Layer => layer;
    public int Column => column;
    public int Row => row;

    public TutorialCell(LayerPattern layer, int column, int row)
    {
        this.layer = layer;
        this.column = column;
        this.row = row;
    }

    public override string ToString() => $"{layer} {column}열 {row}행";
}

/// <summary>강조할 대상과 해야 할 행동 1개.</summary>
[Serializable]
public struct TutorialAction
{
    [SerializeField] private TutorialActionType type;

    [Tooltip("대상 패의 칸. '패 고르기'와 '보기: 패'에서만 쓴다.")]
    [SerializeField] private TutorialCell cell;

    public TutorialActionType Type => type;
    public TutorialCell Cell => cell;

    public TutorialAction(TutorialActionType type, TutorialCell cell = default)
    {
        this.type = type;
        this.cell = cell;
    }
}

/// <summary>튜토리얼 단계 1개. 대사를 모두 넘기면 행동을 순서대로 진행한다.</summary>
[Serializable]
public class TutorialStep
{
    [SerializeField] private string stepName;

    [Tooltip("이 단계를 시작할 때 새로 만들 보드 번호 (1부터). 0이면 지금 보드를 그대로 쓴다.")]
    [Min(0)]
    [SerializeField] private int boardNumber;

    [Tooltip("출력할 대사의 시작 코드. 0이면 대사 없이 행동으로 넘어간다.")]
    [Min(0)]
    [SerializeField] private int dialogueStartCode;

    [Tooltip("출력할 대사의 끝 코드 (이 코드까지 포함)")]
    [Min(0)]
    [SerializeField] private int dialogueEndCode;

    [Tooltip("켜면 콤보를 0부터 다시 세고, 콤보 타이머를 멈추며, 매치되는 순간 시간이 느려진다. 이어지는 단계에서도 켜 두면 콤보가 유지된다.")]
    [SerializeField] private bool isComboStep;

    [Tooltip("이 단계를 시작할 때 구름을 붙일 칸")]
    [SerializeField] private TutorialCell[] cloudCells = Array.Empty<TutorialCell>();

    [SerializeField] private TutorialAction[] actions = Array.Empty<TutorialAction>();

    public string StepName => stepName;
    public int BoardNumber => boardNumber;
    public int DialogueStartCode => dialogueStartCode;
    public int DialogueEndCode => dialogueEndCode;
    public bool IsComboStep => isComboStep;
    public IReadOnlyList<TutorialCell> CloudCells => cloudCells;
    public IReadOnlyList<TutorialAction> Actions => actions;

    public TutorialStep()
    {
    }

    public TutorialStep(string stepName, int dialogueStartCode, int dialogueEndCode, params TutorialAction[] actions)
    {
        this.stepName = stepName;
        this.dialogueStartCode = dialogueStartCode;
        this.dialogueEndCode = dialogueEndCode;
        this.actions = actions;
    }

    /// <summary>이 단계를 시작할 때 새로 만들 보드를 정한다.</summary>
    public TutorialStep WithBoard(int number)
    {
        boardNumber = number;
        return this;
    }

    /// <summary>콤보 단계로 정한다.</summary>
    public TutorialStep WithCombo()
    {
        isComboStep = true;
        return this;
    }

    /// <summary>이 단계를 시작할 때 구름을 붙일 칸을 정한다.</summary>
    public TutorialStep WithClouds(params TutorialCell[] cells)
    {
        cloudCells = cells;
        return this;
    }
}

/// <summary>배치가 정해진 튜토리얼 보드 1개. 패 이름을 띄어쓰기로 구분해 적고, 빈칸은 점(.)으로 적는다.</summary>
[Serializable]
public class TutorialBoard
{
    [TextArea(3, 5)]
    [SerializeField] private string upperLayer;

    [TextArea(4, 6)]
    [SerializeField] private string lowerLayer;

    [Tooltip("얼음을 놓을 칸. 같은 층의 상하좌우가 모두 막혀 있어야 한다.")]
    [SerializeField] private TutorialCell[] iceCells = Array.Empty<TutorialCell>();

    [Header("패 섞기 결과 (섞기를 쓰지 않는 보드는 비워 둔다)")]
    [TextArea(3, 5)]
    [SerializeField] private string shuffledUpperLayer;

    [TextArea(4, 6)]
    [SerializeField] private string shuffledLowerLayer;

    public string UpperLayer => upperLayer;
    public string LowerLayer => lowerLayer;
    public IReadOnlyList<TutorialCell> IceCells => iceCells;
    public string ShuffledUpperLayer => shuffledUpperLayer;
    public string ShuffledLowerLayer => shuffledLowerLayer;
    public bool HasShuffleResult => !string.IsNullOrWhiteSpace(shuffledUpperLayer);

    public TutorialBoard()
    {
    }

    public TutorialBoard(string upperLayer, string lowerLayer)
    {
        this.upperLayer = upperLayer;
        this.lowerLayer = lowerLayer;
    }

    /// <summary>얼음을 놓을 칸을 정한다.</summary>
    public TutorialBoard WithIce(params TutorialCell[] cells)
    {
        iceCells = cells;
        return this;
    }

    /// <summary>패 섞기를 썼을 때의 결과를 정한다.</summary>
    public TutorialBoard WithShuffleResult(string upper, string lower)
    {
        shuffledUpperLayer = upper;
        shuffledLowerLayer = lower;
        return this;
    }
}

/// <summary>튜토리얼 보드에서 쓰는 패 이름과 실제 패널.</summary>
[Serializable]
public struct TutorialPanelName
{
    [SerializeField] private string label;
    [SerializeField] private PanelSO panel;

    public string Label => label;
    public PanelSO Panel => panel;

    public TutorialPanelName(string label)
    {
        this.label = label;
        panel = null;
    }
}

/// <summary>튜토리얼의 보드 배치와 진행 단계. 에셋을 새로 만들면 TutorialDefaults의 기본 구성이 채워진다.</summary>
[CreateAssetMenu(fileName = "Tutorial", menuName = "Sheep Match/Tutorial")]
public class TutorialSO : ScriptableObject
{
    private const string EmptyCell = ".";

    [Tooltip("튜토리얼에서 보여 줄 별자리. Board Config에는 튜토리얼 보드의 가로세로 칸 수를 정한 에셋을 넣는다.")]
    [SerializeField] private ConstellationData constellation;

    [Tooltip("보드 배치에 적은 패 이름과 실제 패널을 연결한다.")]
    [SerializeField] private TutorialPanelName[] panelNames = TutorialDefaults.CreatePanelNames();

    [SerializeField] private TutorialBoard[] boards = TutorialDefaults.CreateBoards();
    [SerializeField] private TutorialStep[] steps = TutorialDefaults.CreateSteps();

    [Header("첫 스테이지 시작 대사")]
    [Tooltip("튜토리얼이 끝나고 첫 스테이지의 보드가 나온 뒤 출력할 대사의 시작 코드. 0이면 대사 없이 시작한다.")]
    [Min(0)]
    [SerializeField] private int stageStartDialogueStartCode = 952;

    [Tooltip("첫 스테이지 시작 대사의 끝 코드 (이 코드까지 포함)")]
    [Min(0)]
    [SerializeField] private int stageStartDialogueEndCode = 952;

    public ConstellationData Constellation => constellation;
    public IReadOnlyList<TutorialBoard> Boards => boards;
    public IReadOnlyList<TutorialStep> Steps => steps;
    public int StageStartDialogueStartCode => stageStartDialogueStartCode;
    public int StageStartDialogueEndCode => stageStartDialogueEndCode;

    /// <summary>칸을 보드 좌표로 바꾼다.</summary>
    public BoardSlot GetSlot(TutorialCell cell)
    {
        return BoardLayoutGenerator.GetSlot(constellation.BoardConfig, cell.Layer, cell.Column - 1, cell.Row - 1);
    }

    /// <summary>보드의 처음 배치를 만든다. 잘못된 내용이 있으면 이유를 남기고 false를 반환한다.</summary>
    public bool TryCreateLayout(TutorialBoard board, out Dictionary<BoardSlot, PanelSO> layout)
    {
        layout = new Dictionary<BoardSlot, PanelSO>();
        return TryAddLayer(LayerPattern.Lower, board.LowerLayer, layout)
            && TryAddLayer(LayerPattern.Upper, board.UpperLayer, layout);
    }

    /// <summary>패 섞기를 쓴 뒤의 배치를 만든다. 잘못된 내용이 있으면 이유를 남기고 false를 반환한다.</summary>
    public bool TryCreateShuffleResult(TutorialBoard board, out Dictionary<BoardSlot, PanelSO> layout)
    {
        layout = new Dictionary<BoardSlot, PanelSO>();
        return TryAddLayer(LayerPattern.Lower, board.ShuffledLowerLayer, layout)
            && TryAddLayer(LayerPattern.Upper, board.ShuffledUpperLayer, layout);
    }

    /// <summary>튜토리얼을 진행할 수 있는 데이터인지 확인한다. 문제가 있으면 이유를 남긴다.</summary>
    public bool Validate()
    {
        if (constellation.BoardConfig == null)
        {
            return Fail("별자리의 Board Config가 비어 있습니다.");
        }

        // 무작위 구름이 생기면 정해진 진행을 가릴 수 있다.
        if (constellation.BoardConfig.CloudStartCount > 0)
        {
            return Fail($"'{constellation.BoardConfig.name}'의 Cloud Start Count는 0이어야 합니다.");
        }

        foreach (TutorialBoard board in boards)
        {
            if (!TryCreateLayout(board, out _) || (board.HasShuffleResult && !TryCreateShuffleResult(board, out _)))
            {
                return false;
            }
        }

        if (steps.Length == 0 || steps[0].BoardNumber == 0)
        {
            return Fail("첫 단계에는 보드 번호가 있어야 합니다.");
        }

        foreach (TutorialStep step in steps)
        {
            if (step.BoardNumber > boards.Length)
            {
                return Fail($"'{step.StepName}' 단계의 보드 번호({step.BoardNumber})가 보드 수({boards.Length})보다 큽니다.");
            }
        }

        return true;
    }

#if UNITY_EDITOR
    [ContextMenu("데이터 검증")]
    private void ValidateData()
    {
        if (Validate())
        {
            Debug.Log($"[튜토리얼] {name}: 데이터에 문제가 없습니다.", this);
        }
    }
#endif

    // 첫 줄이 화면의 맨 윗줄이다.
    private bool TryAddLayer(LayerPattern pattern, string text, Dictionary<BoardSlot, PanelSO> layout)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        BoardConfigSO config = constellation.BoardConfig;
        string[] rows = text.Trim().Split('\n');
        int rowCount = BoardLayoutGenerator.GetRowCount(config, pattern);
        int columnCount = BoardLayoutGenerator.GetColumnCount(config, pattern);
        if (rows.Length != rowCount)
        {
            return Fail($"{pattern} 배치의 줄 수({rows.Length})가 {rowCount}줄이 아닙니다.");
        }

        for (int row = 0; row < rowCount; row++)
        {
            string[] labels = rows[row].Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (labels.Length != columnCount)
            {
                return Fail($"{pattern} 배치 {row + 1}번째 줄의 칸 수({labels.Length})가 {columnCount}칸이 아닙니다.");
            }

            for (int column = 0; column < columnCount; column++)
            {
                if (labels[column] == EmptyCell)
                {
                    continue;
                }

                PanelSO panel = FindPanel(labels[column]);
                if (panel == null)
                {
                    return Fail($"'{labels[column]}'에 연결된 패널이 없습니다. Panel Names를 확인하세요.");
                }

                layout.Add(BoardLayoutGenerator.GetSlot(config, pattern, column, row), panel);
            }
        }

        return true;
    }

    private PanelSO FindPanel(string label)
    {
        foreach (TutorialPanelName entry in panelNames)
        {
            if (entry.Label == label)
            {
                return entry.Panel;
            }
        }

        return null;
    }

    private bool Fail(string message)
    {
        Debug.LogError($"[튜토리얼] {name}: {message}", this);
        return false;
    }
}
