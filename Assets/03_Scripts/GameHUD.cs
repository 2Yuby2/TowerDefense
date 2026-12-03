using UnityEngine;

// 화면 위/아래 바, 유닛 뽑기 창, 승리/패배 창을 그리는 임시 UI.
// (OnGUI는 빠르게 틀을 잡기 위한 방식이고, 나중에 예쁜 UI로 바꾸면 된다)
public class GameHUD : MonoBehaviour
{
    const float TopHeight = 50f;
    const float BottomHeight = 70f;
    const float DrawWindowWidth = 480f;
    const float DrawWindowHeight = 330f;

    static string message = "";
    static float messageUntil;

    public static bool DrawWindowOpen { get; set; }

    // 화면 가운데 위쪽에 잠깐 글자를 띄운다 (예: "골드가 부족해요")
    public static void ShowMessage(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + 2f;
    }

    static Rect DrawWindowRect =>
        new Rect(Screen.width / 2f - DrawWindowWidth / 2f, Screen.height / 2f - DrawWindowHeight / 2f,
                 DrawWindowWidth, DrawWindowHeight);

    // 마우스가 UI 위에 있는지 (UI를 누를 때 뒤의 맵이 같이 클릭되지 않게)
    public static bool IsOverHUD(Vector2 screenPos)
    {
        float yFromTop = Screen.height - screenPos.y;   // OnGUI는 위에서부터 좌표를 센다
        if (yFromTop < TopHeight || yFromTop > Screen.height - BottomHeight) return true;
        if (DrawWindowOpen && DrawWindowRect.Contains(new Vector2(screenPos.x, yFromTop))) return true;
        return false;
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        WaveSpawner spawner = WaveSpawner.Instance;
        UnitSummoner summoner = UnitSummoner.Instance;
        if (gm == null || spawner == null || summoner == null) return;

        GUI.skin.label.fontSize = 20;
        GUI.skin.button.fontSize = 18;
        GUI.skin.box.fontSize = 22;

        DrawTopBar(gm, spawner);
        DrawBottomBar(gm, summoner);
        if (DrawWindowOpen && !gm.IsOver) DrawSummonWindow(summoner);

        // ── 알림 메시지 ──
        if (Time.unscaledTime < messageUntil)
            GUI.Label(new Rect(Screen.width / 2f - 250, TopHeight + 10, 500, 30), message);

        // ── 승리 / 패배 창 ──
        if (gm.IsOver)
        {
            GUI.skin.box.fontSize = 28;
            string msg = gm.State == GameState.Win ? "승리!" : "패배...";
            Rect box = new Rect(Screen.width / 2f - 150, Screen.height / 2f - 90, 300, 180);
            GUI.Box(box, msg);
            if (GUI.Button(new Rect(box.x + 50, box.y + 110, 200, 45), "다시 하기"))
                gm.Restart();
        }
    }

    // 위쪽: 골드, 목숨, 웨이브, 카운트다운
    void DrawTopBar(GameManager gm, WaveSpawner spawner)
    {
        GUI.Box(new Rect(0, 0, Screen.width, TopHeight), "");
        GUI.Label(new Rect(15, 12, 900, 30),
            $"{gm.stage.stageName}    골드: {gm.Gold}    목숨: {gm.Lives}    웨이브: {spawner.CurrentWave} / {spawner.TotalWaves}");

        GUI.enabled = gm.State != GameState.Lose;
        if (GUI.Button(new Rect(Screen.width - 380, 8, 110, 34), gm.IsFast ? $"배속 x{gm.fastSpeed}" : "배속 x1"))
            gm.ToggleSpeed();
        GUI.enabled = true;

        Rect right = new Rect(Screen.width - 260, 8, 250, 34);
        if (spawner.IsCountingDown && !gm.IsOver)
        {
            int sec = Mathf.CeilToInt(spawner.Countdown);
            if (GUI.Button(right, $"바로 시작 ({sec}초 후 자동)"))
                spawner.StartNextWave();
        }
        else if (spawner.IsWaveRunning)
        {
            GUI.Label(new Rect(right.x + 20, 12, 240, 30), "웨이브 진행 중...");
        }
    }

    // 아래쪽: 뽑기 창 열기 버튼, 선택한 유닛 정보, 판매 버튼
    void DrawBottomBar(GameManager gm, UnitSummoner summoner)
    {
        float bottomY = Screen.height - BottomHeight;
        GUI.Box(new Rect(0, bottomY, Screen.width, BottomHeight), "");

        GUI.enabled = !gm.IsOver;
        if (GUI.Button(new Rect(10, bottomY + 10, 200, 50), DrawWindowOpen ? "뽑기 창 닫기" : "유닛 뽑기"))
            DrawWindowOpen = !DrawWindowOpen;
        GUI.enabled = true;

        UnitDatabase db = summoner.database;
        string info = "유닛 클릭: 선택 → 같은 유닛 클릭: 합성 / 빈 칸 클릭: 옮기기";
        BuildSpot sel = summoner.SelectedSpot;
        if (sel != null && sel.CurrentTower != null)
        {
            Tower t = sel.CurrentTower;
            info = $"선택: [{db.grades[t.Grade].gradeName}] {t.towerName}   공격력 {t.damage}  공속 {t.fireRate}/초  사거리 {t.range}";

            GUI.enabled = !gm.IsOver;
            if (GUI.Button(new Rect(Screen.width - 210, bottomY + 10, 200, 50), $"판매 (+{summoner.SellPriceOf(t)}G)"))
                summoner.SellSelected();
            GUI.enabled = true;
        }
        GUI.Label(new Rect(225, bottomY + 20, 900, 30), info);
    }

    // 가운데 팝업: 등급별 확률, 나오는 유닛, 방금 뽑은 결과, 뽑기 버튼
    void DrawSummonWindow(UnitSummoner summoner)
    {
        UnitDatabase db = summoner.database;
        Rect win = DrawWindowRect;
        GUI.Box(win, "유닛 뽑기");

        if (GUI.Button(new Rect(win.xMax - 40, win.y + 5, 32, 28), "X"))
            DrawWindowOpen = false;

        float y = win.y + 45;
        for (int i = 0; i < db.GradeCount; i++)
        {
            UnitGrade g = db.grades[i];
            string units = "";
            foreach (Tower u in g.units)
                units += (units == "" ? "" : ", ") + u.towerName;

            Color old = GUI.contentColor;
            GUI.contentColor = g.color;
            GUI.Label(new Rect(win.x + 20, y, 120, 30), $"{g.gradeName} {db.ChancePercent(i):0.#}%");
            GUI.contentColor = old;
            GUI.Label(new Rect(win.x + 140, y, win.width - 160, 30), units);
            y += 32;
        }

        y += 12;
        string result = "아직 뽑은 유닛이 없어요";
        if (summoner.LastDrawn != null)
            result = $"방금 뽑은 유닛: [{db.grades[summoner.LastDrawnGrade].gradeName}] {summoner.LastDrawn.towerName}";
        GUI.Label(new Rect(win.x + 20, y, win.width - 40, 30), result);

        if (GUI.Button(new Rect(win.x + win.width / 2f - 110, win.yMax - 70, 220, 50), $"뽑기 ({summoner.CurrentDrawCost}G)"))
            summoner.Draw();
    }
}
