using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 실제 Stage1 씬을 불러와서 뽑기/옮기기/판매/합성/웨이브/승패가 제대로 되는지 자동으로 확인한다.
// 실행: Unity 메뉴 Window → General → Test Runner → PlayMode → Run All
public class GameplayTests
{
    GameManager gm;
    UnitSummoner summoner;
    WaveSpawner spawner;

    [UnitySetUp]
    public IEnumerator LoadStage()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Stage1");
        yield return null;
        yield return null;
        gm = GameManager.Instance;
        summoner = UnitSummoner.Instance;
        spawner = WaveSpawner.Instance;
    }

    [TearDown]
    public void ResetTime()
    {
        Time.timeScale = 1f;
    }

    // 테스트가 승리/패배하면 기록이 저장되므로, 끝나면 테스트 전 기록으로 되돌린다
    static readonly string[] RecordScenes =
        { "Stage1", "Stage2", "Stage3", "Stage4", "Stage5", "Stage6", "Stage7", "Stage8", "Stage9", "Stage10", "Endless" };
    readonly Dictionary<string, (bool cleared, int best)> savedRecords = new Dictionary<string, (bool, int)>();

    [OneTimeSetUp]
    public void BackupRecords()
    {
        foreach (string scene in RecordScenes)
            savedRecords[scene] = (StageRecords.IsCleared(scene), StageRecords.BestWave(scene));
    }

    [OneTimeTearDown]
    public void RestoreRecords()
    {
        foreach (var pair in savedRecords)
        {
            StageRecords.Clear(pair.Key);
            StageRecords.Save(pair.Key, pair.Value.best, pair.Value.cleared);
        }
    }

    List<BuildSpot> Occupied()
    {
        var list = new List<BuildSpot>();
        foreach (var s in BuildSpot.All) if (!s.IsEmpty) list.Add(s);
        return list;
    }

    BuildSpot FirstEmpty()
    {
        foreach (var s in BuildSpot.All) if (s.IsEmpty) return s;
        return null;
    }

    void PlaceUnit(BuildSpot spot, int grade, int unitIndex = 0)
    {
        UnitGrade g = summoner.database.grades[grade];
        spot.Place(g.units[unitIndex], grade, g.color);
    }

    [UnityTest]
    public IEnumerator Draw_SpendsGold_AndPlacesUnitOnEmptySpot()
    {
        int gold = gm.Gold;
        summoner.Draw();
        yield return null;

        Assert.AreEqual(gold - summoner.drawCost, gm.Gold);
        Assert.AreEqual(1, Occupied().Count);
        Assert.IsNotNull(summoner.LastDrawn);
    }

    [UnityTest]
    public IEnumerator Grid_CreatesManySpots_NoneOnRoad()
    {
        yield return null;
        var grid = Object.FindAnyObjectByType<PlacementGrid>();
        Assert.Greater(BuildSpot.All.Count, 50);
        foreach (var s in BuildSpot.All)
            Assert.Greater(s.RoadDistance, grid.roadHalfWidth + grid.cellSize * grid.spotFill / 2f - 0.05f, s.name + " 칸이 길 위에 있어요");
    }

    [UnityTest]
    public IEnumerator Draw_PlacesUnitNextToRoad()
    {
        for (int i = 0; i < 4; i++) summoner.Draw();
        yield return null;

        foreach (var s in Occupied())
            Assert.IsTrue(s.NearRoad, s.name + " 칸이 길 옆이 아니에요");
    }

    [UnityTest]
    public IEnumerator Draw_WithoutEnoughGold_DoesNothing()
    {
        while (gm.Gold >= summoner.CurrentDrawCost) summoner.Draw();
        int gold = gm.Gold;
        int count = Occupied().Count;
        summoner.Draw();
        yield return null;

        Assert.AreEqual(gold, gm.Gold);
        Assert.AreEqual(count, Occupied().Count);
    }

    [UnityTest]
    public IEnumerator Drag_Unit_ToEmptySpot_MovesIt()
    {
        BuildSpot from = FirstEmpty();
        PlaceUnit(from, 0);
        Tower unit = from.CurrentTower;
        yield return null;

        BuildSpot to = FirstEmpty();
        summoner.DropOn(from, to);
        yield return null;

        Assert.IsTrue(from.IsEmpty);
        Assert.AreEqual(unit, to.CurrentTower);
        Assert.AreEqual(to.transform.position, unit.transform.position);
        Assert.AreEqual(to, summoner.SelectedSpot);
    }

    [UnityTest]
    public IEnumerator Drag_Unit_OffGrid_ReturnsToSpot()
    {
        BuildSpot from = FirstEmpty();
        PlaceUnit(from, 0);
        Tower unit = from.CurrentTower;
        unit.transform.position = new Vector3(100f, 100f, -0.5f);   // 끌던 중
        yield return null;

        summoner.DropOn(from, null);
        yield return null;

        Assert.AreEqual(unit, from.CurrentTower);
        Assert.AreEqual(from.transform.position, unit.transform.position);
    }

    [UnityTest]
    public IEnumerator Grid_HiddenByDefault_ShownOnlyWhenToggled()
    {
        yield return null;
        BuildSpot spot = BuildSpot.All[0];
        SpriteRenderer sr = spot.GetComponent<SpriteRenderer>();

        Assert.IsFalse(sr.enabled);
        BuildSpot.SetGridVisible(true);
        Assert.IsTrue(sr.enabled);
        BuildSpot.SetGridVisible(false);
        Assert.IsFalse(sr.enabled);
    }

    [UnityTest]
    public IEnumerator Click_Unit_SelectsAndTogglesOff()
    {
        BuildSpot spot = FirstEmpty();
        PlaceUnit(spot, 0);
        yield return null;

        summoner.ClickSpot(spot);
        Assert.AreEqual(spot, summoner.SelectedSpot);
        summoner.ClickSpot(spot);
        Assert.IsNull(summoner.SelectedSpot);
    }

    [UnityTest]
    public IEnumerator Sell_SelectedUnit_GivesGold_AndFreesSpot()
    {
        BuildSpot spot = FirstEmpty();
        PlaceUnit(spot, 1);
        yield return null;

        int gold = gm.Gold;
        int price = summoner.database.grades[1].sellPrice;
        summoner.ClickSpot(spot);
        summoner.SellSelected();
        yield return null;

        Assert.AreEqual(gold + price, gm.Gold);
        Assert.IsTrue(spot.IsEmpty);
        Assert.IsNull(summoner.SelectedSpot);
    }

    [UnityTest]
    public IEnumerator Drag_OntoSameUnit_MergesToNextGrade()
    {
        BuildSpot a = FirstEmpty();
        PlaceUnit(a, 0, 0);
        BuildSpot b = FirstEmpty();
        PlaceUnit(b, 0, 0);
        yield return null;

        summoner.DropOn(a, b);
        yield return null;

        Assert.IsTrue(a.IsEmpty);
        Assert.IsFalse(b.IsEmpty);
        Assert.AreEqual(1, b.CurrentTower.Grade);
        Assert.AreEqual(1, Occupied().Count);
    }

    [UnityTest]
    public IEnumerator Drag_OntoDifferentUnit_SwapsThem()
    {
        BuildSpot a = FirstEmpty();
        PlaceUnit(a, 0, 0);
        BuildSpot b = FirstEmpty();
        PlaceUnit(b, 0, 1);
        yield return null;

        Tower ua = a.CurrentTower;
        Tower ub = b.CurrentTower;
        summoner.DropOn(a, b);
        yield return null;

        Assert.AreEqual(2, Occupied().Count);
        Assert.AreEqual(ub, a.CurrentTower);
        Assert.AreEqual(ua, b.CurrentTower);
        Assert.AreEqual(a.transform.position, ub.transform.position);
        Assert.AreEqual(b.transform.position, ua.transform.position);
    }

    [UnityTest]
    public IEnumerator Drag_MaxGrade_DoesNotMerge()
    {
        int top = summoner.database.GradeCount - 1;
        BuildSpot a = FirstEmpty();
        PlaceUnit(a, top);
        BuildSpot b = FirstEmpty();
        PlaceUnit(b, top);
        yield return null;

        summoner.DropOn(a, b);
        yield return null;

        Assert.AreEqual(2, Occupied().Count);
        Assert.AreEqual(top, b.CurrentTower.Grade);
    }

    [UnityTest]
    public IEnumerator Wave_StartsAutomatically_AfterCountdown()
    {
        Assert.IsTrue(spawner.IsCountingDown);
        Assert.AreEqual(0, spawner.CurrentWave);

        Time.timeScale = 5f;
        yield return new WaitForSeconds(spawner.timeBetweenWaves + 0.3f);

        Assert.AreEqual(1, spawner.CurrentWave);
        Assert.IsTrue(spawner.IsWaveRunning);
    }

    [UnityTest]
    public IEnumerator Wave_StartNow_SkipsCountdown()
    {
        spawner.StartNextWave();
        yield return null;

        Assert.AreEqual(1, spawner.CurrentWave);
        Assert.IsFalse(spawner.IsCountingDown);
    }

    [UnityTest]
    public IEnumerator Speed_Toggle_Between1xAnd15x()
    {
        Assert.AreEqual(1f, Time.timeScale);
        gm.ToggleSpeed();
        Assert.AreEqual(1.5f, Time.timeScale);
        gm.ToggleSpeed();
        Assert.AreEqual(1f, Time.timeScale);
        yield return null;
    }

    [UnityTest]
    public IEnumerator HealthBar_HiddenAtFullHp_ShownAndShrinksWhenHit()
    {
        spawner.StartNextWave();
        yield return null;
        Enemy enemy = Enemy.All[0];
        var bar = enemy.GetComponentInChildren<EnemyHealthBar>();
        yield return null;
        Assert.IsFalse(bar.IsVisible);

        enemy.TakeDamage(enemy.maxHp / 2f);
        yield return null;
        Assert.IsTrue(bar.IsVisible);
        Assert.AreEqual(bar.width / 2f, bar.fill.transform.localScale.x, 0.001f);
        // 적 크기와 상관없이 체력바의 실제 화면 길이가 width와 같은지
        Assert.AreEqual(bar.width / 2f, bar.fill.transform.lossyScale.x, 0.001f);
    }

    // ── 공격 방식 / 적 ──

    Enemy SpawnEnemyAt(Vector3 pos, float hp = 100f)
    {
        Enemy prefab = gm.stage.waves[0].groups[0].enemyPrefab;
        Enemy e = Object.Instantiate(prefab);
        e.maxHp = hp;
        e.Init(Object.FindAnyObjectByType<EnemyPath>());
        e.transform.position = pos;
        return e;
    }

    AttackInfo MakeAttack(AttackType type, float damage)
    {
        return new AttackInfo
        {
            type = type, damage = damage, color = Color.white,
            splashRadius = 1f, slowAmount = 0.5f, slowDuration = 2f,
            chainCount = 2, chainRange = 1.5f, chainFalloff = 1f,
        };
    }

    [UnityTest]
    public IEnumerator Attack_Splash_HitsAllNearby()
    {
        Vector3 c = new Vector3(20f, 20f, 0f);   // 길에서 먼 곳 (타워가 없으니 다른 영향 없음)
        Enemy a = SpawnEnemyAt(c);
        Enemy b = SpawnEnemyAt(c + new Vector3(0.6f, 0f));
        Enemy far = SpawnEnemyAt(c + new Vector3(3f, 0f));
        yield return null;

        MakeAttack(AttackType.Splash, 10f).Hit(a, c);

        Assert.AreEqual(90f, a.Hp, 0.01f);
        Assert.AreEqual(90f, b.Hp, 0.01f);
        Assert.AreEqual(100f, far.Hp, 0.01f);
    }

    [UnityTest]
    public IEnumerator Attack_Slow_SlowsTarget()
    {
        Enemy e = SpawnEnemyAt(new Vector3(20f, 20f, 0f));
        yield return null;

        MakeAttack(AttackType.Slow, 1f).Hit(e, e.transform.position);
        Assert.IsTrue(e.IsSlowed);
        Assert.AreEqual(99f, e.Hp, 0.01f);
    }

    [UnityTest]
    public IEnumerator Attack_Chain_JumpsToNearbyEnemies()
    {
        Vector3 c = new Vector3(20f, 20f, 0f);
        Enemy a = SpawnEnemyAt(c);
        Enemy b = SpawnEnemyAt(c + new Vector3(1f, 0f));
        Enemy d = SpawnEnemyAt(c + new Vector3(2f, 0f));
        Enemy tooFar = SpawnEnemyAt(c + new Vector3(10f, 0f));
        yield return null;

        MakeAttack(AttackType.Chain, 5f).Hit(a, c);

        Assert.AreEqual(95f, a.Hp, 0.01f);
        Assert.AreEqual(95f, b.Hp, 0.01f);
        Assert.AreEqual(95f, d.Hp, 0.01f);
        Assert.AreEqual(100f, tooFar.Hp, 0.01f);
    }

    [UnityTest]
    public IEnumerator Armor_ReducesDamage_ButNotBelow20Percent()
    {
        Enemy e = SpawnEnemyAt(new Vector3(20f, 20f, 0f));
        e.armor = 3f;
        yield return null;

        Assert.AreEqual(7f, e.DamageAfterArmor(10f), 0.01f);
        Assert.AreEqual(0.4f, e.DamageAfterArmor(2f), 0.01f);
    }

    [UnityTest]
    public IEnumerator UnitAndCell_SizeFollowGridSettings()
    {
        var grid = Object.FindAnyObjectByType<PlacementGrid>();
        BuildSpot spot = FirstEmpty();
        PlaceUnit(spot, 0);
        yield return null;

        Assert.AreEqual(grid.cellSize * grid.spotFill, spot.transform.localScale.x, 0.001f);
        Assert.AreEqual(grid.cellSize * grid.unitScale, spot.CurrentTower.transform.localScale.x, 0.001f);

        summoner.ClickSpot(spot);   // 선택하면 1.2배
        Assert.AreEqual(grid.cellSize * grid.unitScale * 1.2f, spot.CurrentTower.transform.localScale.x, 0.001f);
    }

    [UnityTest]
    public IEnumerator Grades_FiveLevels_TopIsMergeOnly()
    {
        yield return null;
        UnitDatabase db = summoner.database;
        Assert.AreEqual(5, db.GradeCount);
        int top = db.GradeCount - 1;
        Assert.IsFalse(db.CanDraw(top));
        for (int i = 0; i < 2000; i++)
            Assert.AreNotEqual(top, db.RollGrade());

        float sum = 0f;
        for (int i = 0; i < db.GradeCount; i++) sum += db.ChancePercent(i);
        Assert.AreEqual(100f, sum, 0.01f);
    }

    static bool WaveHasBoss(Wave w) => w.groups.Exists(g => g.enemyPrefab != null && g.enemyPrefab.isBoss);

    // 10개 스테이지가 다 열리고, 칸이 충분하고, 보스는 보스 스테이지(10, 20…)에서만 나온다
    [UnityTest]
    public IEnumerator AllStages_Load_AndBossesOnlyInBossStages()
    {
        Assert.GreaterOrEqual(GameManager.TotalStages, 10);
        for (int n = 1; n <= 10; n++)
        {
            SceneManager.LoadScene("Stage" + n);
            yield return null;
            yield return null;
            GameManager g = GameManager.Instance;
            Assert.AreEqual(n, g.StageNumber);
            Assert.Greater(BuildSpot.All.Count, 30, $"스테이지 {n} 칸이 너무 적어요");
            bool bossStage = n % 10 == 0;
            Assert.AreEqual(bossStage, g.stage.isBossStage, $"스테이지 {n}");
            Assert.AreEqual(bossStage, g.stage.waves.Exists(WaveHasBoss), $"스테이지 {n} 보스 여부");
            Assert.AreEqual(n < 10, g.HasNextStage, $"스테이지 {n} 다음 스테이지");
        }
    }

    [UnityTest]
    public IEnumerator Select_ShowsRange_DeselectHidesIt()
    {
        BuildSpot spot = FirstEmpty();
        PlaceUnit(spot, 0);
        yield return null;

        summoner.ClickSpot(spot);
        Assert.IsNotNull(GameObject.Find(spot.CurrentTower.towerName + " 사거리"));
        summoner.ClickSpot(spot);
        Assert.IsNull(GameObject.Find(spot.CurrentTower.towerName + " 사거리"));   // 비활성이면 Find에 안 잡힘
    }

    [UnityTest]
    public IEnumerator HUD_IsBuilt_AndBlocksClicksOnBars()
    {
        yield return null;
        Assert.IsNotNull(GameHUD.Instance);
        Assert.IsTrue(GameHUD.IsOverHUD(new Vector2(5f, Screen.height - 5f)));   // 위쪽 바
        Assert.IsTrue(GameHUD.IsOverHUD(new Vector2(5f, 5f)));                   // 아래쪽 바
        Assert.IsFalse(GameHUD.IsOverHUD(new Vector2(Screen.width / 2f, Screen.height / 2f)));
    }

    [UnityTest]
    public IEnumerator FullGame_StrongUnits_Win()
    {
        int top = summoner.database.GradeCount - 1;
        foreach (var s in BuildSpot.All) PlaceUnit(s, top);

        Time.timeScale = 20f;
        float limit = Time.realtimeSinceStartup + 60f;
        yield return new WaitUntil(() => gm.IsOver || Time.realtimeSinceStartup > limit);

        Assert.AreEqual(GameState.Win, gm.State, $"웨이브 {spawner.CurrentWave}, 목숨 {gm.Lives}");
        Assert.AreEqual(spawner.TotalWaves, spawner.CurrentWave);
        Assert.Greater(gm.Gold, gm.stage.startGold);   // 처치 보상 + 웨이브 보너스를 받았는지
    }

    [UnityTest]
    public IEnumerator FullGame_NoUnits_Lose()
    {
        Time.timeScale = 20f;
        float limit = Time.realtimeSinceStartup + 60f;
        yield return new WaitUntil(() => gm.IsOver || Time.realtimeSinceStartup > limit);

        Assert.AreEqual(GameState.Lose, gm.State);
        Assert.AreEqual(0, gm.Lives);
    }

    // ── 등급 강화 ──

    [UnityTest]
    public IEnumerator Upgrade_SpendsGold_AndRaisesDamageOfThatGradeOnly()
    {
        BuildSpot common = FirstEmpty();
        PlaceUnit(common, 0);
        BuildSpot rare = FirstEmpty();
        PlaceUnit(rare, 1);
        yield return null;

        float commonBase = common.CurrentTower.damage;
        float rareBase = rare.CurrentTower.damage;
        int gold = gm.Gold;
        int cost = summoner.UpgradeCost(0);

        Assert.IsTrue(summoner.Upgrade(0));
        Assert.AreEqual(gold - cost, gm.Gold);
        Assert.AreEqual(1, summoner.UpgradeLevel(0));
        Assert.Greater(summoner.UpgradeCost(0), cost);   // 다음 강화는 더 비싸다
        Assert.AreEqual(commonBase * (1f + summoner.upgradeDamagePerLevel), common.CurrentTower.Damage, 0.001f);
        Assert.AreEqual(rareBase, rare.CurrentTower.Damage, 0.001f);
        Assert.AreEqual(common.CurrentTower.Damage, new AttackInfo(common.CurrentTower).damage, 0.001f);

        // 강화 후에 새로 놓은 같은 등급 유닛도 강해진다
        BuildSpot later = FirstEmpty();
        PlaceUnit(later, 0);
        Assert.AreEqual(later.CurrentTower.damage * (1f + summoner.upgradeDamagePerLevel), later.CurrentTower.Damage, 0.001f);
    }

    [UnityTest]
    public IEnumerator Upgrade_WithoutGold_OrAtMax_DoesNothing()
    {
        yield return null;
        gm.TrySpendGold(gm.Gold);   // 골드 0
        Assert.IsFalse(summoner.Upgrade(0));
        Assert.AreEqual(0, summoner.UpgradeLevel(0));

        gm.AddGold(100000);
        for (int i = 0; i < summoner.maxUpgradeLevel; i++) Assert.IsTrue(summoner.Upgrade(0));
        int gold = gm.Gold;
        Assert.IsTrue(summoner.IsMaxUpgrade(0));
        Assert.IsFalse(summoner.Upgrade(0));
        Assert.AreEqual(gold, gm.Gold);
    }

    [UnityTest]
    public IEnumerator UpgradeWindow_And_DrawWindow_OpenOneAtATime()
    {
        yield return null;
        GameHUD.DrawWindowOpen = true;
        GameHUD.UpgradeWindowOpen = true;
        Assert.IsFalse(GameHUD.DrawWindowOpen);
        GameHUD.DrawWindowOpen = true;
        Assert.IsFalse(GameHUD.UpgradeWindowOpen);
        GameHUD.DrawWindowOpen = false;
    }

    // ── 레전드 이상 연출 ──

    [UnityTest]
    public IEnumerator Merge_IntoLegend_ShowsJackpot_ButNormalMergeDoesNot()
    {
        BuildSpot a = FirstEmpty();
        PlaceUnit(a, 0);
        BuildSpot b = FirstEmpty();
        PlaceUnit(b, 0);
        yield return null;
        summoner.DropOn(a, b);
        Assert.IsFalse(GameHUD.JackpotShowing);

        int legend = summoner.jackpotGrade;
        BuildSpot c = FirstEmpty();
        PlaceUnit(c, legend - 1);
        BuildSpot d = FirstEmpty();
        PlaceUnit(d, legend - 1);
        summoner.DropOn(c, d);
        Assert.AreEqual(legend, d.CurrentTower.Grade);
        Assert.IsTrue(GameHUD.JackpotShowing);

        yield return new WaitForSecondsRealtime(2.6f);   // 연출은 잠깐 뒤에 사라진다
        Assert.IsFalse(GameHUD.JackpotShowing);
    }

    // ── 타이틀 / 스테이지 선택 ──

    [UnityTest]
    public IEnumerator Title_StageSelect_UnlocksInOrder()
    {
        // 기록을 비운 상태에서 시작 (테스트가 끝나면 원래 기록으로 되돌린다)
        foreach (string scene in RecordScenes) StageRecords.Clear(scene);

        gm.GoToTitle();
        yield return null;
        yield return null;
        var menu = Object.FindAnyObjectByType<TitleMenu>();
        Assert.IsNotNull(menu);
        Assert.IsNull(GameManager.Instance);
        Assert.GreaterOrEqual(menu.stages.Count, 10);

        menu.StartGame();
        Assert.IsTrue(menu.StageSelectOpen);
        Assert.IsTrue(menu.IsUnlocked(0));    // 스테이지 1은 처음부터 열림
        Assert.IsFalse(menu.IsUnlocked(1));   // 스테이지 2는 잠김
        Assert.IsFalse(menu.IsUnlocked(9));

        // 잠긴 스테이지는 눌러도 안 들어간다
        menu.PlayStage(1);
        yield return null;
        yield return null;
        Assert.AreEqual("Title", SceneManager.GetActiveScene().name);

        // 스테이지 1을 깨면 스테이지 2가 열린다
        StageRecords.Save("Stage1", 5, true);
        Assert.IsTrue(menu.IsUnlocked(1));
        Assert.IsFalse(menu.IsUnlocked(2));

        menu.PlayStage(1);
        yield return null;
        yield return null;
        Assert.AreEqual("Stage2", SceneManager.GetActiveScene().name);
        Assert.IsNotNull(GameManager.Instance);
    }

    [UnityTest]
    public IEnumerator Win_Stage1_MovesToStage2Automatically()
    {
        yield return null;
        Assert.IsTrue(gm.HasNextStage);
        gm.nextStageDelay = 0.3f;
        gm.Win();
        Assert.IsTrue(gm.MovingToNextStage);
        yield return null;
        Assert.IsFalse(GameObject.Find("GameOver"), "다음 스테이지가 있으면 승리 창이 안 나와야 해요");
        Assert.AreEqual("Stage1", SceneManager.GetActiveScene().name);   // 바로 넘어가지 않고 잠깐 기다린다

        yield return new WaitForSecondsRealtime(0.5f);
        yield return null;

        GameManager gm2 = GameManager.Instance;
        Assert.IsNotNull(gm2);
        Assert.AreEqual("Stage2", SceneManager.GetActiveScene().name);
        Assert.AreEqual(2, gm2.StageNumber);
        Assert.Greater(BuildSpot.All.Count, 40);
        Assert.IsTrue(gm2.HasNextStage);   // 스테이지 3으로 이어진다
    }

    [Test]
    public void StageRecords_KeepBestWave_AndClear()
    {
        const string scene = "TestOnlyScene";
        StageRecords.Clear(scene);
        StageRecords.Save(scene, 3, false);
        StageRecords.Save(scene, 2, false);   // 더 낮은 기록은 무시
        Assert.AreEqual(3, StageRecords.BestWave(scene));
        Assert.IsFalse(StageRecords.IsCleared(scene));
        StageRecords.Save(scene, 5, true);
        Assert.IsTrue(StageRecords.IsCleared(scene));
        StageRecords.Clear(scene);
        Assert.AreEqual(0, StageRecords.BestWave(scene));
    }

    // ── 설정 / 언어 ──

    [UnityTest]
    public IEnumerator Settings_OpensFromTopBar_AndBlocksClicks()
    {
        yield return null;
        SettingsWindow settings = GameHUD.Instance.Settings;
        Assert.IsFalse(settings.IsOpen);
        Assert.IsFalse(GameHUD.IsOverHUD(new Vector2(Screen.width / 2f, Screen.height / 2f)));

        GameObject.Find("SettingsButton").GetComponent<Button>().onClick.Invoke();
        Assert.IsTrue(settings.IsOpen);
        Assert.IsTrue(GameHUD.IsOverHUD(new Vector2(Screen.width / 2f, Screen.height / 2f)));   // 창 뒤 맵은 안 눌린다
        Assert.IsNull(GameObject.Find("SfxButton"), "효과음 버튼은 위쪽 바가 아니라 설정 창 안에 있어야 해요");
    }

    [UnityTest]
    public IEnumerator Language_English_TranslatesLabelsAndNames()
    {
        Language before = Loc.Current;
        try
        {
            Loc.Current = Language.Korean;
            yield return null;
            Text exit = GameObject.Find("ExitButton").GetComponentInChildren<Text>();
            Assert.AreEqual("나가기", exit.text);

            Loc.Current = Language.English;
            yield return null;
            Assert.AreEqual("Exit", exit.text);                    // 이미 만든 버튼 글자도 바로 바뀐다
            Assert.AreEqual("Basic Tower", Loc.T("기본 타워"));
            Assert.AreEqual("Legend", Loc.T("레전드"));
            Assert.AreEqual("Wave 3 start!", Loc.F("웨이브 {0} 시작!", 3));
            Assert.AreEqual("표에 없는 문장", Loc.T("표에 없는 문장"));   // 번역이 없으면 그대로

            PlaceUnit(FirstEmpty(), 0);
            summoner.ClickSpot(BuildSpot.All.Find(s => !s.IsEmpty));
            yield return null;
            string info = GameObject.Find("Info").GetComponent<Text>().text;
            StringAssert.Contains("ATK", info);
        }
        finally
        {
            Loc.Current = before;
        }
    }

    // ── 무한 모드 ──

    [UnityTest]
    public IEnumerator Endless_WavesGrowForever_WithBossEvery5()
    {
        SceneManager.LoadScene("Endless");
        yield return null;
        yield return null;
        GameManager egm = GameManager.Instance;
        StageData stage = egm.stage;
        Assert.IsTrue(stage.endless);
        Assert.IsTrue(WaveSpawner.Instance.IsEndless);
        Assert.IsFalse(egm.HasNextStage);
        Assert.Greater(BuildSpot.All.Count, 20);

        int Count(Wave w) { int c = 0; foreach (var g in w.groups) c += g.count; return c; }
        bool HasBoss(Wave w) => w.groups.Exists(g => g.enemyPrefab != null && g.enemyPrefab.isBoss);

        Assert.Greater(Count(stage.MakeEndlessWave(10)), Count(stage.MakeEndlessWave(1)));
        Assert.Greater(stage.MakeEndlessWave(10).groups[0].hpMultiplier, stage.MakeEndlessWave(1).groups[0].hpMultiplier);
        Assert.IsFalse(HasBoss(stage.MakeEndlessWave(4)));
        Assert.IsTrue(HasBoss(stage.MakeEndlessWave(5)));
        Assert.IsTrue(HasBoss(stage.MakeEndlessWave(100)));
    }

    [UnityTest]
    public IEnumerator Endless_NeverWins_AndSavesBestWaveOnLose()
    {
        SceneManager.LoadScene("Endless");
        yield return null;
        yield return null;
        GameManager egm = GameManager.Instance;
        WaveSpawner es = WaveSpawner.Instance;
        UnitSummoner eu = UnitSummoner.Instance;
        StageRecords.Clear("Endless");

        int top = eu.database.GradeCount - 1;
        foreach (var s in BuildSpot.All)
        {
            UnitGrade g = eu.database.grades[top];
            s.Place(g.units[0], top, g.color);
        }

        // 강한 유닛으로 몇 웨이브를 넘겨도 승리로 끝나지 않는다
        Time.timeScale = 20f;
        float limit = Time.realtimeSinceStartup + 40f;
        yield return new WaitUntil(() => es.CurrentWave >= 4 || egm.IsOver || Time.realtimeSinceStartup > limit);
        Assert.GreaterOrEqual(es.CurrentWave, 4);
        Assert.IsFalse(egm.IsOver);

        // 체력 배율이 실제로 나온 적에 적용된다
        limit = Time.realtimeSinceStartup + 20f;
        yield return new WaitUntil(() => Enemy.All.Exists(e => e.enemyName == "일반 적") || Time.realtimeSinceStartup > limit);
        Enemy basic = Enemy.All.Find(e => e.enemyName == "일반 적");
        Assert.IsNotNull(basic);
        Assert.Greater(basic.maxHp, 10f);   // 원래 체력 10보다 크다

        egm.Lose();
        Assert.AreEqual(es.CurrentWave, StageRecords.BestWave("Endless"));
        Assert.IsFalse(StageRecords.IsCleared("Endless"));
    }

    [UnityTest]
    public IEnumerator Title_HasEndlessButton_ThatLoadsEndless()
    {
        gm.GoToTitle();
        yield return null;
        yield return null;
        var menu = Object.FindAnyObjectByType<TitleMenu>();
        Assert.IsNotNull(GameObject.Find("Endless"));
        menu.StartEndless();
        yield return null;
        yield return null;
        Assert.AreEqual("Endless", SceneManager.GetActiveScene().name);
        Assert.IsTrue(GameManager.Instance.stage.endless);
    }

    // ── 무한 모드 고리 맵 ──

    IEnumerator LoadEndless()
    {
        SceneManager.LoadScene("Endless");
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator Endless_RingMap_EnemiesKeepCircling_NoLifeLost()
    {
        yield return LoadEndless();
        GameManager egm = GameManager.Instance;
        EnemyPath path = Object.FindAnyObjectByType<EnemyPath>();
        Assert.IsTrue(path.loop);
        Assert.IsTrue(egm.UsesEnemyLimit);
        Assert.IsNull(GameObject.Find("Base"));

        // 유닛 칸은 고리 안쪽에만 있다 (가운데 칸은 있고, 고리 바깥 칸은 하나도 없다)
        Vector3 center = Object.FindAnyObjectByType<PlacementGrid>().transform.position;
        Assert.IsTrue(BuildSpot.All.Exists(s => Vector3.Distance(s.transform.position, center) < 0.1f));
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 p = path.GetPoint(i);
            minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x);
            minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y);
        }
        foreach (BuildSpot s in BuildSpot.All)
        {
            Vector3 p = s.transform.position;
            Assert.IsTrue(p.x > minX && p.x < maxX && p.y > minY && p.y < maxY, s.name + " 칸이 고리 바깥에 있어요");
        }

        // 적 하나를 한 바퀴 넘게 돌려도 사라지지 않고 목숨도 그대로
        Enemy prefab = egm.stage.endlessFast;
        Enemy e = Object.Instantiate(prefab);
        e.Init(path);
        float loopLength = 0f;
        for (int i = 0; i < path.SegmentCount; i++) { path.GetSegment(i, out var a, out var b); loopLength += Vector3.Distance(a, b); }

        int lives = egm.Lives;
        Time.timeScale = 20f;
        float limit = Time.realtimeSinceStartup + 20f;
        yield return new WaitUntil(() => e == null || e.DistanceTravelled > loopLength * 1.2f || Time.realtimeSinceStartup > limit);
        Assert.IsNotNull(e);
        Assert.Greater(e.DistanceTravelled, loopLength * 1.2f);
        Assert.AreEqual(lives, egm.Lives);
    }

    [UnityTest]
    public IEnumerator Endless_TooManyEnemies_Loses()
    {
        yield return LoadEndless();
        GameManager egm = GameManager.Instance;
        EnemyPath path = Object.FindAnyObjectByType<EnemyPath>();
        egm.MaxAliveEnemies = 3;
        for (int i = 0; i < 2; i++) Object.Instantiate(egm.stage.endlessBasic).Init(path);
        yield return null;
        Assert.IsFalse(egm.IsOver);

        Object.Instantiate(egm.stage.endlessBasic).Init(path);
        yield return null;
        yield return null;
        Assert.AreEqual(GameState.Lose, egm.State);
    }

    // ── 스테이지 3~10의 새 요소 ──

    IEnumerator LoadScene(string name)
    {
        SceneManager.LoadScene(name);
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator Stage3_TwoEntrances_EnemiesComeFromBoth()
    {
        yield return LoadScene("Stage3");
        WaveSpawner sp = WaveSpawner.Instance;
        Assert.AreEqual(1, sp.extraPaths.Count);
        Vector3 startA = sp.path.GetPoint(0), startB = sp.extraPaths[0].GetPoint(0);

        sp.StartNextWave();
        yield return new WaitForSeconds(0.9f);   // 2마리쯤 나올 때까지
        Assert.GreaterOrEqual(Enemy.All.Count, 2);
        Assert.IsTrue(Enemy.All.Exists(e => Vector3.Distance(e.transform.position, startA) < 2f), "위 입구");
        Assert.IsTrue(Enemy.All.Exists(e => Vector3.Distance(e.transform.position, startB) < 2f), "아래 입구");
    }

    [UnityTest]
    public IEnumerator Stage6_Rocks_BlockUnitSpots()
    {
        yield return LoadScene("Stage6");
        var grid = Object.FindAnyObjectByType<PlacementGrid>();
        Assert.Greater(grid.blockedCells.Count, 0);
        foreach (Vector2Int c in grid.blockedCells)
        {
            Vector3 pos = grid.CellToWorld(c.x, c.y);
            Assert.IsFalse(BuildSpot.All.Exists(s => Vector3.Distance(s.transform.position, pos) < 0.1f), $"바위 칸 {c}에 자리가 있어요");
        }
    }

    [UnityTest]
    public IEnumerator Regen_HealsAfterNotBeingHit()
    {
        Enemy e = SpawnEnemyAt(new Vector3(20f, 20f, 0f), 100f);
        e.speed = 0f;
        e.regenPerSecond = 50f;
        e.regenDelay = 0.3f;
        e.TakeDamage(60f);
        float hurt = e.Hp;
        yield return new WaitForSeconds(0.15f);
        Assert.AreEqual(hurt, e.Hp, 0.01f);       // 맞은 직후에는 안 찬다
        yield return new WaitForSeconds(0.6f);
        Assert.Greater(e.Hp, hurt + 5f);           // 잠시 뒤 다시 찬다
        Assert.LessOrEqual(e.Hp, e.maxHp);
    }

    [UnityTest]
    public IEnumerator Shield_BlocksFirstHits()
    {
        Enemy prefab = gm.stage.waves[0].groups[0].enemyPrefab;
        Enemy e = Object.Instantiate(prefab);
        e.maxHp = 100f;
        e.shieldHits = 2;
        e.Init(Object.FindAnyObjectByType<EnemyPath>());
        e.transform.position = new Vector3(20f, 20f, 0f);
        yield return null;

        e.TakeDamage(30f);
        e.TakeDamage(30f);
        Assert.AreEqual(100f, e.Hp, 0.01f);
        Assert.AreEqual(0, e.ShieldLeft);
        e.TakeDamage(30f);
        Assert.AreEqual(70f, e.Hp, 0.01f);
    }

    [UnityTest]
    public IEnumerator Splitter_SpawnsChildrenOnDeath()
    {
        yield return LoadScene("Stage7");
        Enemy spiderPrefab = null;
        foreach (Wave w in GameManager.Instance.stage.waves)
            foreach (SpawnGroup g in w.groups)
                if (g.enemyPrefab.splitInto != null) spiderPrefab = g.enemyPrefab;
        Assert.IsNotNull(spiderPrefab);

        Enemy spider = Object.Instantiate(spiderPrefab);
        spider.Init(WaveSpawner.Instance.path);
        spider.speed = 0f;
        yield return null;
        int before = Enemy.All.Count;
        spider.TakeDamage(10000f);
        yield return null;
        Assert.AreEqual(before - 1 + spiderPrefab.splitCount, Enemy.All.Count);
        Assert.IsTrue(Enemy.All.TrueForAll(e => e.enemyName == spiderPrefab.splitInto.enemyName));
    }

    [UnityTest]
    public IEnumerator Stage10_Golem_EnragesAndSummons_AndShowsBossBar()
    {
        yield return LoadScene("Stage10");
        Enemy golemPrefab = null;
        foreach (Wave w in GameManager.Instance.stage.waves)
            foreach (SpawnGroup g in w.groups)
                if (g.enemyPrefab.isBoss) golemPrefab = g.enemyPrefab;
        Assert.IsNotNull(golemPrefab);
        Assert.Greater(golemPrefab.enrageAtHp, 0f);
        Assert.IsNotNull(golemPrefab.summonPrefab);

        Enemy golem = Object.Instantiate(golemPrefab);
        golem.summonEvery = 0.3f;   // Init 전에 바꿔야 첫 소환 시간에도 적용된다
        golem.Init(WaveSpawner.Instance.path);
        yield return null;
        yield return null;
        Assert.IsNotNull(GameObject.Find("BossBar"), "보스 체력바가 보여야 해요");

        golem.armor = 0f;
        golem.TakeDamage(golem.maxHp * 0.6f);
        Assert.IsTrue(golem.IsEnraged);

        yield return new WaitForSeconds(0.5f);
        Assert.IsTrue(Enemy.All.Exists(e => e.enemyName == golemPrefab.summonPrefab.enemyName), "졸개가 나와야 해요");
    }
}
