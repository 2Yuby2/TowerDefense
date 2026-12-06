using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Ready, Playing, Win, Lose }

// 게임 전체 상태(골드, 목숨, 승리/패배)를 관리한다. 씬에 하나만 둔다.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public const string TitleScene = "Title";   // 타이틀(스테이지 선택) 화면 씬 이름

    public StageData stage;
    public float fastSpeed = 1.5f;   // 배속 버튼을 눌렀을 때 게임 속도

    public int Gold { get; private set; }
    public int Lives { get; private set; }
    public GameState State { get; private set; } = GameState.Ready;
    public bool IsOver => State == GameState.Win || State == GameState.Lose;
    public bool IsFast { get; private set; }
    public float GameSpeed => IsFast ? fastSpeed : 1f;

    // 1배 ↔ 배속 전환
    public void ToggleSpeed()
    {
        if (State == GameState.Lose) return;   // 패배로 멈춘 게임은 다시 움직이지 않게
        IsFast = !IsFast;
        Time.timeScale = GameSpeed;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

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
        SoundManager.Play(Sfx.LifeLost);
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
        SaveRecord(true);
        SoundManager.Play(Sfx.Win);
        Debug.Log("승리!");
    }

    public void Lose()
    {
        if (IsOver) return;
        State = GameState.Lose;
        SaveRecord(false);
        SoundManager.Play(Sfx.Lose);
        Time.timeScale = 0f;   // 게임 멈춤
        Debug.Log("패배...");
    }

    void SaveRecord(bool cleared)
    {
        int wave = WaveSpawner.Instance != null ? WaveSpawner.Instance.CurrentWave : 0;
        StageRecords.Save(SceneManager.GetActiveScene().name, wave, cleared);
    }

    // 타이틀 화면(스테이지 선택)으로
    public void GoToTitle()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(TitleScene);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
