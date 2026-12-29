using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>지정한 범위의 대사를 대화창에 1줄씩 보여준다. 대화창(Window)이 꺼져도 동작하도록 그 바깥의 오브젝트에 붙인다.</summary>
public class DialogueView : MonoBehaviour
{
    [SerializeField] private DialogueSO dialogue;

    [Header("대화창")]
    [Tooltip("대화창 전체를 담은 오브젝트. 대사가 없을 때는 꺼진다.")]
    [SerializeField] private GameObject window;

    [Tooltip("누르면 다음 대사로 넘어가는 버튼. 화면 전체를 덮는 투명한 이미지에 붙인다. OnClick은 비워 둔다.")]
    [SerializeField] private Button nextButton;

    [Tooltip("표정을 바꿀 캐릭터. 비워 두면 표정을 바꾸지 않는다.")]
    [SerializeField] private DialogueCharacterView character;

    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text bodyText;

    [Tooltip("얼음, 구름 등의 안내 이미지. 비워 두면 표시하지 않는다.")]
    [SerializeField] private Image guideImage;

    [Tooltip("대사가 나타난 뒤 이 시간(초)이 지나야 넘길 수 있다. 패를 연속으로 누르다가 대사를 놓치는 것을 막는다.")]
    [Min(0f)]
    [SerializeField] private float clickDelay = 0.2f;

    private List<DialogueLine> lines = new List<DialogueLine>();
    private int lineIndex;
    private float shownTime;
    private Action finished;

    // 마지막 대사를 넘겨도 창을 닫지 않을지 여부
    private bool isStaying;

    private void Awake()
    {
        nextButton.onClick.AddListener(ShowNext);

        // 다른 오브젝트가 먼저 대사를 시작했다면 그대로 둔다.
        window.SetActive(finished != null);
    }

    /// <summary>
    /// 시작 코드부터 끝 코드까지의 대사를 순서대로 보여주고, 마지막 대사를 넘기면 창을 닫고 onFinished를 호출한다.
    /// 시작 코드가 0이거나 대사가 없으면 창을 띄우지 않고 바로 호출한다.
    /// </summary>
    public void Play(int startCode, int endCode, Action onFinished)
    {
        Close();

        if (startCode <= 0)
        {
            onFinished?.Invoke();
            return;
        }

        if (!TryLoadLines(startCode, endCode))
        {
            onFinished?.Invoke();
            return;
        }

        // 넘길 곳이 없어도 진행 중인지 구분할 수 있도록 빈 동작을 넣는다.
        finished = onFinished ?? (() => { });
        window.SetActive(true);
        ShowLine(0);
    }

    /// <summary>
    /// 대사를 순서대로 보여주고, 마지막 대사를 넘기면 창을 닫지 않고 onFinished를 호출한다. 창은 Close로 닫는다.
    /// 대사가 없어도 눌러서 넘어갈 수 있도록 빈 창을 띄운다. 점수창처럼 다른 내용과 함께 보여줄 때 사용한다.
    /// </summary>
    public void PlayAndStay(int startCode, int endCode, Action onFinished)
    {
        Close();
        finished = onFinished;
        isStaying = true;
        window.SetActive(true);

        if (TryLoadLines(startCode, endCode))
        {
            ShowLine(0);
            return;
        }

        lineIndex = 0;
        shownTime = Time.unscaledTime;
        nameText.text = string.Empty;
        bodyText.text = string.Empty;
    }

    /// <summary>진행 중인 대사를 중단하고 창을 닫는다. onFinished는 호출하지 않는다.</summary>
    public void Close()
    {
        finished = null;
        isStaying = false;
        window.SetActive(false);
    }

    private void ShowNext()
    {
        if (finished == null || Time.unscaledTime - shownTime < clickDelay)
        {
            return;
        }

        if (lineIndex + 1 < lines.Count)
        {
            ShowLine(lineIndex + 1);
            return;
        }

        // 받는 쪽에서 바로 다음 대사를 시작할 수 있으므로 먼저 닫는다.
        Action callback = finished;
        if (!isStaying)
        {
            Close();
        }

        callback();
    }

    private bool TryLoadLines(int startCode, int endCode)
    {
        lines = dialogue != null ? dialogue.GetLines(startCode, endCode) : new List<DialogueLine>();
        if (lines.Count == 0)
        {
            Debug.LogWarning($"[대사] {startCode}~{endCode} 범위의 대사가 없습니다.", this);
            return false;
        }

        return true;
    }

    private void ShowLine(int index)
    {
        lineIndex = index;
        shownTime = Time.unscaledTime;

        DialogueLine line = lines[index];
        nameText.text = line.CharacterName;
        bodyText.text = line.Text;
        if (character != null)
        {
            character.Show(line.Expression);
        }

        ShowGuide(line.GuideSprite);
    }

    private void ShowGuide(Sprite sprite)
    {
        if (guideImage != null)
        {
            guideImage.sprite = sprite;
            guideImage.enabled = sprite != null;
        }
    }
}
