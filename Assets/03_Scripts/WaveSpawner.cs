using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// StageData에 적힌 웨이브대로 적을 내보낸다.
// 게임 시작 때와 웨이브를 막을 때마다 카운트다운 후 다음 웨이브가 자동으로 시작된다.
// 입구(길)가 여러 개면 적을 번갈아 가며 각 입구로 내보낸다.
public class WaveSpawner : MonoBehaviour
{
    public static WaveSpawner Instance { get; private set; }

    public EnemyPath path;                                     // 첫 번째 길
    public List<EnemyPath> extraPaths = new List<EnemyPath>(); // 입구가 더 있으면 여기에

    public IEnumerable<EnemyPath> AllPaths
    {
        get
        {
            yield return path;
            foreach (EnemyPath p in extraPaths) if (p != null) yield return p;
        }
    }
    public float timeBetweenWaves = 5f;   // 다음 웨이브까지 기다리는 시간(초)

    public int CurrentWave { get; private set; }   // 지금까지 시작한 웨이브 수 (0 = 아직 시작 안 함)
    public bool IsWaveRunning { get; private set; }
    public bool IsCountingDown { get; private set; }
    public float Countdown { get; private set; }   // 다음 웨이브까지 남은 시간
    public bool IsEndless => GameManager.Instance.stage.endless;
    public int TotalWaves => IsEndless ? int.MaxValue : GameManager.Instance.stage.waves.Count;

    public bool CanStartNextWave =>
        !IsWaveRunning && CurrentWave < TotalWaves && !GameManager.Instance.IsOver;

    int aliveCount;
    int nextPathIndex;   // 다음 적이 나올 입구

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
        StageData stage = GameManager.Instance.stage;
        Wave wave = IsEndless ? stage.MakeEndlessWave(CurrentWave + 1) : stage.waves[CurrentWave];
        CurrentWave++;
        GameManager.Instance.SetPlaying();
        SoundManager.Play(Sfx.WaveStart);
        GameHUD.ShowMessage(Loc.F(HasBoss(wave) ? "웨이브 {0} - 보스 등장!" : "웨이브 {0} 시작!", CurrentWave));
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
                Spawn(group.enemyPrefab, group.hpMultiplier);
                yield return new WaitForSeconds(group.interval);
            }
        }

        // 이번 웨이브 적이 전부 사라질 때까지 기다림
        // (고리 길에서는 적이 계속 남아 있으므로 기다리지 않고 바로 다음 웨이브 카운트다운)
        if (!path.loop)
            while (aliveCount > 0) yield return null;

        IsWaveRunning = false;
        if (GameManager.Instance.IsOver) yield break;

        GameManager.Instance.AddGold(wave.clearBonusGold);
        if (CurrentWave >= TotalWaves) GameManager.Instance.Win();
        else BeginCountdown();
    }

    void Spawn(Enemy prefab, float hpMultiplier)
    {
        if (prefab == null)
        {
            Debug.LogWarning("SpawnGroup에 적 프리팹이 비어 있어요");
            return;
        }
        // 입구를 번갈아 가며
        var paths = new List<EnemyPath>(AllPaths);
        EnemyPath p = paths[nextPathIndex % paths.Count];
        nextPathIndex++;

        float scale = hpMultiplier * GameManager.Instance.stage.enemyHpMultiplier;
        Enemy enemy = Instantiate(prefab, p.GetPoint(0), Quaternion.identity);
        enemy.Init(p, scale);
        Track(enemy);
        if (enemy.isBoss) AnnounceBoss(enemy);
    }

    // 길 중간에서 적을 내보낸다 (분열한 적, 보스가 부른 졸개). 이 적들도 웨이브가 끝나려면 다 잡아야 한다
    public Enemy SpawnAt(Enemy prefab, EnemyPath p, int nextPoint, Vector3 position, float travelled, float hpScale)
    {
        Enemy enemy = Instantiate(prefab, position, Quaternion.identity);
        enemy.InitAt(p, nextPoint, position, travelled, hpScale);
        Track(enemy);
        return enemy;
    }

    void Track(Enemy enemy)
    {
        aliveCount++;
        enemy.onRemoved += _ => aliveCount--;
    }

    void AnnounceBoss(Enemy boss)
    {
        GameHUD.ShowBanner(Loc.F("{0} 등장!", Loc.T(boss.enemyName)), Loc.T("보스를 막아내세요!"), new Color(1f, 0.35f, 0.3f));
        Effects.Shake(0.3f, 0.5f);
        SoundManager.Play(Sfx.LifeLost);
    }
}
