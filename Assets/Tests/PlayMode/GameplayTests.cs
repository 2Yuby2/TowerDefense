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
            Assert.GreaterOrEqual(s.RoadDistance, grid.roadBlockDistance, s.name + " 칸이 길 위에 있어요");
    }

    [UnityTest]
    public IEnumerator Draw_PlacesUnitNextToRoad()
    {
        for (int i = 0; i < 4; i++) summoner.Draw();
        yield return null;

        foreach (var s in Occupied())
            Assert.LessOrEqual(s.RoadDistance, summoner.nearRoadDistance);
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
    public IEnumerator Move_SelectedUnit_ToEmptySpot()
    {
        BuildSpot from = FirstEmpty();
        PlaceUnit(from, 0);
        Tower unit = from.CurrentTower;
        yield return null;

        summoner.ClickSpot(from);
        Assert.AreEqual(from, summoner.SelectedSpot);

        BuildSpot to = FirstEmpty();
        summoner.ClickSpot(to);
        yield return null;

        Assert.IsTrue(from.IsEmpty);
        Assert.AreEqual(unit, to.CurrentTower);
        Assert.AreEqual(to.transform.position, unit.transform.position);
        Assert.AreEqual(to, summoner.SelectedSpot);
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
    public IEnumerator Merge_TwoSameUnits_BecomesNextGrade()
    {
        BuildSpot a = FirstEmpty();
        PlaceUnit(a, 0, 0);
        BuildSpot b = FirstEmpty();
        PlaceUnit(b, 0, 0);
        yield return null;

        summoner.ClickSpot(a);
        summoner.ClickSpot(b);
        yield return null;

        Assert.IsTrue(a.IsEmpty);
        Assert.IsFalse(b.IsEmpty);
        Assert.AreEqual(1, b.CurrentTower.Grade);
        Assert.AreEqual(1, Occupied().Count);
    }

    [UnityTest]
    public IEnumerator Merge_DifferentUnits_JustChangesSelection()
    {
        BuildSpot a = FirstEmpty();
        PlaceUnit(a, 0, 0);
        BuildSpot b = FirstEmpty();
        PlaceUnit(b, 0, 1);
        yield return null;

        summoner.ClickSpot(a);
        summoner.ClickSpot(b);
        yield return null;

        Assert.AreEqual(2, Occupied().Count);
        Assert.AreEqual(b, summoner.SelectedSpot);
    }

    [UnityTest]
    public IEnumerator Merge_MaxGrade_IsNotAllowed()
    {
        int top = summoner.database.GradeCount - 1;
        BuildSpot a = FirstEmpty();
        PlaceUnit(a, top);
        BuildSpot b = FirstEmpty();
        PlaceUnit(b, top);
        yield return null;

        summoner.ClickSpot(a);
        summoner.ClickSpot(b);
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
}
