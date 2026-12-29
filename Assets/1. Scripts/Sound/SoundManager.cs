using System.Collections.Generic;
using UnityEngine;

/// <summary>배경음과 효과음을 재생한다. 재생 시점은 각 시스템의 이벤트로 전달받으며, 항상 켜져 있는 오브젝트에 붙인다.</summary>
public class SoundManager : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private BoardManager board;
    [SerializeField] private TrayView trayView;
    [SerializeField] private ConstellationManager constellation;

    [Header("배경음")]
    [SerializeField] private AudioClip titleBgm;
    [SerializeField] private AudioClip playingBgm;
    [SerializeField] private AudioClip gameOverBgm;
    [SerializeField] private AudioClip endingBgm;

    [Range(0f, 1f)]
    [SerializeField] private float bgmVolume = 0.5f;

    [Header("효과음")]
    [Tooltip("매치된 두 패가 겹쳐질 때")]
    [SerializeField] private AudioClip matchSfx;

    [Tooltip("별자리 파츠가 활성화되어 색이 칠해질 때")]
    [SerializeField] private AudioClip partActivatedSfx;

    [Tooltip("트레이의 칸 수나 제한 시간을 초과했을 때. GameManager의 Game Over Delay를 이 소리의 길이에 맞춘다.")]
    [SerializeField] private AudioClip trayOverSfx;

    [Tooltip("시작, 재시작 등 아이템이 아닌 버튼을 누를 때")]
    [SerializeField] private AudioClip buttonClickSfx;

    [Tooltip("패 섞기가 적용될 때")]
    [SerializeField] private AudioClip shuffleSfx;

    [Tooltip("되돌리기가 적용될 때")]
    [SerializeField] private AudioClip undoSfx;

    [Tooltip("새 보드가 나타날 때")]
    [SerializeField] private AudioClip boardBuiltSfx;

    [Tooltip("별자리를 완성해 남은 패가 한꺼번에 터질 때")]
    [SerializeField] private AudioClip panelsBurstSfx;

    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 1f;

    private AudioSource bgmSource;
    private AudioSource sfxSource;

    // 보드 생성음만 재생한다. 새 보드가 나타나면 이전 생성음을 끊기 위해 따로 둔다.
    private AudioSource boardBuiltSource;

    private void Awake()
    {
        bgmSource = CreateSource(true);
        sfxSource = CreateSource(false);
        boardBuiltSource = CreateSource(false);
    }

    private void OnEnable()
    {
        game.StateChanged += HandleStateChanged;
        board.Built += HandleBoardBuilt;
        board.Shuffled += HandleShuffled;
        board.PanelReturned += HandlePanelReturned;
        board.PanelsBurst += HandlePanelsBurst;
        game.Failed += HandleFailed;
        trayView.PairOverlapped += HandlePairOverlapped;
        constellation.PartActivated += HandlePartActivated;
    }

    private void OnDisable()
    {
        game.StateChanged -= HandleStateChanged;
        board.Built -= HandleBoardBuilt;
        board.Shuffled -= HandleShuffled;
        board.PanelReturned -= HandlePanelReturned;
        board.PanelsBurst -= HandlePanelsBurst;
        game.Failed -= HandleFailed;
        trayView.PairOverlapped -= HandlePairOverlapped;
        constellation.PartActivated -= HandlePartActivated;
    }

    /// <summary>버튼 클릭 효과음을 재생한다. 아이템을 제외한 버튼의 OnClick에 연결한다.</summary>
    public void PlayButtonClick()
    {
        PlaySfx(buttonClickSfx);
    }

    // 별자리를 완성하고 넘어가는 동안(BoardClear)에는 메인 배경음을 그대로 이어 간다.
    private void HandleStateChanged(GameState state)
    {
        switch (state)
        {
            case GameState.Title:
                // 보드가 나타나는 중에 홈 버튼으로 나오면 생성음이 남아 있다.
                boardBuiltSource.Stop();
                PlayBgm(titleBgm);
                break;
            case GameState.Tutorial:
            case GameState.Playing:
                PlayBgm(playingBgm);
                break;
            case GameState.GameOver:
                PlayBgm(gameOverBgm);
                break;
            case GameState.Ending:
                PlayBgm(endingBgm);
                break;
        }
    }

    // 배경음을 멈추고 효과음만 들려준다. 게임 오버 배경음은 게임 오버 창이 뜰 때 시작한다.
    private void HandleFailed()
    {
        bgmSource.Stop();
        PlaySfx(trayOverSfx);
    }

    // 보드가 나타나는 중에 튜토리얼을 건너뛰면 생성음이 겹치므로, 이전 생성음을 멈추고 새로 재생한다.
    private void HandleBoardBuilt()
    {
        boardBuiltSource.Stop();
        PlaySfx(boardBuiltSource, boardBuiltSfx);
    }

    private void HandleShuffled()
    {
        PlaySfx(shuffleSfx);
    }

    private void HandlePanelReturned(Panel panel, Vector3 localPosition)
    {
        PlaySfx(undoSfx);
    }

    // 패의 수와 관계없이 1번만 재생한다.
    private void HandlePanelsBurst(IReadOnlyList<Panel> panels)
    {
        PlaySfx(panelsBurstSfx);
    }

    private void HandlePairOverlapped(Vector3 position)
    {
        PlaySfx(matchSfx);
    }

    private void HandlePartActivated(int index)
    {
        PlaySfx(partActivatedSfx);
    }

    // 같은 배경음이 재생 중이면 처음부터 다시 시작하지 않는다. 클립이 비어 있으면 이전 배경음만 멈춘다.
    private void PlayBgm(AudioClip clip)
    {
        if (bgmSource.isPlaying && bgmSource.clip == clip)
        {
            return;
        }

        bgmSource.Stop();
        bgmSource.clip = clip;
        bgmSource.volume = bgmVolume;

        if (clip != null)
        {
            bgmSource.Play();
        }
    }

    // 효과음끼리는 서로 끊지 않고 겹쳐서 재생한다. 아직 넣지 않은 클립은 건너뛴다.
    private void PlaySfx(AudioClip clip)
    {
        PlaySfx(sfxSource, clip);
    }

    private void PlaySfx(AudioSource source, AudioClip clip)
    {
        if (clip != null)
        {
            source.PlayOneShot(clip, sfxVolume);
        }
    }

    private AudioSource CreateSource(bool isLoop)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = isLoop;
        return source;
    }
}
