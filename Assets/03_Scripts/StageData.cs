using System;
using System.Collections.Generic;
using UnityEngine;

// 스테이지 하나의 설정(시작 골드, 목숨, 웨이브 목록)을 담는 데이터 파일.
// Project 창에서 우클릭 → Create → TowerDefense → Stage Data 로 새 스테이지를 만들 수 있다.
[CreateAssetMenu(fileName = "Stage", menuName = "TowerDefense/Stage Data")]
public class StageData : ScriptableObject
{
    public string stageName = "스테이지 1";
    public int startGold = 100;
    public int startLives = 10;
    public float enemyHpMultiplier = 1f;   // 이 스테이지 적 전체의 체력 배율 (뒤 스테이지일수록 크게)
    public bool isBossStage;              // 보스 스테이지 (10, 20, 30…)
    public List<Wave> waves = new List<Wave>();   // 무한 모드에서는 안 쓴다

    [Header("무한 모드 (켜면 웨이브를 끝없이 자동으로 만든다)")]
    public bool endless;
    public Enemy endlessBasic, endlessFast, endlessTank, endlessBoss;
    public float endlessHpGrowth = 1.12f;   // 웨이브마다 적 체력이 이 배율만큼 늘어난다 (1.12 = 12%씩)
    public int endlessBossEvery = 5;        // 몇 웨이브마다 보스가 나오는지

    [Tooltip("0보다 크면 목숨 대신, 살아 있는 적이 이 수에 닿으면 패배 (적이 빙글빙글 도는 고리 맵용)")]
    public int maxAliveEnemies = 0;

    // 무한 모드의 n번째 웨이브 (1부터). 뒤로 갈수록 적이 많고 단단하고 빠르게 나온다
    public Wave MakeEndlessWave(int n)
    {
        float hp = Mathf.Pow(endlessHpGrowth, n - 1);
        float gap = Mathf.Max(0.25f, 0.9f - 0.03f * n);
        var w = new Wave { clearBonusGold = 20 + 5 * n };
        w.groups.Add(new SpawnGroup { enemyPrefab = endlessBasic, count = 6 + n, interval = gap, hpMultiplier = hp });
        if (n >= 2)
            w.groups.Add(new SpawnGroup { enemyPrefab = endlessFast, count = 3 + n, interval = gap * 0.6f, delayBefore = 1f, hpMultiplier = hp });
        if (n >= 3)
            w.groups.Add(new SpawnGroup { enemyPrefab = endlessTank, count = n / 2, interval = gap * 2f, delayBefore = 1f, hpMultiplier = hp });
        if (endlessBossEvery > 0 && n % endlessBossEvery == 0)
            w.groups.Add(new SpawnGroup { enemyPrefab = endlessBoss, count = n / (endlessBossEvery * 2) + 1, interval = 3f, delayBefore = 2f, hpMultiplier = hp });
        return w;
    }
}

// 웨이브 하나 = 적 그룹 여러 개를 순서대로 내보낸다.
[Serializable]
public class Wave
{
    public List<SpawnGroup> groups = new List<SpawnGroup>();
    public int clearBonusGold = 20;   // 웨이브를 막으면 받는 보너스 골드
}

// "어떤 적을, 몇 마리, 몇 초 간격으로" 내보낼지
[Serializable]
public class SpawnGroup
{
    public Enemy enemyPrefab;
    public int count = 5;
    public float interval = 1f;      // 한 마리씩 나오는 간격(초)
    public float delayBefore = 0f;   // 이 그룹이 나오기 전에 기다리는 시간(초)
    public float hpMultiplier = 1f;  // 적 체력 배율 (무한 모드에서 웨이브마다 커진다)
}
