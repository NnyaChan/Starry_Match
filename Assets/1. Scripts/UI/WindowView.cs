using TMPro;
using UnityEngine;

/// <summary>게임 상태에 맞는 창을 띄운다. 창이 꺼져도 동작하도록 항상 켜져 있는 오브젝트에 붙인다.</summary>
public class WindowView : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private ScoreManager score;

    [Header("창")]
    [SerializeField] private GameObject titleWindow;
    [SerializeField] private GameObject gameOverWindow;
    [SerializeField] private GameObject endingWindow;

    [Tooltip("종료 창에 최종 점수를 표시할 텍스트")]
    [SerializeField] private TMP_Text finalScoreText;

    private void OnEnable()
    {
        game.StateChanged += ShowWindow;
        ShowWindow(game.State);
    }

    private void OnDisable()
    {
        game.StateChanged -= ShowWindow;
    }

    private void ShowWindow(GameState state)
    {
        titleWindow.SetActive(state == GameState.Title);
        gameOverWindow.SetActive(state == GameState.GameOver);
        endingWindow.SetActive(state == GameState.Ending);

        if (state == GameState.Ending)
        {
            finalScoreText.text = score.Score.ToString("N0");
        }
    }
}
