using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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

    // 전체 게임 테스트가 승리/패배하면 Stage1 기록이 저장되므로, 테스트 전 기록으로 되돌린다
    bool savedCleared;
    int savedBestWave;

    [OneTimeSetUp]
    public void BackupRecords()
    {
        savedCleared = StageRecords.IsCleared("Stage1");
        savedBestWave = StageRecords.BestWave("Stage1");
    }

    [OneTimeTearDown]
    public void RestoreRecords()
    {
        StageRecords.Clear("Stage1");
        StageRecords.Save("Stage1", savedBestWave, savedCleared);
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

    [UnityTest]
    public IEnumerator Stage_HasBossInLastWave()
    {
        yield return null;
        Wave last = gm.stage.waves[gm.stage.waves.Count - 1];
        Assert.IsTrue(last.groups.Exists(g => g.enemyPrefab != null && g.enemyPrefab.isBoss));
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
    public IEnumerator Title_ListsStages_AndLoadsStage2()
    {
        gm.GoToTitle();
        yield return null;
        yield return null;

        var menu = Object.FindAnyObjectByType<TitleMenu>();
        Assert.IsNotNull(menu);
        Assert.IsNull(GameManager.Instance);
        Assert.GreaterOrEqual(menu.stages.Count, 2);

        menu.ShowStageSelect(true);
        Assert.IsTrue(menu.StageSelectOpen);

        menu.LoadStage("Stage2");
        yield return null;
        yield return null;
        Assert.IsNotNull(GameManager.Instance);
        Assert.AreEqual("스테이지 2", GameManager.Instance.stage.stageName);
        Assert.Greater(BuildSpot.All.Count, 40);
        Assert.IsTrue(GameManager.Instance.stage.waves[GameManager.Instance.stage.waves.Count - 1]
            .groups.Exists(g => g.enemyPrefab != null && g.enemyPrefab.isBoss));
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
}
