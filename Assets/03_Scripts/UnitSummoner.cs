using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// 유닛 뽑기와 합성을 담당한다.
// - 뽑기: 골드를 내고 빈 칸 중 하나에 랜덤 유닛을 놓는다
// - 드래그: 유닛을 끌어 빈 칸에 놓으면 옮기기, 같은 유닛 위에 놓으면 합성(다음 등급 랜덤 유닛), 다른 유닛 위면 자리 바꾸기
// - 클릭: 유닛을 고른다 (판매, 정보 보기)
public class UnitSummoner : MonoBehaviour
{
    public static UnitSummoner Instance { get; private set; }

    public UnitDatabase database;
    public int drawCost = 30;          // 첫 뽑기 가격
    public int drawCostIncrease = 0;   // 뽑을 때마다 가격이 오르는 양 (0이면 항상 같은 가격)

    [Header("등급 강화")]
    public int maxUpgradeLevel = 10;               // 최대 강화 단계
    public float upgradeDamagePerLevel = 0.1f;     // 강화 1단계마다 공격력 +10%

    [Header("뽑기 연출")]
    public int jackpotGrade = 3;   // 이 등급(0=일반 … 3=레전드) 이상이 나오면 화려한 연출

    public int CurrentDrawCost { get; private set; }
    public Tower LastDrawn { get; private set; }     // 방금 뽑은 유닛 (뽑기 창에 표시)
    public int LastDrawnGrade { get; private set; }
    public BuildSpot SelectedSpot { get; private set; }

