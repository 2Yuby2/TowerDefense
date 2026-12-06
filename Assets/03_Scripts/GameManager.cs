using System.Collections;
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
    public float nextStageDelay = 3f;   // 스테이지를 깨고 다음 스테이지로 넘어가기까지 기다리는 시간(초)

    public bool MovingToNextStage { get; private set; }   // 클리어 후 다음 스테이지로 넘어가는 중

    public int Gold { get; private set; }
    public int Lives { get; private set; }
    public int MaxAliveEnemies { get; set; }   // 0보다 크면 살아 있는 적이 이 수에 닿을 때 패배 (고리 맵)
    public bool UsesEnemyLimit => MaxAliveEnemies > 0;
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
        MaxAliveEnemies = stage.maxAliveEnemies;
    }

    void Update()
    {
        if (UsesEnemyLimit && !IsOver && Enemy.All.Count >= MaxAliveEnemies) Lose();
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

        if (HasNextStage)
        {
            MovingToNextStage = true;
            GameHUD.ShowBanner(Loc.T("스테이지 클리어!"), Loc.T("다음 스테이지로 이동합니다..."), new Color(1f, 0.85f, 0.2f));
            StartCoroutine(NextStageAfterDelay());
        }
    }

    IEnumerator NextStageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(nextStageDelay);   // 배속과 상관없이 실제 시간으로
        GoToNextStage();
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

    // Build Profiles 씬 목록에서 이 스테이지 다음 씬이 "Stage"로 시작하는 씬인지 (Title → Stage1 → Stage2 → Endless 순서)
    public bool HasNextStage
    {
        get
        {
            if (stage.endless) return false;
            int index = SceneManager.GetActiveScene().buildIndex;
            if (index < 0 || index + 1 >= SceneManager.sceneCountInBuildSettings) return false;
            string nextPath = SceneUtility.GetScenePathByBuildIndex(index + 1);
            return System.IO.Path.GetFileNameWithoutExtension(nextPath).StartsWith("Stage");
        }
    }

    public void GoToNextStage()
    {
        if (!HasNextStage) return;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    // 씬 이름 "Stage3" → 3 (무한 모드 등 스테이지가 아니면 0)
    public int StageNumber => ParseStageNumber(SceneManager.GetActiveScene().name);

    // Build Profiles에 들어 있는 스테이지 씬 수
    public static int TotalStages
    {
        get
        {
            int count = 0;
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
                if (ParseStageNumber(System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i))) > 0) count++;
            return count;
        }
    }

    public static int ParseStageNumber(string sceneName)
    {
        if (sceneName == null || !sceneName.StartsWith("Stage")) return 0;
        return int.TryParse(sceneName.Substring(5), out int n) ? n : 0;
    }

    // 타이틀 화면으로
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
