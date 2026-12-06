using System.Collections;
using UnityEngine;

// StageData에 적힌 웨이브대로 적을 내보낸다.
// 게임 시작 때와 웨이브를 막을 때마다 카운트다운 후 다음 웨이브가 자동으로 시작된다.
public class WaveSpawner : MonoBehaviour
{
    public static WaveSpawner Instance { get; private set; }

    public EnemyPath path;
    public float timeBetweenWaves = 5f;   // 다음 웨이브까지 기다리는 시간(초)

    public int CurrentWave { get; private set; }   // 지금까지 시작한 웨이브 수 (0 = 아직 시작 안 함)
    public bool IsWaveRunning { get; private set; }
    public bool IsCountingDown { get; private set; }
    public float Countdown { get; private set; }   // 다음 웨이브까지 남은 시간
    public int TotalWaves => GameManager.Instance.stage.waves.Count;

    public bool CanStartNextWave =>
        !IsWaveRunning && CurrentWave < TotalWaves && !GameManager.Instance.IsOver;

    int aliveCount;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        BeginCountdown();
    }

    void Update()
    {
        if (!IsCountingDown || GameManager.Instance.IsOver) return;

        Countdown -= Time.deltaTime;
        if (Countdown <= 0f) StartNextWave();
    }

    void BeginCountdown()
    {
        if (!CanStartNextWave) return;
        IsCountingDown = true;
        Countdown = timeBetweenWaves;
    }

    // 카운트다운이 끝나면 자동으로 불리고, "바로 시작" 버튼으로도 부를 수 있다
    public void StartNextWave()
    {
        if (!CanStartNextWave) return;
        IsCountingDown = false;
        Wave wave = GameManager.Instance.stage.waves[CurrentWave];
        CurrentWave++;
        GameManager.Instance.SetPlaying();
        SoundManager.Play(Sfx.WaveStart);
        GameHUD.ShowMessage(HasBoss(wave) ? $"웨이브 {CurrentWave} - 보스 등장!" : $"웨이브 {CurrentWave} 시작!");
        StartCoroutine(RunWave(wave));
    }

    static bool HasBoss(Wave wave)
    {
        foreach (SpawnGroup g in wave.groups)
            if (g.enemyPrefab != null && g.enemyPrefab.isBoss) return true;
        return false;
    }

    IEnumerator RunWave(Wave wave)
    {
        IsWaveRunning = true;

        foreach (SpawnGroup group in wave.groups)
        {
            if (group.delayBefore > 0) yield return new WaitForSeconds(group.delayBefore);
            for (int i = 0; i < group.count; i++)
            {
                Spawn(group.enemyPrefab);
                yield return new WaitForSeconds(group.interval);
            }
        }

        // 이번 웨이브 적이 전부 사라질 때까지 기다림
        while (aliveCount > 0) yield return null;

        IsWaveRunning = false;
        if (GameManager.Instance.IsOver) yield break;

        GameManager.Instance.AddGold(wave.clearBonusGold);
        if (CurrentWave >= TotalWaves) GameManager.Instance.Win();
        else BeginCountdown();
    }

    void Spawn(Enemy prefab)
    {
        if (prefab == null)
        {
            Debug.LogWarning("SpawnGroup에 적 프리팹이 비어 있어요");
            return;
        }
        Enemy enemy = Instantiate(prefab, path.GetPoint(0), Quaternion.identity);
        enemy.Init(path);
        aliveCount++;
        enemy.onRemoved += _ => aliveCount--;
    }
}