    Camera cam;
    int[] upgradeLevels;   // 등급별 강화 단계

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
        CurrentDrawCost = drawCost;
        upgradeLevels = new int[database.GradeCount];
    }

    // ── 등급 강화: 같은 등급 유닛 전체의 공격력이 오른다 (나중에 뽑거나 합성한 유닛에도 적용) ──

    public int UpgradeLevel(int grade) => upgradeLevels[grade];
    public bool IsMaxUpgrade(int grade) => upgradeLevels[grade] >= maxUpgradeLevel;
    public float DamageMultiplier(int grade) => 1f + upgradeDamagePerLevel * upgradeLevels[grade];

    public int UpgradeCost(int grade)
    {
        UnitGrade g = database.grades[grade];
        return g.upgradeCost + g.upgradeCostIncrease * upgradeLevels[grade];
    }

    public bool Upgrade(int grade)
    {
        if (GameManager.Instance.IsOver) return false;
        UnitGrade g = database.grades[grade];
        if (IsMaxUpgrade(grade)) { GameHUD.ShowMessage(Loc.F("{0} 등급은 이미 최대 강화예요", Loc.T(g.gradeName))); return false; }
        if (!GameManager.Instance.TrySpendGold(UpgradeCost(grade))) { GameHUD.ShowMessage(Loc.T("골드가 부족해요")); return false; }

        upgradeLevels[grade]++;
        foreach (BuildSpot s in BuildSpot.All)
        {
            Tower t = s.CurrentTower;
            if (t == null || t.Grade != grade) continue;
            Effects.Ring(t.transform.position, 0.6f, g.color);
            Effects.FloatText(t.transform.position, "UP!", g.color, 22);
        }
        SoundManager.Play(Sfx.Upgrade);
        GameHUD.ShowMessage(Loc.F("{0} 등급 강화 Lv {1} (공격력 +{2}%)", Loc.T(g.gradeName), upgradeLevels[grade], (upgradeDamagePerLevel * upgradeLevels[grade] * 100f).ToString("0")));
        return true;
    }

    // 레전드 이상이 나오면 화면 전체 연출
    void Celebrate(BuildSpot spot, Tower unit, int grade)
    {
        UnitGrade g = database.grades[grade];
        Effects.Jackpot(spot.transform.position, g.color);
        SoundManager.Play(Sfx.Jackpot);
        GameHUD.ShowJackpot(g.gradeName, unit.towerName, g.color);
    }

    public void Draw()
    {
        if (GameManager.Instance.IsOver) return;

        // 길 바로 옆의 빈 칸을 먼저 찾고, 없으면 아무 빈 칸
        List<BuildSpot> empty = new List<BuildSpot>();
        foreach (BuildSpot s in BuildSpot.All)
            if (s.IsEmpty && s.NearRoad) empty.Add(s);
        if (empty.Count == 0)
            foreach (BuildSpot s in BuildSpot.All)
                if (s.IsEmpty) empty.Add(s);

        if (empty.Count == 0) { GameHUD.ShowMessage(Loc.T("빈 자리가 없어요")); return; }
        if (!GameManager.Instance.TrySpendGold(CurrentDrawCost)) { GameHUD.ShowMessage(Loc.T("골드가 부족해요")); return; }

        CurrentDrawCost += drawCostIncrease;

        int grade = database.RollGrade();
        Tower unit = database.RandomUnit(grade);
        BuildSpot spot = empty[Random.Range(0, empty.Count)];
        Place(spot, unit, grade);
        LastDrawn = unit;
        LastDrawnGrade = grade;
        if (grade >= jackpotGrade) { Celebrate(spot, unit, grade); return; }

        Color c = database.grades[grade].color;
        Effects.Ring(spot.transform.position, 0.8f, c);
        Effects.Burst(spot.transform.position, c, grade == 0 ? 6 : 14, 2.5f);
        SoundManager.Play(grade >= 2 ? Sfx.Merge : Sfx.Draw);
        GameHUD.ShowMessage(Loc.F("[{0}] {1} 등장!", Loc.T(database.grades[grade].gradeName), Loc.T(unit.towerName)));
    }

    // ── 드래그 상태 ──
    public float dragThreshold = 10f;   // 마우스를 이만큼(픽셀) 움직여야 드래그로 본다 (그보다 적으면 클릭)
    const float DragLift = -0.5f;       // 끌고 있는 유닛을 카메라 쪽으로 살짝 띄워 다른 유닛 위에 보이게

    BuildSpot pressedSpot;   // 마우스를 누른 자리
    BuildSpot hoverSpot;     // 드래그 중 마우스 아래 칸 (밝게 표시)
    Vector2 pressScreenPos;
    bool dragging;

    public bool IsDragging => dragging;

    void Update()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        // 게임이 끝나면 끌던 유닛은 제자리로
        if (GameManager.Instance.IsOver) { CancelPress(); return; }

        Vector2 screenPos = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame) OnPress(screenPos);
        else if (mouse.leftButton.isPressed) OnHold(screenPos);
        else if (mouse.leftButton.wasReleasedThisFrame) OnRelease(screenPos);
    }

    void OnPress(Vector2 screenPos)
    {
        if (GameHUD.IsOverHUD(screenPos)) return;   // UI 버튼 누른 건 무시

        BuildSpot spot = SpotAt(screenPos);
        if (spot == null || spot.IsEmpty) { Deselect(); return; }

        pressedSpot = spot;
        pressScreenPos = screenPos;
        dragging = false;
        BuildSpot.SetGridVisible(true);   // 유닛을 누르고 있는 동안만 칸이 보인다
        SetMergeHints(spot.CurrentTower, true);
    }

    // 누른 유닛과 합성할 수 있는 유닛(같은 종류, 같은 등급)을 반짝이게
    void SetMergeHints(Tower held, bool on)
    {
        bool canMerge = held != null && held.Grade + 1 < database.GradeCount;
        foreach (BuildSpot s in BuildSpot.All)
        {
            Tower t = s.CurrentTower;
            if (t == null || t == held) continue;
            t.SetMergeHint(on && canMerge && t.SourcePrefab == held.SourcePrefab && t.Grade == held.Grade);
        }
    }

    void OnHold(Vector2 screenPos)
    {
        if (pressedSpot == null || pressedSpot.IsEmpty) return;

        if (!dragging)
        {
            if (Vector2.Distance(screenPos, pressScreenPos) < dragThreshold) return;
            dragging = true;
            Select(pressedSpot);
        }

        Vector3 world = cam.ScreenToWorldPoint(screenPos);
        world.z = DragLift;
        pressedSpot.CurrentTower.transform.position = world;

        BuildSpot over = GameHUD.IsOverHUD(screenPos) ? null : SpotAt(screenPos);
        if (over != hoverSpot)
        {
            if (hoverSpot != null) hoverSpot.SetHighlighted(false);
            hoverSpot = over;
            if (hoverSpot != null) hoverSpot.SetHighlighted(true);
        }
    }

    void OnRelease(Vector2 screenPos)
    {
        if (pressedSpot == null) return;
        BuildSpot from = pressedSpot;
        bool wasDragging = dragging;
        EndPress();

        if (!wasDragging) { ClickSpot(from); return; }

        BuildSpot to = GameHUD.IsOverHUD(screenPos) ? null : SpotAt(screenPos);
        DropOn(from, to);
    }

    // 누르고 있던 걸 취소 (끌던 유닛은 원래 자리로)
    void CancelPress()
    {
        if (dragging && pressedSpot != null) pressedSpot.SnapTower();
        EndPress();
    }

    void EndPress()
    {
        if (pressedSpot != null) SetMergeHints(null, false);
        pressedSpot = null;
        hoverSpot = null;
        dragging = false;
        if (BuildSpot.GridVisible) BuildSpot.SetGridVisible(false);
    }

    // 화면 좌표 아래에 있는 자리
    BuildSpot SpotAt(Vector2 screenPos)
    {
        Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);
        foreach (Collider2D hit in Physics2D.OverlapPointAll(worldPos))
        {
            BuildSpot spot = hit.GetComponent<BuildSpot>();
            if (spot != null) return spot;
        }
        return null;
    }

    // 짧게 클릭했을 때: 유닛 선택 / 다시 누르면 선택 취소
    public void ClickSpot(BuildSpot spot)
    {
        if (spot == null || spot.IsEmpty || SelectedSpot == spot) { Deselect(); return; }
        Select(spot);
    }

    // 유닛을 끌어다 놓았을 때: 빈 칸 → 옮기기 / 같은 유닛 → 합성 / 다른 유닛 → 자리 바꾸기
    public void DropOn(BuildSpot from, BuildSpot to)
    {
        if (from == null || from.IsEmpty) return;

        // 자리가 아닌 곳이나 원래 자리에 놓음 → 제자리로
        if (to == null || to == from) { from.SnapTower(); return; }

        if (to.IsEmpty)
        {
            from.MoveTowerTo(to);
            Select(to);
            SoundManager.Play(Sfx.Drop);
            return;
        }

        Tower a = from.CurrentTower;
        Tower b = to.CurrentTower;

        if (a.SourcePrefab != b.SourcePrefab || a.Grade != b.Grade)
        {
            from.SwapTowerWith(to);
            Select(to);
            SoundManager.Play(Sfx.Drop);
            return;
        }
        if (b.Grade + 1 >= database.GradeCount)
        {
            GameHUD.ShowMessage(Loc.T("최고 등급은 합성할 수 없어요"));
            from.SnapTower();
            return;
        }
        Merge(from, to);
    }

    void Merge(BuildSpot from, BuildSpot to)
    {
        int nextGrade = to.CurrentTower.Grade + 1;
        Tower unit = database.RandomUnit(nextGrade);
        if (unit == null)
        {
            GameHUD.ShowMessage(Loc.F("{0} 등급에 유닛이 없어요", Loc.T(database.grades[nextGrade].gradeName)));
            from.SnapTower();
            return;
        }

        Deselect();
        from.Clear();
        to.Clear();
        Place(to, unit, nextGrade);
        if (nextGrade >= jackpotGrade) { Celebrate(to, unit, nextGrade); return; }

        Color c = database.grades[nextGrade].color;
        Effects.Ring(to.transform.position, 1.2f, c, 0.4f);
        Effects.Burst(to.transform.position, c, 18, 4f, 0.18f);
        SoundManager.Play(Sfx.Merge);
        GameHUD.ShowMessage(Loc.F("합성 성공! [{0}] {1}", Loc.T(database.grades[nextGrade].gradeName), Loc.T(unit.towerName)));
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
        Effects.FloatText(spot.transform.position, $"+{price}G", new Color(1f, 0.85f, 0.2f), 24);
        SoundManager.Play(Sfx.Sell);
        GameHUD.ShowMessage(Loc.F("{0} 판매 (+{1}G)", Loc.T(name), price));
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
