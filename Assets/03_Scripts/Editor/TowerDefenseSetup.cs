using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 샘플 씬/프리팹/스테이지 데이터를 자동으로 만들어 주는 에디터 도구.
// 메뉴: TowerDefense → 샘플 씬 다시 만들기
// (주의: 실행하면 아래 경로의 샘플 파일들을 덮어쓴다)
public static class TowerDefenseSetup
{
    const string SpriteDir = "Assets/02_Sprites";
    const string PrefabDir = "Assets/04_Prefabs";
    const string DataDir = "Assets/05_Data";
    const string SceneDir = "Assets/01_Scenes";
    const string TitleScenePath = SceneDir + "/" + GameManager.TitleScene + ".unity";
    const string SceneTemplate = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";
    internal const float RoadWidth = 0.8f;   // 길 그림 폭

    // ── 판 크기: 칸 크기/개수를 바꾸려면 여기를 고치고 "샘플 씬 다시 만들기" ──
    internal const float CellSize = 1.25f;                               // 칸 한 개 크기 (1 = 예전 칸)
    const int Columns = 15;                                      // 가로 칸 수
    const int Rows = 7;                                          // 세로 칸 수
    const float UnitScale = 0.75f;                               // 유닛 크기 = 칸의 75%
    static readonly Vector3 BoardCenter = new Vector3(0f, 0.2f); // 위/아래 UI 바를 피해 살짝 위로

    // 적이 지나가는 길: 칸 좌표 (왼쪽 아래 칸 = 0,0). 판 밖(-1, Columns, Rows)에서 들어오고 나간다
    // 스테이지 1: 왼쪽에서 들어와 오른쪽 기지로
    static readonly Vector2[] Stage1Path =
    {
        new Vector2(-1, 5), new Vector2(3, 5), new Vector2(3, 1), new Vector2(7, 1),
        new Vector2(7, 5), new Vector2(11, 5), new Vector2(11, 1), new Vector2(Columns, 1),
    };

    // 스테이지 2: 위에서 들어와 지그재그로 내려갔다 올라가고, 다시 위로 나간다 (길이 더 길고 꺾임이 많다)
    static readonly Vector2[] Stage2Path =
    {
        new Vector2(1, Rows), new Vector2(1, 1), new Vector2(5, 1), new Vector2(5, 5),
        new Vector2(9, 5), new Vector2(9, 1), new Vector2(13, 1), new Vector2(13, Rows),
    };

    // 스테이지 3 "갈림길": 왼쪽 위/아래 두 입구가 가운데서 합쳐진다
    static readonly Vector2[] Stage3PathA = { new Vector2(-1, 5), new Vector2(3, 5), new Vector2(3, 3), new Vector2(9, 3), new Vector2(9, 5), new Vector2(12, 5), new Vector2(12, 1), new Vector2(Columns, 1) };
    static readonly Vector2[] Stage3PathB = { new Vector2(-1, 1), new Vector2(3, 1), new Vector2(3, 3), new Vector2(9, 3), new Vector2(9, 5), new Vector2(12, 5), new Vector2(12, 1), new Vector2(Columns, 1) };
    // 스테이지 4 "이끼 늪": 긴 ㄷ자, 아래로 나간다
    static readonly Vector2[] Stage4Path = { new Vector2(-1, 5), new Vector2(12, 5), new Vector2(12, 1), new Vector2(2, 1), new Vector2(2, -1) };
    // 스테이지 5 "뱀 골짜기": 세로로 구불구불한 아주 긴 길
    static readonly Vector2[] Stage5Path =
    {
        new Vector2(1, Rows), new Vector2(1, 1), new Vector2(4, 1), new Vector2(4, 5), new Vector2(7, 5),
        new Vector2(7, 1), new Vector2(10, 1), new Vector2(10, 5), new Vector2(13, 5), new Vector2(13, -1),
    };
    // 스테이지 6 "바위 언덕": ㄹ자 + 곳곳에 바위
    static readonly Vector2[] Stage6Path = { new Vector2(-1, 1), new Vector2(5, 1), new Vector2(5, 5), new Vector2(10, 5), new Vector2(10, 1), new Vector2(Columns, 1) };
    static readonly Vector2Int[] Stage6Rocks = { new Vector2Int(2, 3), new Vector2Int(3, 4), new Vector2Int(7, 3), new Vector2Int(8, 2), new Vector2Int(12, 3), new Vector2Int(13, 4), new Vector2Int(2, 6), new Vector2Int(9, 0) };
    // 스테이지 7 "거미 동굴": 바깥에서 안쪽으로 감기는 나선, 기지는 한가운데
    static readonly Vector2[] Stage7Path =
    {
        new Vector2(-1, 6), new Vector2(13, 6), new Vector2(13, 0), new Vector2(1, 0),
        new Vector2(1, 4), new Vector2(10, 4), new Vector2(10, 2), new Vector2(5, 2),
    };
    // 스테이지 8 "철의 길": 짧은 길 (단단한 적을 빨리 잡아야 한다)
    static readonly Vector2[] Stage8Path = { new Vector2(-1, 5), new Vector2(7, 5), new Vector2(7, 1), new Vector2(Columns, 1) };
    // 스테이지 9 "수정 신전": 위/아래 두 입구 + 바위
    static readonly Vector2[] Stage9PathA = { new Vector2(-1, 6), new Vector2(6, 6), new Vector2(6, 3), new Vector2(10, 3), new Vector2(10, 5), new Vector2(13, 5), new Vector2(13, 1), new Vector2(Columns, 1) };
    static readonly Vector2[] Stage9PathB = { new Vector2(-1, 0), new Vector2(6, 0), new Vector2(6, 3), new Vector2(10, 3), new Vector2(10, 5), new Vector2(13, 5), new Vector2(13, 1), new Vector2(Columns, 1) };
    static readonly Vector2Int[] Stage9Rocks = { new Vector2Int(2, 2), new Vector2Int(3, 4), new Vector2Int(8, 1), new Vector2Int(8, 5), new Vector2Int(11, 1), new Vector2Int(4, 2) };
    // 스테이지 10 "보스: 바위 골렘"
    static readonly Vector2[] Stage10Path = { new Vector2(-1, 1), new Vector2(6, 1), new Vector2(6, 5), new Vector2(Columns, 5) };

