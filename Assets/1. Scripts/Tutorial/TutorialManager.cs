using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 튜토리얼 단계를 순서대로 진행한다. 보드, 트레이, 아이템의 규칙은 그대로 쓰고, 지금 해야 할 행동만 허용한다.
/// 시작과 종료 뒤의 화면 전환은 GameManager가 맡는다. 항상 켜져 있는 오브젝트에 붙인다.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    [SerializeField] private TutorialSO data;

    [Header("게임 시스템")]
    [SerializeField] private BoardManager board;
    [SerializeField] private TrayManager tray;
    [SerializeField] private ItemManager item;
    [SerializeField] private ComboManager combo;
    [SerializeField] private ScoreManager score;
    [SerializeField] private ConstellationManager constellation;
    [SerializeField] private PanelCloudManager cloud;

    [Header("연출")]
    [SerializeField] private DialogueView dialogue;
    [SerializeField] private TutorialHighlightView highlight;
    [SerializeField] private SlowMotionView slowMotion;

    [Tooltip("튜토리얼 동안에만 보이는 스킵 버튼. OnClick은 비워 둔다.")]
    [SerializeField] private Button skipButton;

    [Header("강조할 대상")]
    [SerializeField] private Renderer trayTarget;
    [SerializeField] private RectTransform partTarget;
    [SerializeField] private RectTransform timerTarget;
    [SerializeField] private RectTransform comboTarget;
    [SerializeField] private RectTransform undoButton;
    [SerializeField] private RectTransform shuffleButton;

    // 지금 허용한 행동. 없으면 패와 아이템을 모두 쓸 수 없다.
    private TutorialActionType? currentAction;
    private BoardSlot currentSlot;

    private bool isActionDone;
    private bool isRunning;

    /// <summary>모든 단계를 마치거나 건너뛰면 발생한다. Cancel로 중단하면 발생하지 않는다.</summary>
    public event Action Finished;

    private void Awake()
    {
        skipButton.onClick.AddListener(Skip);

        if (!isRunning)
        {
            skipButton.gameObject.SetActive(false);
            highlight.Hide();
        }
    }

    private void OnEnable()
    {
        board.PanelRemoved += HandlePanelRemoved;
        board.PanelReturned += HandlePanelReturned;
        board.Shuffled += HandleShuffled;
        highlight.Tapped += HandleTapped;
    }

    private void OnDisable()
    {
        board.PanelRemoved -= HandlePanelRemoved;
        board.PanelReturned -= HandlePanelReturned;
        board.Shuffled -= HandleShuffled;
        highlight.Tapped -= HandleTapped;
    }

    /// <summary>튜토리얼을 처음부터 시작한다. 데이터가 잘못되어 진행할 수 없으면 false를 반환한다.</summary>
    public bool TryBegin()
    {
        if (data == null || !data.Validate())
        {
            Debug.LogError("[튜토리얼] 데이터가 비어 있거나 잘못되어 튜토리얼을 건너뜁니다.", this);
            return false;
        }

        isRunning = true;
        currentAction = null;
        board.SelectionFilter = panel => currentAction == TutorialActionType.SelectPanel && panel.Slot.Equals(currentSlot);
        item.UseFilter = IsItemAllowed;
        score.IsTimePaused = true;
        constellation.BeginStage(data.Constellation);
        skipButton.gameObject.SetActive(true);
        StartCoroutine(Run());
        return true;
    }

    /// <summary>첫 스테이지의 보드가 나온 뒤에 보여줄 대사를 출력한다. 대사를 모두 넘기면 onFinished를 호출한다.</summary>
    public void PlayStageStartDialogue(Action onFinished)
    {
        dialogue.Play(data.StageStartDialogueStartCode, data.StageStartDialogueEndCode, onFinished);
    }

    /// <summary>튜토리얼을 중단하고 제한을 모두 푼다. 홈 버튼으로 나갈 때 사용한다.</summary>
    public void Cancel()
    {
        // 첫 스테이지 시작 대사는 튜토리얼이 끝난 뒤에 나오므로, 진행 중이 아니어도 닫는다.
        dialogue.Close();

        if (!isRunning)
        {
            return;
        }

        isRunning = false;
        StopAllCoroutines();
        currentAction = null;
        board.SelectionFilter = null;
        board.FixedShuffleResult = null;
        item.UseFilter = null;
        score.IsTimePaused = false;
        combo.IsTimerPaused = false;
        slowMotion.Stop();
        highlight.Hide();
        skipButton.gameObject.SetActive(false);
    }

    private void Skip()
    {
        if (isRunning)
        {
            Debug.Log("[튜토리얼] 건너뛰기");
            Finish();
        }
    }

    private void Finish()
    {
        Cancel();
        Finished?.Invoke();
    }

    private IEnumerator Run()
    {
        foreach (TutorialStep step in data.Steps)
        {
            Debug.Log($"[튜토리얼] {step.StepName}");
            BeginStep(step);
            yield return WaitForEffects();
            yield return PlayDialogue(step);

            foreach (TutorialAction action in step.Actions)
            {
                yield return PlayAction(action);
            }
        }

        Finish();
    }

    private void BeginStep(TutorialStep step)
    {
        if (step.BoardNumber > 0)
        {
            BuildBoard(data.Boards[step.BoardNumber - 1]);
        }

        // 콤보 단계가 이어지는 동안에는 콤보를 유지한다.
        if (step.IsComboStep && !combo.IsTimerPaused)
        {
            combo.ResetCombo();
        }

        combo.IsTimerPaused = step.IsComboStep;
        slowMotion.IsActive = step.IsComboStep;

        foreach (TutorialCell cell in step.CloudCells)
        {
            if (TryFindPanel(data.GetSlot(cell), out Panel panel))
            {
                cloud.AddCloud(panel);
            }
        }
    }

    // 배치는 시작할 때 이미 검증했다.
    private void BuildBoard(TutorialBoard boardData)
    {
        HashSet<BoardSlot> iceSlots = new HashSet<BoardSlot>();
        foreach (TutorialCell cell in boardData.IceCells)
        {
            iceSlots.Add(data.GetSlot(cell));
        }

        tray.Clear();
        combo.ResetCombo();
        data.TryCreateLayout(boardData, out Dictionary<BoardSlot, PanelSO> layout);
        board.BuildFixedBoard(data.Constellation.BoardConfig, layout, iceSlots);

        board.FixedShuffleResult = null;
        if (boardData.HasShuffleResult)
        {
            data.TryCreateShuffleResult(boardData, out Dictionary<BoardSlot, PanelSO> result);
            board.FixedShuffleResult = result;
        }
    }

    private IEnumerator PlayDialogue(TutorialStep step)
    {
        bool isDone = false;
        dialogue.Play(step.DialogueStartCode, step.DialogueEndCode, () => isDone = true);
        while (!isDone)
        {
            yield return null;
        }
    }

    private IEnumerator PlayAction(TutorialAction action)
    {
        if (!TryShowTarget(action))
        {
            yield break;
        }

        yield return WaitForAction(action.Type);

        // 아이템을 쓰면 시간이 깎이므로, 게이지가 줄어드는 동안 강조하고 화면을 누르면 넘어간다.
        if (action.Type == TutorialActionType.UseUndo || action.Type == TutorialActionType.UseShuffle)
        {
            highlight.ShowUI(timerTarget, false);
            yield return WaitForAction(TutorialActionType.LookAtTimer);
        }

        yield return WaitForEffects();
    }

    // 행동을 허용하고, 플레이어가 그 행동을 마칠 때까지 기다린다.
    private IEnumerator WaitForAction(TutorialActionType type)
    {
        isActionDone = false;
        currentAction = type;
        while (!isActionDone)
        {
            yield return null;
        }
    }

    // 대상을 강조한다. 배치와 단계가 맞지 않아 진행할 수 없는 행동이면 멈추지 않도록 건너뛴다.
    private bool TryShowTarget(TutorialAction action)
    {
        switch (action.Type)
        {
            case TutorialActionType.SelectPanel:
            case TutorialActionType.LookAtPanel:
                bool isSelect = action.Type == TutorialActionType.SelectPanel;
                currentSlot = data.GetSlot(action.Cell);
                if (!TryFindPanel(currentSlot, out Panel panel) || (isSelect && !panel.IsSelectable))
                {
                    Debug.LogError($"[튜토리얼] {action.Cell}의 패가 없거나 고를 수 없어 건너뜁니다.", data);
                    return false;
                }

                highlight.ShowPanel(panel, isSelect);
                return true;
            case TutorialActionType.LookAtTray:
                highlight.ShowRenderer(trayTarget);
                return true;
            case TutorialActionType.LookAtPart:
                highlight.ShowUI(partTarget, false);
                return true;
            case TutorialActionType.LookAtTimer:
                highlight.ShowUI(timerTarget, false);
                return true;
            case TutorialActionType.LookAtCombo:
                highlight.ShowUI(comboTarget, false);
                return true;
            case TutorialActionType.UseUndo:
                if (tray.Panels.Count == 0)
                {
                    Debug.LogError("[튜토리얼] 트레이에 되돌릴 패가 없어 건너뜁니다.", data);
                    return false;
                }

                highlight.ShowUI(undoButton, true);
                return true;
            case TutorialActionType.UseShuffle:
                highlight.ShowUI(shuffleButton, true);
                return true;
            default:
                return false;
        }
    }

    // 패의 이동과 매치, 보드가 나타나는 연출이 모두 끝날 때까지 기다린다.
    private IEnumerator WaitForEffects()
    {
        yield return null;
        while (combo.IsEffectPlaying || !board.IsInputEnabled)
        {
            yield return null;
        }
    }

    private bool TryFindPanel(BoardSlot slot, out Panel found)
    {
        foreach (Panel panel in board.Panels)
        {
            if (panel.Slot.Equals(slot))
            {
                found = panel;
                return true;
            }
        }

        found = null;
        return false;
    }

    private bool IsItemAllowed(ItemType type)
    {
        return type == ItemType.Undo
            ? currentAction == TutorialActionType.UseUndo
            : currentAction == TutorialActionType.UseShuffle;
    }

    private void HandlePanelRemoved(Panel panel)
    {
        CompleteAction(TutorialActionType.SelectPanel);
    }

    private void HandlePanelReturned(Panel panel, Vector3 localPosition)
    {
        CompleteAction(TutorialActionType.UseUndo);
    }

    private void HandleShuffled()
    {
        CompleteAction(TutorialActionType.UseShuffle);
    }

    // '보기' 대상은 화면의 어디를 눌러도 넘어간다.
    private void HandleTapped()
    {
        if (currentAction.HasValue)
        {
            CompleteAction(currentAction.Value);
        }
    }

    // 다음 행동을 허용할 때까지 입력을 막는다.
    private void CompleteAction(TutorialActionType type)
    {
        if (isRunning && currentAction == type)
        {
            currentAction = null;
            isActionDone = true;
            highlight.Hide();
        }
    }
}
