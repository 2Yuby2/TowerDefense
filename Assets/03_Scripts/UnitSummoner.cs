using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 유닛 뽑기와 합성을 담당한다.
// - 뽑기: 골드를 내고 빈 칸 중 하나에 랜덤 유닛을 놓는다
// - 합성: 유닛 하나를 클릭해 고르고, 같은 유닛을 클릭하면 둘이 합쳐져 다음 등급 랜덤 유닛이 된다
public class UnitSummoner : MonoBehaviour
{
    public static UnitSummoner Instance { get; private set; }

    public UnitDatabase database;
    public int drawCost = 30;          // 첫 뽑기 가격
    public int drawCostIncrease = 0;   // 뽑을 때마다 가격이 오르는 양 (0이면 항상 같은 가격)
    public float nearRoadDistance = 1.5f; // 뽑은 유닛은 길에서 이 거리 안의 빈 칸에 먼저 놓인다

    public int CurrentDrawCost { get; private set; }
    public Tower LastDrawn { get; private set; }     // 방금 뽑은 유닛 (뽑기 창에 표시)
    public int LastDrawnGrade { get; private set; }
    public BuildSpot SelectedSpot { get; private set; }

    Camera cam;

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
        CurrentDrawCost = drawCost;
    }

    public void Draw()
    {
        if (GameManager.Instance.IsOver) return;

        // 길 바로 옆의 빈 칸을 먼저 찾고, 없으면 아무 빈 칸
        List<BuildSpot> empty = new List<BuildSpot>();
        foreach (BuildSpot s in BuildSpot.All)
            if (s.IsEmpty && s.RoadDistance <= nearRoadDistance) empty.Add(s);
        if (empty.Count == 0)
            foreach (BuildSpot s in BuildSpot.All)
                if (s.IsEmpty) empty.Add(s);

        if (empty.Count == 0) { GameHUD.ShowMessage("빈 자리가 없어요"); return; }
        if (!GameManager.Instance.TrySpendGold(CurrentDrawCost)) { GameHUD.ShowMessage("골드가 부족해요"); return; }

        CurrentDrawCost += drawCostIncrease;

        int grade = database.RollGrade();
        Tower unit = database.RandomUnit(grade);
        BuildSpot spot = empty[Random.Range(0, empty.Count)];
        Place(spot, unit, grade);
        LastDrawn = unit;
        LastDrawnGrade = grade;
        GameHUD.ShowMessage($"[{database.grades[grade].gradeName}] {unit.towerName} 등장!");
    }

    void Update()
    {
        if (GameManager.Instance.IsOver) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        Vector2 screenPos = mouse.position.ReadValue();
        if (GameHUD.IsOverHUD(screenPos)) return;   // UI 버튼 누른 건 무시

        Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);
        Collider2D hit = Physics2D.OverlapPoint(worldPos);
        BuildSpot spot = hit != null ? hit.GetComponent<BuildSpot>() : null;
        ClickSpot(spot);
    }

    // 자리(칸)를 클릭했을 때 할 일: 선택 / 합성 / 옮기기 / 선택 취소
    public void ClickSpot(BuildSpot spot)
    {
        // 자리가 아닌 곳 클릭 → 선택 취소
        if (spot == null) { Deselect(); return; }

        // 빈 칸 클릭 → 고른 유닛이 있으면 그 자리로 옮기기
        if (spot.IsEmpty)
        {
            if (SelectedSpot != null)
            {
                BuildSpot from = SelectedSpot;
                from.MoveTowerTo(spot);
                SelectedSpot = spot;   // 옮긴 뒤에도 계속 선택된 상태
            }
            return;
        }

        // 아무것도 안 골랐거나, 고른 걸 다시 클릭
        if (SelectedSpot == null) { Select(spot); return; }
        if (SelectedSpot == spot) { Deselect(); return; }

        Tower a = SelectedSpot.CurrentTower;
        Tower b = spot.CurrentTower;

        if (a.SourcePrefab != b.SourcePrefab)
        {
            Select(spot);   // 다른 유닛이면 그걸 새로 선택
            return;
        }
        if (b.Grade + 1 >= database.GradeCount)
        {
            GameHUD.ShowMessage("최고 등급은 합성할 수 없어요");
            Select(spot);
            return;
        }
        Merge(SelectedSpot, spot);
    }

    void Merge(BuildSpot from, BuildSpot to)
    {
        int nextGrade = to.CurrentTower.Grade + 1;
        Tower unit = database.RandomUnit(nextGrade);
        if (unit == null)
        {
            GameHUD.ShowMessage($"{database.grades[nextGrade].gradeName} 등급에 유닛이 없어요");
            return;
        }

        Deselect();
        from.Clear();
        to.Clear();
        Place(to, unit, nextGrade);
        GameHUD.ShowMessage($"합성 성공! [{database.grades[nextGrade].gradeName}] {unit.towerName}");
    }

    public int SellPriceOf(Tower unit)
    {
        return database.grades[unit.Grade].sellPrice;
    }

    // 고른 유닛을 팔고 골드를 돌려받는다
    public void SellSelected()
    {
        if (SelectedSpot == null || SelectedSpot.IsEmpty || GameManager.Instance.IsOver) return;
        Tower unit = SelectedSpot.CurrentTower;
        int price = SellPriceOf(unit);
        string name = unit.towerName;

        BuildSpot spot = SelectedSpot;
        Deselect();
        spot.Clear();
        GameManager.Instance.AddGold(price);
        GameHUD.ShowMessage($"{name} 판매 (+{price}G)");
    }

    void Place(BuildSpot spot, Tower unit, int grade)
    {
        spot.Place(unit, grade, database.grades[grade].color);
    }

    void Select(BuildSpot spot)
    {
        Deselect();
        SelectedSpot = spot;
        spot.CurrentTower.SetSelected(true);
    }

    void Deselect()
    {
        if (SelectedSpot != null && SelectedSpot.CurrentTower != null)
            SelectedSpot.CurrentTower.SetSelected(false);
        SelectedSpot = null;
    }
}
