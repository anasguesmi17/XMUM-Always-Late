
using UnityEngine;
using TMPro;

public class GameStatusDisplay : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private TMP_Text statusText;

    private void Update()
    {
        if (gameManager == null || statusText == null)
            return;

        switch (gameManager.CurrentState)
        {
            case GameManager.GameState.Playing:
                statusText.text = "";
                break;

            case GameManager.GameState.Paused:
                statusText.text = "GAME PAUSED\nPress ESC to resume";
                statusText.color = Color.white;
                break;

            case GameManager.GameState.Won:
                statusText.text = "LEVEL COMPLETED!\nYou arrived on time!";
                statusText.color = Color.green;
                break;

            case GameManager.GameState.Lost:
                statusText.text = "GAME OVER\nYou arrived late!";
                statusText.color = Color.red;
                break;
        }
    }
}