    // 무한 모드: 판 가운데를 두르는 네모난 고리 길. 적이 왼쪽 아래에서 나와 시계 방향으로 끝없이 돈다.
    // 유닛은 고리 안쪽에만 놓을 수 있다.
    static readonly Vector2[] EndlessPath =
    {
        new Vector2(1, 1), new Vector2(1, Rows - 2), new Vector2(Columns - 2, Rows - 2), new Vector2(Columns - 2, 1),
    };

    static Vector3 Cell(float x, float y) => PlacementGrid.CellToWorld(BoardCenter, Columns, Rows, CellSize, x, y);

    [MenuItem("TowerDefense/샘플 씬 다시 만들기")]
    static void SetupFromMenu()
    {
        if (!EditorUtility.DisplayDialog("샘플 씬 만들기",
                "샘플 스프라이트, 프리팹, 스테이지 데이터, Title / Stage1~10 / Endless 씬을 새로 만들어 덮어씁니다. 계속할까요?",
                "만들기", "취소")) return;
        Setup();
    }

    // 명령줄(batchmode)에서 실행용
    public static void SetupFromCommandLine()
    {
        Setup();
    }

    static void Setup()
    {
        // ── 1. 기본 도형 스프라이트 ──
        Sprite square = MakeSprite("Square", false);
        Sprite circle = MakeSprite("Circle", true);

        // ── 2. 프리팹 ──
        Projectile projectile = SavePrefab<Projectile>("Projectile", circle, new Color(1f, 0.9f, 0.2f), 0.2f, 20, null);

        Enemy enemy = SavePrefab<Enemy>("Enemy_Basic", circle, new Color(0.9f, 0.25f, 0.25f), 0.5f, 10, e =>
        {
            e.enemyName = "일반 적"; e.maxHp = 10; e.speed = 1.5f; e.goldReward = 5; e.damageToBase = 1;
            AddHealthBar(e, square);
        });
        Enemy fastEnemy = SavePrefab<Enemy>("Enemy_Fast", circle, new Color(1f, 0.6f, 0.1f), 0.35f, 10, e =>
        {
            e.enemyName = "빠른 적"; e.maxHp = 5; e.speed = 3f; e.goldReward = 3; e.damageToBase = 1;
            AddHealthBar(e, square);
        });
        // 탱커: 느리지만 단단하고 방어력이 있어서 약한 공격은 잘 안 들어간다
        Enemy tankEnemy = SavePrefab<Enemy>("Enemy_Tank", square, new Color(0.45f, 0.5f, 0.6f), 0.6f, 10, e =>
        {
            e.enemyName = "탱커"; e.maxHp = 45; e.speed = 0.9f; e.armor = 3; e.goldReward = 12; e.damageToBase = 2;
            AddHealthBar(e, square);
        });
        // 보스: 마지막 웨이브에 나온다. 통과하면 목숨이 크게 깎인다
        Enemy bossEnemy = SavePrefab<Enemy>("Enemy_Boss", circle, new Color(0.6f, 0.2f, 0.75f), 0.9f, 11, e =>
        {
            e.enemyName = "보스"; e.maxHp = 350; e.speed = 0.7f; e.armor = 5; e.goldReward = 100; e.damageToBase = 5;
            e.isBoss = true;
            AddHealthBar(e, square);
        });

        // 이끼 슬라임: 한동안 안 맞으면 체력이 다시 찬다
        Enemy slime = SavePrefab<Enemy>("Enemy_Slime", circle, new Color(0.35f, 0.8f, 0.35f), 0.5f, 10, e =>
        {
            e.enemyName = "이끼 슬라임"; e.maxHp = 30; e.speed = 1.2f; e.goldReward = 8; e.damageToBase = 1;
            e.regenPerSecond = 8f; e.regenDelay = 1.5f;
            AddHealthBar(e, square);
        });
        // 독거미: 죽으면 새끼 거미 2마리로 갈라진다
        Enemy spiderling = SavePrefab<Enemy>("Enemy_Spiderling", circle, new Color(0.7f, 0.5f, 0.8f), 0.3f, 10, e =>
        {
            e.enemyName = "새끼 거미"; e.maxHp = 6; e.speed = 2.2f; e.goldReward = 2; e.damageToBase = 1;
            AddHealthBar(e, square);
        });
        Enemy spider = SavePrefab<Enemy>("Enemy_Spider", circle, new Color(0.5f, 0.3f, 0.6f), 0.5f, 10, e =>
        {
            e.enemyName = "독거미"; e.maxHp = 24; e.speed = 1.3f; e.goldReward = 6; e.damageToBase = 1;
            e.splitInto = spiderling; e.splitCount = 2;
            AddHealthBar(e, square);
        });
        // 수정 기사: 처음 3번은 보호막이 막아 준다 (빠르게 여러 번 때리는 유닛이 유리)
        Enemy shielded = SavePrefab<Enemy>("Enemy_Shield", square, new Color(0.4f, 0.85f, 0.95f), 0.5f, 10, e =>
        {
            e.enemyName = "수정 기사"; e.maxHp = 22; e.armor = 1; e.speed = 1.2f; e.goldReward = 9; e.damageToBase = 1;
            e.shieldHits = 3;
            AddHealthBar(e, square);
        });
        // 바위 골렘 (10스테이지 보스): 체력 절반에서 분노해 빨라지고, 8초마다 졸개 3마리를 부른다
        Enemy pebble = SavePrefab<Enemy>("Enemy_Pebble", circle, new Color(0.6f, 0.55f, 0.5f), 0.35f, 10, e =>
        {
            e.enemyName = "바위 졸개"; e.maxHp = 12; e.armor = 2; e.speed = 1.6f; e.goldReward = 2; e.damageToBase = 1;
            AddHealthBar(e, square);
        });
        Enemy golem = SavePrefab<Enemy>("Enemy_Golem", square, new Color(0.55f, 0.48f, 0.42f), 1.1f, 11, e =>
        {
            e.enemyName = "바위 골렘"; e.maxHp = 1000; e.armor = 6; e.speed = 0.55f; e.goldReward = 300; e.damageToBase = 10;
            e.isBoss = true;
            e.enrageAtHp = 0.5f; e.enrageSpeedMultiplier = 1.6f;
            e.summonPrefab = pebble; e.summonCount = 3; e.summonEvery = 8f;
            AddHealthBar(e, square);
        });

        // 예전 버전의 타워 프리팹 정리
        AssetDatabase.DeleteAsset(PrefabDir + "/Tower_Basic.prefab");
        AssetDatabase.DeleteAsset(PrefabDir + "/Tower_Sniper.prefab");
        AssetDatabase.DeleteAsset(PrefabDir + "/Unit_Legend.prefab");   // 예전 3등급 시절의 "전설 타워"

        // 유닛 (뽑기로 나오는 타워들)
        Tower basic = SaveUnit("Unit_Basic", "기본 타워", new Color(0.3f, 0.4f, 0.9f), 2.5f, 1.5f, 3f, square, projectile, null);
        Tower rapid = SaveUnit("Unit_Rapid", "연사 타워", new Color(0.3f, 0.75f, 0.35f), 2f, 4f, 1f, square, projectile, null);
        Tower frost = SaveUnit("Unit_Frost", "냉기 타워", new Color(0.55f, 0.85f, 1f), 2.5f, 1f, 1.5f, square, projectile, t =>
        {
            t.attackType = AttackType.Slow; t.slowAmount = 0.4f; t.slowDuration = 1.5f;
            t.projectileColor = new Color(0.6f, 0.9f, 1f);
        });
        Tower sniper = SaveUnit("Unit_Sniper", "저격 타워", new Color(0.6f, 0.3f, 0.9f), 5f, 0.6f, 12f, square, projectile, t =>
        {
            t.projectileColor = new Color(0.85f, 0.6f, 1f);
        });
        Tower cannon = SaveUnit("Unit_Cannon", "대포 타워", new Color(0.85f, 0.35f, 0.3f), 2.5f, 0.8f, 8f, square, projectile, t =>
        {
            t.attackType = AttackType.Splash; t.splashRadius = 1.2f;
            t.projectileColor = new Color(1f, 0.45f, 0.2f);
        });
        Tower lightning = SaveUnit("Unit_Lightning", "번개 타워", new Color(0.95f, 0.85f, 0.3f), 3f, 1f, 6f, square, projectile, t =>
        {
            t.attackType = AttackType.Chain; t.chainCount = 3; t.chainRange = 1.8f;
            t.projectileColor = new Color(0.7f, 0.9f, 1f);
        });

        // 유니크
        Tower steelSniper = SaveUnit("Unit_SteelSniper", "강철 저격수", new Color(0.45f, 0.45f, 0.6f), 5.5f, 0.8f, 30f, square, projectile, t =>
        {
            t.projectileColor = new Color(0.8f, 0.8f, 1f);
        });
        Tower mortar = SaveUnit("Unit_Mortar", "화염 박격포", new Color(0.95f, 0.45f, 0.15f), 3f, 0.9f, 18f, square, projectile, t =>
        {
            t.attackType = AttackType.Splash; t.splashRadius = 1.6f;
            t.projectileColor = new Color(1f, 0.5f, 0.1f);
        });
        Tower frostMage = SaveUnit("Unit_FrostMage", "서리 마법사", new Color(0.4f, 0.7f, 1f), 3f, 1.5f, 6f, square, projectile, t =>
        {
            t.attackType = AttackType.Slow; t.slowAmount = 0.55f; t.slowDuration = 2f;
            t.projectileColor = new Color(0.5f, 0.85f, 1f);
        });

        // 레전드
        Tower storm = SaveUnit("Unit_Storm", "폭풍 타워", new Color(0.3f, 0.9f, 0.9f), 3.5f, 1.5f, 18f, square, projectile, t =>
        {
            t.attackType = AttackType.Chain; t.chainCount = 5; t.chainRange = 2f; t.chainFalloff = 0.85f;
            t.projectileColor = new Color(0.6f, 1f, 1f);
        });
        Tower lava = SaveUnit("Unit_Lava", "용암 대포", new Color(0.75f, 0.15f, 0.1f), 3f, 1f, 35f, square, projectile, t =>
        {
            t.attackType = AttackType.Splash; t.splashRadius = 1.8f;
            t.projectileColor = new Color(1f, 0.3f, 0.1f);
        });

        // 신화 (뽑기로는 안 나오고 레전드 합성으로만 얻는다)
        Tower thunderGod = SaveUnit("Unit_ThunderGod", "천둥의 신", new Color(1f, 0.95f, 0.4f), 4f, 3f, 30f, square, projectile, t =>
        {
            t.attackType = AttackType.Chain; t.chainCount = 6; t.chainRange = 2.2f; t.chainFalloff = 0.9f;
            t.projectileColor = new Color(1f, 1f, 0.6f);
        });
        Tower doomCannon = SaveUnit("Unit_DoomCannon", "종말의 포", new Color(0.35f, 0.1f, 0.2f), 4f, 1.2f, 60f, square, projectile, t =>
        {
            t.attackType = AttackType.Splash; t.splashRadius = 2.2f;
            t.projectileColor = new Color(1f, 0.25f, 0.35f);
        });

        // 등급과 확률
        UnitDatabase db = ScriptableObject.CreateInstance<UnitDatabase>();
        db.grades = new List<UnitGrade>
        {
            new UnitGrade { gradeName = "일반", color = new Color(0.6f, 0.6f, 0.6f), weight = 65, sellPrice = 15, upgradeCost = 20, upgradeCostIncrease = 10, units = new List<Tower> { basic, rapid, frost } },
            new UnitGrade { gradeName = "레어", color = new Color(0.2f, 0.75f, 1f), weight = 25, sellPrice = 40, upgradeCost = 30, upgradeCostIncrease = 15, units = new List<Tower> { sniper, cannon, lightning } },
            new UnitGrade { gradeName = "유니크", color = new Color(0.7f, 0.35f, 1f), weight = 8, sellPrice = 90, upgradeCost = 50, upgradeCostIncrease = 25, units = new List<Tower> { steelSniper, mortar, frostMage } },
            new UnitGrade { gradeName = "레전드", color = new Color(1f, 0.6f, 0.1f), weight = 2, sellPrice = 200, upgradeCost = 80, upgradeCostIncrease = 40, units = new List<Tower> { storm, lava } },
            new UnitGrade { gradeName = "신화", color = new Color(1f, 0.25f, 0.35f), weight = 0, sellPrice = 500, upgradeCost = 120, upgradeCostIncrease = 60, units = new List<Tower> { thunderGod, doomCannon } },
        };
        string dbPath = DataDir + "/UnitDatabase.asset";
        AssetDatabase.DeleteAsset(dbPath);
        AssetDatabase.CreateAsset(db, dbPath);

        BuildSpot spotPrefab = SavePrefab<BuildSpot>("BuildSpot", square, new Color(1f, 1f, 1f, 0.12f), 0.9f, 0, null);

        // ── 3. 스테이지 데이터 ──
        // 보스는 보스 스테이지(10, 20, 30…)에서만 나온다
        var stages = new List<StageDef>
        {
            new StageDef("Stage1", "초원", 120, 1.0f, Stage1Path)
            {
                waves = {
                    W(20, G(enemy, 6, 1.2f)),
                    W(30, G(enemy, 8, 1f), G(fastEnemy, 5, 0.6f, 2f)),
                    W(40, G(fastEnemy, 10, 0.5f), G(enemy, 10, 0.7f, 1f), G(tankEnemy, 2, 2f, 1f)),
                    W(50, G(tankEnemy, 4, 1.5f), G(fastEnemy, 12, 0.4f, 1f), G(enemy, 10, 0.6f, 1f)),
                    W(0, G(enemy, 10, 0.6f), G(tankEnemy, 6, 1.2f, 1f), G(fastEnemy, 10, 0.4f, 1f), G(tankEnemy, 3, 1f, 2f)),
                },
            },
            new StageDef("Stage2", "지그재그 협곡", 150, 1.05f, Stage2Path)
            {
                waves = {
                    W(25, G(enemy, 10, 0.9f)),
                    W(30, G(fastEnemy, 12, 0.5f), G(enemy, 8, 0.8f, 1f)),
                    W(40, G(tankEnemy, 4, 1.5f), G(enemy, 12, 0.6f, 1f)),
                    W(50, G(fastEnemy, 16, 0.35f), G(tankEnemy, 5, 1.2f, 1f)),
                    W(60, G(enemy, 12, 0.5f), G(tankEnemy, 5, 1f, 2f)),
                    W(60, G(tankEnemy, 8, 1f), G(fastEnemy, 20, 0.3f, 1f)),
                    W(0, G(tankEnemy, 6, 1f), G(enemy, 15, 0.4f, 1f), G(tankEnemy, 6, 0.8f, 2f)),
                },
            },
            new StageDef("Stage3", "갈림길", 150, 1.15f, Stage3PathA, Stage3PathB)
            {
                waves = {
                    W(25, G(enemy, 12, 0.7f)),
                    W(30, G(fastEnemy, 14, 0.4f)),
                    W(40, G(enemy, 12, 0.5f), G(fastEnemy, 10, 0.4f, 1f)),
                    W(45, G(tankEnemy, 6, 1.2f), G(enemy, 10, 0.5f, 1f)),
                    W(50, G(fastEnemy, 20, 0.3f), G(tankEnemy, 4, 1f, 1f)),
                    W(0, G(enemy, 16, 0.4f), G(tankEnemy, 8, 0.8f, 1f), G(fastEnemy, 16, 0.3f, 1f)),
                },
            },
            new StageDef("Stage4", "이끼 늪", 160, 1.25f, Stage4Path)
            {
                waves = {
                    W(25, G(enemy, 10, 0.8f)),
                    W(30, G(slime, 4, 1.5f)),
                    W(40, G(enemy, 10, 0.6f), G(slime, 5, 1.2f, 1f)),
                    W(45, G(fastEnemy, 14, 0.4f), G(slime, 6, 1f, 1f)),
                    W(50, G(tankEnemy, 5, 1.2f), G(slime, 6, 1f, 1f)),
                    W(55, G(slime, 12, 0.8f)),
                    W(0, G(slime, 10, 0.7f), G(tankEnemy, 6, 1f, 1f), G(fastEnemy, 16, 0.3f, 1f)),
                },
            },
            new StageDef("Stage5", "뱀 골짜기", 170, 1.35f, Stage5Path)
            {
                waves = {
                    W(25, G(fastEnemy, 15, 0.4f)),
                    W(30, G(enemy, 12, 0.5f), G(fastEnemy, 10, 0.3f, 1f)),
                    W(35, G(fastEnemy, 20, 0.3f)),
                    W(40, G(slime, 6, 1f), G(fastEnemy, 15, 0.3f, 1f)),
                    W(45, G(tankEnemy, 6, 1f), G(fastEnemy, 20, 0.25f, 1f)),
                    W(50, G(fastEnemy, 30, 0.2f)),
                    W(55, G(slime, 8, 0.8f), G(fastEnemy, 25, 0.2f, 1f)),
                    W(0, G(tankEnemy, 8, 0.8f), G(fastEnemy, 35, 0.2f, 1f), G(slime, 8, 0.7f, 1f)),
                },
            },
            new StageDef("Stage6", "바위 언덕", 180, 1.45f, Stage6Path)
            {
                rocks = Stage6Rocks,
                waves = {
                    W(30, G(enemy, 14, 0.6f)),
                    W(35, G(tankEnemy, 5, 1.2f)),
                    W(40, G(slime, 8, 0.9f), G(enemy, 10, 0.5f, 1f)),
                    W(45, G(tankEnemy, 7, 1f), G(fastEnemy, 14, 0.35f, 1f)),
                    W(50, G(slime, 10, 0.8f), G(tankEnemy, 5, 1f, 1f)),
                    W(55, G(fastEnemy, 24, 0.25f), G(tankEnemy, 6, 0.9f, 1f)),
                    W(60, G(slime, 12, 0.7f), G(tankEnemy, 8, 0.8f, 1f)),
                    W(0, G(tankEnemy, 12, 0.7f), G(slime, 12, 0.6f, 1f), G(fastEnemy, 20, 0.25f, 1f)),
                },
            },
            new StageDef("Stage7", "거미 동굴", 180, 1.55f, Stage7Path)
            {
                waves = {
                    W(30, G(enemy, 12, 0.6f)),
                    W(35, G(spider, 5, 1.2f)),
                    W(40, G(spider, 7, 1f), G(fastEnemy, 12, 0.35f, 1f)),
                    W(45, G(tankEnemy, 6, 1f), G(spider, 6, 1f, 1f)),
                    W(50, G(slime, 8, 0.8f), G(spider, 8, 0.9f, 1f)),
                    W(55, G(spider, 14, 0.6f)),
                    W(60, G(tankEnemy, 8, 0.8f), G(spider, 10, 0.7f, 1f)),
                    W(0, G(spider, 16, 0.5f), G(slime, 10, 0.6f, 1f), G(tankEnemy, 8, 0.8f, 1f)),
                },
            },
            new StageDef("Stage8", "철의 길", 190, 1.65f, Stage8Path)
            {
                waves = {
                    W(30, G(tankEnemy, 5, 1.2f)),
                    W(35, G(tankEnemy, 6, 1f), G(enemy, 10, 0.5f, 1f)),
                    W(40, G(tankEnemy, 8, 0.9f)),
                    W(45, G(spider, 8, 0.8f), G(tankEnemy, 6, 0.9f, 1f)),
                    W(50, G(tankEnemy, 10, 0.8f), G(fastEnemy, 14, 0.3f, 1f)),
                    W(55, G(slime, 10, 0.7f), G(tankEnemy, 8, 0.8f, 1f)),
                    W(60, G(tankEnemy, 14, 0.7f)),
                    W(0, G(tankEnemy, 16, 0.6f), G(spider, 10, 0.6f, 1f), G(slime, 10, 0.6f, 1f)),
                },
            },
            new StageDef("Stage9", "수정 신전", 200, 1.75f, Stage9PathA, Stage9PathB)
            {
                rocks = Stage9Rocks,
                waves = {
                    W(30, G(enemy, 14, 0.5f)),
                    W(35, G(shielded, 6, 1f)),
                    W(40, G(shielded, 8, 0.9f), G(fastEnemy, 12, 0.35f, 1f)),
                    W(45, G(tankEnemy, 6, 1f), G(shielded, 8, 0.8f, 1f)),
                    W(50, G(spider, 10, 0.7f), G(shielded, 8, 0.8f, 1f)),
                    W(55, G(slime, 10, 0.7f), G(shielded, 10, 0.7f, 1f)),
                    W(60, G(fastEnemy, 24, 0.25f), G(tankEnemy, 8, 0.8f, 1f)),
                    W(65, G(shielded, 14, 0.6f), G(spider, 10, 0.6f, 1f)),
                    W(0, G(shielded, 14, 0.5f), G(tankEnemy, 10, 0.7f, 1f), G(spider, 12, 0.5f, 1f), G(slime, 10, 0.5f, 1f)),
                },
            },
            new StageDef("Stage10", "보스: 바위 골렘", 200, 1.85f, Stage10Path)
            {
                boss = true,
                waves = {
                    W(40, G(enemy, 16, 0.5f), G(fastEnemy, 12, 0.3f, 1f)),
                    W(50, G(tankEnemy, 8, 0.9f), G(shielded, 8, 0.8f, 1f)),
                    W(60, G(spider, 12, 0.6f), G(slime, 10, 0.6f, 1f)),
                    W(0, G(golem, 1, 1f, 2f)),
                },
            },
        };

        var stagePaths = new List<(string scene, string dataPath)>();
        foreach (StageDef def in stages)
        {
            StageData data = ScriptableObject.CreateInstance<StageData>();
            data.stageName = def.name;
            data.startGold = def.gold;
            data.startLives = 10;
            data.enemyHpMultiplier = def.hp;
            data.isBossStage = def.boss;
            data.waves = def.waves;
            stagePaths.Add((def.scene, SaveAsset(data, def.scene)));
        }

        // 무한 모드: 웨이브를 미리 적지 않고 게임 중에 끝없이 만든다
        StageData endless = ScriptableObject.CreateInstance<StageData>();
        endless.stageName = "무한 모드";
        endless.startGold = 150;
        endless.startLives = 10;
        endless.endless = true;
        endless.endlessBasic = enemy;
        endless.endlessFast = fastEnemy;
        endless.endlessTank = tankEnemy;
        endless.endlessBoss = bossEnemy;
        endless.maxAliveEnemies = 60;   // 고리 맵이라 적이 안 빠져나간다: 살아 있는 적이 60마리가 되면 패배
        string endlessPath = SaveAsset(endless, "Endless");

        // ── 4. 씬 ──
        var buildScenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(TitleScenePath, true) };
        for (int i = 0; i < stages.Count; i++)
        {
            string scenePath = BuildStageScene(stages[i].scene, stagePaths[i].dataPath, dbPath, stages[i].paths, stages[i].rocks);
            buildScenes.Add(new EditorBuildSettingsScene(scenePath, true));
        }
        // "Stage"로 시작하지 않아서 마지막 스테이지 다음으로 자동으로 넘어가지 않는다
        string sceneEndless = BuildStageScene("Endless", endlessPath, dbPath, new[] { EndlessPath }, null, loop: true);
        buildScenes.Add(new EditorBuildSettingsScene(sceneEndless, true));
        BuildTitleScene(stagePaths.ToArray());

