using System.Collections;
using UnityEngine;

// StageData에 적힌 웨이브대로 적을 내보낸다.
// "다음 웨이브" 버튼을 누르면 한 웨이브씩 시작한다.
public class WaveSpawner : MonoBehaviour
{
    public static WaveSpawner Instance { get; private set; }

    public EnemyPath path;

    public int CurrentWave { get; private set; }   // 지금까지 시작한 웨이브 수 (0 = 아직 시작 안 함)
    public bool IsWaveRunning { get; private set; }
    public int TotalWaves => GameManager.Instance.stage.waves.Count;

    public bool CanStartNextWave =>
        !IsWaveRunning && CurrentWave < TotalWaves && !GameManager.Instance.IsOver;

    int aliveCount;

    void Awake()
    {
        Instance = this;
    }

    public void StartNextWave()
    {
        if (!CanStartNextWave) return;
        Wave wave = GameManager.Instance.stage.waves[CurrentWave];
        CurrentWave++;
        GameManager.Instance.SetPlaying();
        StartCoroutine(RunWave(wave));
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
