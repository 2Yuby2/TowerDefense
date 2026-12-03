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
    public List<Wave> waves = new List<Wave>();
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
}