        // 빌드 설정에 씬 등록 (첫 번째 씬 = 게임을 켜면 나오는 타이틀, 그다음 스테이지 순서)
        EditorBuildSettings.scenes = buildScenes.ToArray();
        PlayerSettings.productName = "TowerDefense";

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
        Debug.Log("[TowerDefenseSetup] 샘플 씬 생성 완료: Title, Stage1~10, Endless");
    }

    // 스테이지 하나의 설계: 씬 이름, 표시 이름, 시작 골드, 적 체력 배율, 길(입구마다 하나), 바위, 웨이브
    class StageDef
    {
        public string scene, name;
        public int gold;
        public float hp;
        public bool boss;
        public Vector2[][] paths;
        public Vector2Int[] rocks;
        public List<Wave> waves = new List<Wave>();

        public StageDef(string scene, string name, int gold, float hp, params Vector2[][] paths)
        {
            this.scene = scene; this.name = name; this.gold = gold; this.hp = hp; this.paths = paths;
        }
    }

    // 웨이브 = 클리어 보너스 골드 + 적 그룹들
    static Wave W(int bonus, params SpawnGroup[] groups)
    {
        return new Wave { clearBonusGold = bonus, groups = new List<SpawnGroup>(groups) };
    }

    // 적 그룹 = 어떤 적을, 몇 마리, 몇 초 간격으로, 몇 초 기다린 뒤에
    static SpawnGroup G(Enemy enemy, int count, float interval, float delay = 0f)
    {
        return new SpawnGroup { enemyPrefab = enemy, count = count, interval = interval, delayBefore = delay };
    }

    static string SaveAsset(Object asset, string name)
    {
        string path = $"{DataDir}/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
        return path;
    }

    // 템플릿(카메라 등)을 복사해 빈 씬을 만들고 연다
    static UnityEngine.SceneManagement.Scene NewSceneFromTemplate(string path)
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CopyAsset(SceneTemplate, path);
        return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }

    // 스테이지 씬 하나 만들기: 길, 기지, 배치 격자, 게임 시스템
    // pathList = 입구마다 길 하나 (첫 번째 길의 끝에 기지), rocks = 유닛을 못 놓는 바위 칸
    // loop = true면 마지막 경유지가 처음과 이어지는 고리 길 (기지 없음)
    static string BuildStageScene(string sceneName, string stagePath, string dbPath, Vector2[][] pathList, Vector2Int[] rocks, bool loop = false)
    {
        string scenePath = $"{SceneDir}/{sceneName}.unity";
        var scene = NewSceneFromTemplate(scenePath);

        // 씬을 열면 메모리의 에셋 참조가 끊길 수 있어서 파일에서 다시 불러온다
        Sprite square = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/Square.png");
        BuildSpot spotPrefab = LoadPrefab<BuildSpot>("BuildSpot");
        StageData stage = AssetDatabase.LoadAssetAtPath<StageData>(stagePath);
        UnitDatabase db = AssetDatabase.LoadAssetAtPath<UnitDatabase>(dbPath);

        GameObject map = new GameObject("Map");
        Sprite circle = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/Circle.png");

        // 바닥: Tiles/Grass.png가 있으면 화면 전체에 깐다 (없으면 카메라 배경색)
        Sprite grassArt = LoadArt(TileArtDir, "Grass");
        if (grassArt != null)
        {
            var ground = new GameObject("Ground").AddComponent<SpriteRenderer>();
            ground.transform.SetParent(map.transform);
            ground.transform.position = BoardCenter;
            ground.sprite = grassArt;
            ground.drawMode = SpriteDrawMode.Tiled;   // 타일을 반복해서 깐다
            ground.size = new Vector2(30f, 16f);       // 화면보다 넉넉하게
            ground.sortingOrder = -20;
        }

        // 적이 다니는 길 (입구마다 하나. 경유지 P0 → P끝)
        var paths = new List<EnemyPath>();
        for (int k = 0; k < pathList.Length; k++)
        {
            Vector2[] cells = pathList[k];
            EnemyPath path = new GameObject(k == 0 ? "EnemyPath" : "EnemyPath" + (k + 1)).AddComponent<EnemyPath>();
            path.transform.SetParent(map.transform);
            path.loop = loop;
            for (int i = 0; i < cells.Length; i++)
            {
                GameObject p = new GameObject("P" + i);
                p.transform.SetParent(path.transform);
                p.transform.position = Cell(cells[i].x, cells[i].y);
            }
            paths.Add(path);
            DrawRoad(map.transform, cells, loop, square, k);
        }

        // 바위 (유닛을 못 놓는 칸). Tiles/Rock.png가 있으면 그 그림
        if (rocks != null)
        {
            Sprite rockArt = LoadArt(TileArtDir, "Rock");
            foreach (Vector2Int r in rocks)
            {
                var rock = new GameObject($"Rock_{r.x}_{r.y}").AddComponent<SpriteRenderer>();
                rock.transform.SetParent(map.transform);
                rock.transform.position = Cell(r.x, r.y);
                rock.transform.localScale = Vector3.one * CellSize * 0.8f;
                rock.sprite = rockArt != null ? rockArt : circle;
                rock.color = rockArt != null ? Color.white : new Color(0.45f, 0.45f, 0.48f);
                rock.sortingOrder = -6;
            }
        }

        // 기지: 길이 판 밖으로 나가기 직전의 마지막 칸 (고리 길에는 없다)
        Vector2 last = pathList[0][pathList[0].Length - 1];
        GameObject baseObj = loop ? null : new GameObject("Base");
        if (baseObj != null)
        {
            baseObj.transform.SetParent(map.transform);
            baseObj.transform.position = Cell(Mathf.Clamp(last.x, 0, Columns - 1), Mathf.Clamp(last.y, 0, Rows - 1));
            baseObj.transform.localScale = new Vector3(1.2f, 1.2f, 1);
            var baseSr = baseObj.AddComponent<SpriteRenderer>();
            Sprite baseArt = LoadArt(TileArtDir, "Base");   // Tiles/Base.png가 있으면 그 그림
            baseSr.sprite = baseArt != null ? baseArt : square;
            baseSr.color = baseArt != null ? Color.white : new Color(0.2f, 0.8f, 0.3f);
            baseSr.sortingOrder = -5;
        }

        // 유닛 배치 격자 (게임 시작 때 길이 아닌 칸마다 자리가 자동으로 생김)
        PlacementGrid grid = new GameObject("PlacementGrid").AddComponent<PlacementGrid>();
        grid.transform.SetParent(map.transform);
        grid.path = paths[0];
        grid.extraPaths = paths.GetRange(1, paths.Count - 1);
        if (rocks != null) grid.blockedCells = new List<Vector2Int>(rocks);
        grid.spotPrefab = spotPrefab;
        grid.transform.position = BoardCenter;
        grid.cellSize = CellSize;
        grid.columns = Columns;
        grid.rows = Rows;
        grid.unitScale = UnitScale;
        grid.roadHalfWidth = RoadWidth / 2f;
        grid.insideLoopOnly = loop;

        // 위아래 UI 바에 칸이 가려지지 않게 카메라를 조금 멀리
        Camera.main.orthographicSize = 5.6f;

        // 게임 시스템 오브젝트
        GameObject systems = new GameObject("GameSystems");
        var gm = systems.AddComponent<GameManager>();
        gm.stage = stage;
        var spawner = systems.AddComponent<WaveSpawner>();
        spawner.path = paths[0];
        spawner.extraPaths = paths.GetRange(1, paths.Count - 1);
        var summoner = systems.AddComponent<UnitSummoner>();
        summoner.database = db;
        summoner.drawCost = 30;
        summoner.drawCostIncrease = 0;
        systems.AddComponent<GameHUD>();

        EditorSceneManager.SaveScene(scene);
        return scenePath;
    }

    // 길 그림 (경유지 사이를 막대로 채움). Tiles/Road.png가 있으면 그 그림을 반복해서 깐다
    static void DrawRoad(Transform map, Vector2[] cells, bool loop, Sprite square, int index)
    {
        Sprite roadArt = LoadArt(TileArtDir, "Road");
        GameObject road = new GameObject(index == 0 ? "RoadVisual" : "RoadVisual" + (index + 1));
        road.transform.SetParent(map);
        Vector3[] points = new Vector3[cells.Length];
        for (int i = 0; i < points.Length; i++) points[i] = Cell(cells[i].x, cells[i].y);
        int segments = loop ? points.Length : points.Length - 1;
        for (int i = 0; i < segments; i++)
        {
            Vector3 a = points[i], b = points[(i + 1) % points.Length];
            GameObject seg = new GameObject("Road" + (i + 1));
            seg.transform.SetParent(road.transform);
            seg.transform.position = (a + b) / 2f;
            float len = Vector3.Distance(a, b) + RoadWidth;
            bool horizontal = Mathf.Abs(a.y - b.y) < 0.01f;
            Vector2 size = horizontal ? new Vector2(len, RoadWidth) : new Vector2(RoadWidth, len);
            var sr = seg.AddComponent<SpriteRenderer>();
            sr.sortingOrder = -10;
            if (roadArt != null)
            {
                sr.sprite = roadArt;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
            }
            else
            {
                seg.transform.localScale = new Vector3(size.x, size.y, 1);
                sr.sprite = square;
                sr.color = new Color(0.55f, 0.4f, 0.25f);
            }
        }
    }

    // 타이틀(스테이지 선택) 씬
    static void BuildTitleScene((string scene, string dataPath)[] stages)
    {
        var scene = NewSceneFromTemplate(TitleScenePath);
        var menu = new GameObject("TitleMenu").AddComponent<TitleMenu>();
        menu.endlessScene = "Endless";
        foreach (var (sceneName, dataPath) in stages)
        {
            menu.stages.Add(new TitleMenu.StageEntry
            {
                sceneName = sceneName,
                data = AssetDatabase.LoadAssetAtPath<StageData>(dataPath),
            });
        }
        EditorSceneManager.SaveScene(scene);
    }

    // 흰색 사각형/원 그림을 PNG로 만들어 스프라이트로 가져온다
    static Sprite MakeSprite(string name, bool isCircle)
    {
        string path = $"{SpriteDir}/{name}.png";
        if (!File.Exists(path))
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool inside = !isCircle || new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude <= r;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 64;   // 64픽셀 = 1칸
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // 유닛 프리팹: 본체(색 사각형) + 등급 테두리(자식, 본체 뒤에 조금 크게)
    static Tower SaveUnit(string fileName, string displayName, Color color, float range, float fireRate, float damage,
        Sprite square, Projectile projectile, System.Action<Tower> extra)
    {
        return SavePrefab<Tower>(fileName, square, color, 0.7f, 5, t =>
        {
            t.towerName = displayName; t.range = range; t.fireRate = fireRate; t.damage = damage;
            t.projectilePrefab = projectile;
            extra?.Invoke(t);

            var frame = new GameObject("GradeFrame");
            frame.transform.SetParent(t.transform, false);
            frame.transform.localScale = new Vector3(1.3f, 1.3f, 1);
            var sr = frame.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = Color.gray;
            sr.sortingOrder = 4;
            t.gradeFrame = sr;
        });
    }

    // 적 머리 위 체력바: HealthBar(빈 오브젝트) 아래에 배경 + 채움 막대
    static void AddHealthBar(Enemy enemy, Sprite square)
    {
        var bar = new GameObject("HealthBar").AddComponent<EnemyHealthBar>();
        bar.transform.SetParent(enemy.transform, false);

        bar.background = MakeBarPart("Background", bar.transform, square, new Color(0.1f, 0.1f, 0.1f, 0.8f), 20);
        bar.fill = MakeBarPart("Fill", bar.transform, square, bar.fullColor, 21);
    }

    static SpriteRenderer MakeBarPart(string name, Transform parent, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    static T LoadPrefab<T>(string name) where T : Component
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab").GetComponent<T>();
    }

    // ── 직접 그린 그림 ──
    // Assets/02_Sprites/Units/Unit_Basic.png 처럼 프리팹 이름과 같은 파일이 있으면 그 그림을 쓴다.
    // 넣을 수 있는 그림 목록은 각 폴더의 README.md 참고.
    internal const string UnitArtDir = SpriteDir + "/Units";
    internal const string EnemyArtDir = SpriteDir + "/Enemies";
    internal const string TileArtDir = SpriteDir + "/Tiles";
    internal const string EffectArtDir = SpriteDir + "/Effects";

    static Sprite ArtFor(string prefabName)
    {
        if (prefabName.StartsWith("Unit_")) return LoadArt(UnitArtDir, prefabName);
        if (prefabName.StartsWith("Enemy_")) return LoadArt(EnemyArtDir, prefabName);
        if (prefabName == "Projectile") return LoadArt(EffectArtDir, prefabName);
        return null;
    }

    static Sprite LoadArt(string dir, string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}/{name}.png");
    }

    // 스프라이트 + 컴포넌트가 붙은 프리팹을 저장한다
    static T SavePrefab<T>(string name, Sprite sprite, Color color, float scale, int sortingOrder,
        System.Action<T> configure) where T : Component
    {
        var go = new GameObject(name);
        go.transform.localScale = new Vector3(scale, scale, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        // 직접 그린 그림이 있으면 그 그림을 원래 색 그대로 쓴다 (없으면 색 입힌 네모/원)
        Sprite art = ArtFor(name);
        sr.sprite = art != null ? art : sprite;
        sr.color = art != null ? Color.white : color;
        sr.sortingOrder = sortingOrder;
        T comp = go.AddComponent<T>();
        configure?.Invoke(comp);

        string path = $"{PrefabDir}/{name}.prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved.GetComponent<T>();
    }
}
