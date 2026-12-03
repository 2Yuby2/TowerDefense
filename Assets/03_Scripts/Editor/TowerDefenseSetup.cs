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
        });
        Enemy fastEnemy = SavePrefab<Enemy>("Enemy_Fast", circle, new Color(1f, 0.6f, 0.1f), 0.35f, 10, e =>
        {
            e.maxHp = 5; e.speed = 3f; e.goldReward = 3; e.damageToBase = 1;
        });

        Tower basicTower = SavePrefab<Tower>("Tower_Basic", square, new Color(0.25f, 0.5f, 1f), 0.7f, 5, t =>
        {
            t.towerName = "기본 타워"; t.cost = 50; t.range = 2.5f; t.fireRate = 1.5f; t.damage = 3;
            t.projectilePrefab = projectile;
        });
        Tower sniperTower = SavePrefab<Tower>("Tower_Sniper", square, new Color(0.6f, 0.3f, 0.9f), 0.7f, 5, t =>
        {
            t.towerName = "저격 타워"; t.cost = 80; t.range = 5f; t.fireRate = 0.5f; t.damage = 10;
            t.projectilePrefab = projectile;
        });

        BuildSpot spotPrefab = SavePrefab<BuildSpot>("BuildSpot", square, new Color(1f, 1f, 1f, 0.25f), 0.9f, 0, null);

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
        basicTower = LoadPrefab<Tower>("Tower_Basic");
        sniperTower = LoadPrefab<Tower>("Tower_Sniper");
        stage = AssetDatabase.LoadAssetAtPath<StageData>(stagePath);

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

        // 타워 건설 자리
        Vector3[] spots =
        {
            new Vector3(-7f, 1.5f), new Vector3(-3.5f, 1f), new Vector3(-2.5f, -3.5f), new Vector3(-1.5f, 0f),
            new Vector3(1.5f, 0.5f), new Vector3(2.5f, 3.5f), new Vector3(3.5f, -1f), new Vector3(6.5f, -1f),
        };
        GameObject spotsParent = new GameObject("BuildSpots");
        spotsParent.transform.SetParent(map.transform);
        for (int i = 0; i < spots.Length; i++)
        {
            var s = (GameObject)PrefabUtility.InstantiatePrefab(spotPrefab.gameObject, spotsParent.transform);
            s.name = "BuildSpot" + i;
            s.transform.position = spots[i];
        }

        // 게임 시스템 오브젝트
        GameObject systems = new GameObject("GameSystems");
        var gm = systems.AddComponent<GameManager>();
        gm.stage = stage;
        var spawner = systems.AddComponent<WaveSpawner>();
        spawner.path = path;
        var builder = systems.AddComponent<TowerBuilder>();
        builder.towerPrefabs = new[] { basicTower, sniperTower };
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
