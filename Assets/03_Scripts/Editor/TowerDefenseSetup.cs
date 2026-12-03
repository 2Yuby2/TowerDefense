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
    const string ScenePath = "Assets/01_Scenes/Stage1.unity";
    const string SceneTemplate = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

    [MenuItem("TowerDefense/샘플 씬 다시 만들기")]
    static void SetupFromMenu()
    {
        if (!EditorUtility.DisplayDialog("샘플 씬 만들기",
                "샘플 스프라이트, 프리팹, Stage1 데이터, Stage1 씬을 새로 만들어 덮어씁니다. 계속할까요?",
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
            e.maxHp = 10; e.speed = 1.5f; e.goldReward = 5; e.damageToBase = 1;
            AddHealthBar(e, square);
        });
        Enemy fastEnemy = SavePrefab<Enemy>("Enemy_Fast", circle, new Color(1f, 0.6f, 0.1f), 0.35f, 10, e =>
        {
            e.maxHp = 5; e.speed = 3f; e.goldReward = 3; e.damageToBase = 1;
            AddHealthBar(e, square);
        });

        // 예전 버전의 타워 프리팹 정리
        AssetDatabase.DeleteAsset(PrefabDir + "/Tower_Basic.prefab");
        AssetDatabase.DeleteAsset(PrefabDir + "/Tower_Sniper.prefab");

        // 유닛 (뽑기로 나오는 타워들)
        Tower basic = SaveUnit("Unit_Basic", "기본 타워", new Color(0.3f, 0.4f, 0.9f), 2.5f, 1.5f, 3f, square, projectile);
        Tower rapid = SaveUnit("Unit_Rapid", "연사 타워", new Color(0.3f, 0.75f, 0.35f), 2f, 4f, 1f, square, projectile);
        Tower sniper = SaveUnit("Unit_Sniper", "저격 타워", new Color(0.6f, 0.3f, 0.9f), 5f, 0.6f, 12f, square, projectile);
        Tower cannon = SaveUnit("Unit_Cannon", "대포 타워", new Color(0.85f, 0.35f, 0.3f), 2.5f, 0.8f, 15f, square, projectile);
        Tower legend = SaveUnit("Unit_Legend", "전설 타워", new Color(1f, 0.55f, 0.8f), 3.5f, 3f, 10f, square, projectile);

        // 등급과 확률
        UnitDatabase db = ScriptableObject.CreateInstance<UnitDatabase>();
        db.grades = new List<UnitGrade>
        {
            new UnitGrade { gradeName = "일반", color = new Color(0.6f, 0.6f, 0.6f), weight = 70, sellPrice = 15, units = new List<Tower> { basic, rapid } },
            new UnitGrade { gradeName = "희귀", color = new Color(0.2f, 0.75f, 1f), weight = 25, sellPrice = 40, units = new List<Tower> { sniper, cannon } },
            new UnitGrade { gradeName = "전설", color = new Color(1f, 0.8f, 0.1f), weight = 5, sellPrice = 100, units = new List<Tower> { legend } },
        };
        string dbPath = DataDir + "/UnitDatabase.asset";
        AssetDatabase.DeleteAsset(dbPath);
        AssetDatabase.CreateAsset(db, dbPath);

        BuildSpot spotPrefab = SavePrefab<BuildSpot>("BuildSpot", square, new Color(1f, 1f, 1f, 0.12f), 0.9f, 0, null);

        // ── 3. 스테이지 데이터 (웨이브 3개 샘플) ──
        StageData stage = ScriptableObject.CreateInstance<StageData>();
        stage.stageName = "스테이지 1";
        stage.startGold = 120;
        stage.startLives = 10;
        stage.waves = new List<Wave>
        {
            new Wave { clearBonusGold = 20, groups = new List<SpawnGroup> {
                new SpawnGroup { enemyPrefab = enemy, count = 6, interval = 1.2f } } },
            new Wave { clearBonusGold = 30, groups = new List<SpawnGroup> {
                new SpawnGroup { enemyPrefab = enemy, count = 8, interval = 1f },
                new SpawnGroup { enemyPrefab = fastEnemy, count = 5, interval = 0.6f, delayBefore = 2f } } },
            new Wave { clearBonusGold = 50, groups = new List<SpawnGroup> {
                new SpawnGroup { enemyPrefab = fastEnemy, count = 10, interval = 0.5f },
                new SpawnGroup { enemyPrefab = enemy, count = 12, interval = 0.7f, delayBefore = 1f } } },
        };
        string stagePath = DataDir + "/Stage1.asset";
        AssetDatabase.DeleteAsset(stagePath);
        AssetDatabase.CreateAsset(stage, stagePath);

        // ── 4. 씬 ──
        AssetDatabase.DeleteAsset(ScenePath);
        AssetDatabase.CopyAsset(SceneTemplate, ScenePath);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 씬을 열면 메모리의 에셋 참조가 끊길 수 있어서 파일에서 다시 불러온다
        square = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "/Square.png");
        spotPrefab = LoadPrefab<BuildSpot>("BuildSpot");
        stage = AssetDatabase.LoadAssetAtPath<StageData>(stagePath);
        db = AssetDatabase.LoadAssetAtPath<UnitDatabase>(dbPath);

        // 적이 다니는 길 (경유지 P0 → P7)
        Vector3[] points =
        {
            new Vector3(-9.5f, 3f), new Vector3(-5f, 3f), new Vector3(-5f, -2f), new Vector3(0f, -2f),
            new Vector3(0f, 2f), new Vector3(5f, 2f), new Vector3(5f, -3f), new Vector3(9.5f, -3f),
        };
        GameObject map = new GameObject("Map");
        EnemyPath path = new GameObject("EnemyPath").AddComponent<EnemyPath>();
        path.transform.SetParent(map.transform);
        for (int i = 0; i < points.Length; i++)
        {
            GameObject p = new GameObject("P" + i);
            p.transform.SetParent(path.transform);
            p.transform.position = points[i];
        }

        // 길 그림 (경유지 사이를 갈색 막대로 채움)
        GameObject road = new GameObject("RoadVisual");
        road.transform.SetParent(map.transform);
        for (int i = 1; i < points.Length; i++)
        {
            Vector3 a = points[i - 1], b = points[i];
            GameObject seg = new GameObject("Road" + i);
            seg.transform.SetParent(road.transform);
            seg.transform.position = (a + b) / 2f;
            float len = Vector3.Distance(a, b) + 0.8f;
            bool horizontal = Mathf.Abs(a.y - b.y) < 0.01f;
            seg.transform.localScale = horizontal ? new Vector3(len, 0.8f, 1) : new Vector3(0.8f, len, 1);
            var sr = seg.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.55f, 0.4f, 0.25f);
            sr.sortingOrder = -10;
        }

        // 기지 (길의 끝)
        GameObject baseObj = new GameObject("Base");
        baseObj.transform.SetParent(map.transform);
        baseObj.transform.position = new Vector3(8.6f, -3f);
        baseObj.transform.localScale = new Vector3(1.2f, 1.2f, 1);
        var baseSr = baseObj.AddComponent<SpriteRenderer>();
        baseSr.sprite = square;
        baseSr.color = new Color(0.2f, 0.8f, 0.3f);
        baseSr.sortingOrder = -5;

        // 유닛 배치 격자 (게임 시작 때 길이 아닌 칸마다 자리가 자동으로 생김)
        PlacementGrid grid = new GameObject("PlacementGrid").AddComponent<PlacementGrid>();
        grid.transform.SetParent(map.transform);
        grid.path = path;
        grid.spotPrefab = spotPrefab;
        grid.min = new Vector2Int(-9, -4);
        grid.max = new Vector2Int(9, 4);

        // 위아래 UI 바에 칸이 가려지지 않게 카메라를 조금 멀리
        Camera.main.orthographicSize = 5.6f;

        // 게임 시스템 오브젝트
        GameObject systems = new GameObject("GameSystems");
        var gm = systems.AddComponent<GameManager>();
        gm.stage = stage;
        var spawner = systems.AddComponent<WaveSpawner>();
        spawner.path = path;
        var summoner = systems.AddComponent<UnitSummoner>();
        summoner.database = db;
        summoner.drawCost = 30;
        summoner.drawCostIncrease = 0;
        systems.AddComponent<GameHUD>();

        EditorSceneManager.SaveScene(scene);

        // 빌드 설정에 씬 등록 (다시 하기 버튼이 씬을 다시 불러올 수 있게)
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.productName = "TowerDefense";

        AssetDatabase.SaveAssets();
        Debug.Log("[TowerDefenseSetup] 샘플 씬 생성 완료: " + ScenePath);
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
        Sprite square, Projectile projectile)
    {
        return SavePrefab<Tower>(fileName, square, color, 0.7f, 5, t =>
        {
            t.towerName = displayName; t.range = range; t.fireRate = fireRate; t.damage = damage;
            t.projectilePrefab = projectile;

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

    // 스프라이트 + 컴포넌트가 붙은 프리팹을 저장한다
    static T SavePrefab<T>(string name, Sprite sprite, Color color, float scale, int sortingOrder,
        System.Action<T> configure) where T : Component
    {
        var go = new GameObject(name);
        go.transform.localScale = new Vector3(scale, scale, 1);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        T comp = go.AddComponent<T>();
        configure?.Invoke(comp);

        string path = $"{PrefabDir}/{name}.prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return saved.GetComponent<T>();
    }
}
