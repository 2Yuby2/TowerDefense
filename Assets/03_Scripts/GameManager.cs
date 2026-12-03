using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Ready, Playing, Win, Lose }

// 게임 전체 상태(골드, 목숨, 승리/패배)를 관리한다. 씬에 하나만 둔다.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public StageData stage;

    public int Gold { get; private set; }
    public int Lives { get; private set; }
    public GameState State { get; private set; } = GameState.Ready;
    public bool IsOver => State == GameState.Win || State == GameState.Lose;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Gold = stage.startGold;
        Lives = stage.startLives;
    }

    public bool TrySpendGold(int amount)
    {
        if (Gold < amount) return false;
        Gold -= amount;
        return true;
    }

    public void AddGold(int amount)
    {
        Gold += amount;
    }

    public void LoseLife(int amount)
    {
        if (IsOver) return;
        Lives -= amount;
        if (Lives <= 0)
        {
            Lives = 0;
            Lose();
        }
    }

    public void SetPlaying()
    {
        if (!IsOver) State = GameState.Playing;
    }

    public void Win()
    {
        if (IsOver) return;
        State = GameState.Win;
        Debug.Log("승리!");
    }

    public void Lose()
    {
        State = GameState.Lose;
        Time.timeScale = 0f;   // 게임 멈춤
        Debug.Log("패배...");
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
