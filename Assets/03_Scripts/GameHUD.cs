using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static UIKit;

// 게임 화면 UI: 위쪽 바(골드/목숨/웨이브/소리/배속/나가기), 아래쪽 바(뽑기/강화/선택한 유닛/판매),
// 뽑기 창, 강화 창, 알림 메시지, 레전드 이상 등장 연출, 승리/패배 창, 떠오르는 데미지 숫자.
// 씬에 따로 UI를 만들 필요 없이 이 컴포넌트가 실행될 때 코드로 전부 만든다.
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }

    // 뽑기 창과 강화 창은 하나만 열린다
    static bool drawOpen, upgradeOpen;
    public static bool DrawWindowOpen
    {
        get => drawOpen;
        set { drawOpen = value; if (value) upgradeOpen = false; }
    }
    public static bool UpgradeWindowOpen
    {
        get => upgradeOpen;
        set { upgradeOpen = value; if (value) drawOpen = false; }
    }

    // ── 크기 (기준 해상도 1920x1080) ──
    const float TopHeight = 64f;
    const float BottomHeight = 100f;

    static string pendingMessage;   // Instance가 생기기 전에 온 메시지

    RectTransform root, floatLayer;
    RectTransform topBar, bottomBar, summonWindow, upgradeWindow, gameOverPanel;

    Text statusText, waveButtonText, speedButtonText;
    Button waveButton, speedButton;
    SettingsWindow settings;
    Text drawToggleText, upgradeToggleText, infoText, sellButtonText, resultText, drawButtonText;
    Button drawToggleButton, upgradeToggleButton, sellButton, drawButton;
    Text messageText;
    float messageUntil;

    // 보스 체력바 (보스가 있을 때만 위쪽에 보임)
    RectTransform bossBar, bossFill;
    Text bossText;
    int cachedTotalStages = -1;
    Text gameOverTitle, gameOverSub;

    // 강화 창의 등급별 한 줄
    class UpgradeRow { public Text level; public Button button; public Text buttonText; }
    readonly List<UpgradeRow> upgradeRows = new List<UpgradeRow>();

    // 레전드 이상 등장 연출
    const float JackpotTime = 2.4f;
    Image flash;
    RectTransform jackpotRoot;
    CanvasGroup jackpotGroup;
    Text jackpotTitle, jackpotSub;
    Image jackpotLineTop, jackpotLineBottom;
    Color jackpotColor;
    float jackpotStart = -100f;

    // 떠오르는 글자
    class FloatItem { public Text text; public Vector3 world; public float age; }
    const float FloatLife = 0.8f;
    const int FloatMax = 80;
    readonly List<FloatItem> floats = new List<FloatItem>();
    readonly Stack<Text> floatPool = new Stack<Text>();

    Camera cam;

    // ── 공개 함수 ──

    // 화면 위쪽에 잠깐 글자를 띄운다 (예: "골드가 부족해요")
    public static void ShowMessage(string text)
    {
        if (Instance == null) { pendingMessage = text; return; }
        Instance.messageText.text = text;
        Instance.messageUntil = Time.unscaledTime + 2f;
    }

    // 레전드/신화가 나왔을 때 화면 가운데 큰 글자와 번쩍임
    public static void ShowJackpot(string gradeName, string unitName, Color color)
    {
        ShowBanner($"★ {Loc.T(gradeName)} ★", Loc.F("{0} 등장!", Loc.T(unitName)), color);
    }

    // 화면 가운데를 가로지르는 큰 글자 띠 (레전드 등장, 스테이지 클리어)
    public static void ShowBanner(string title, string sub, Color color)
    {
        if (Instance == null) return;
        GameHUD h = Instance;
        h.jackpotColor = color;
        h.jackpotStart = Time.unscaledTime;
        h.jackpotTitle.text = title;
        h.jackpotSub.text = sub;
        h.jackpotLineTop.color = color;
        h.jackpotLineBottom.color = color;
        h.jackpotRoot.gameObject.SetActive(true);
        h.flash.gameObject.SetActive(true);
        h.UpdateJackpot();
    }

    public static bool JackpotShowing => Instance != null && Instance.jackpotRoot.gameObject.activeSelf;

    // 마우스가 UI 위에 있는지 (UI를 누를 때 뒤의 맵이 같이 클릭되지 않게)
    public static bool IsOverHUD(Vector2 screenPos)
    {
        if (Instance == null) return false;
        return Instance.Contains(Instance.topBar, screenPos)
            || Instance.Contains(Instance.bottomBar, screenPos)
            || Instance.Contains(Instance.summonWindow, screenPos)
            || Instance.Contains(Instance.upgradeWindow, screenPos)
            || Instance.Contains(Instance.settings.Root, screenPos)
            || Instance.Contains(Instance.gameOverPanel, screenPos);
    }

    bool Contains(RectTransform rt, Vector2 screenPos)
    {
        return rt != null && rt.gameObject.activeInHierarchy
            && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);
    }

    public void ShowFloatText(Vector3 worldPos, string text, Color color, int fontSize)
    {
        Text t;
        if (floats.Count >= FloatMax)
        {
            // 너무 많으면 가장 오래된 것을 재사용
            t = floats[0].text;
            floats.RemoveAt(0);
        }
        else
        {
            t = floatPool.Count > 0 ? floatPool.Pop() : MakeFloatText();
        }
        t.gameObject.SetActive(true);
        t.text = text;
        t.color = color;
        t.fontSize = fontSize;
        floats.Add(new FloatItem
        {
            text = t,
            world = worldPos + new Vector3(Random.Range(-0.15f, 0.15f), 0.2f, 0f),
            age = 0f,
        });
        PlaceFloat(floats[floats.Count - 1]);
    }

    // ── 만들기 ──

    void Awake()
    {
        Instance = this;
        drawOpen = upgradeOpen = false;
        cam = Camera.main;
        BuildUI();
        EnsureEventSystem();

        if (pendingMessage != null) { ShowMessage(pendingMessage); pendingMessage = null; }
    }

    void Start()
    {
        BuildSummonRows();
        BuildUpgradeRows();
        SoundManager.StartMusic();
        Loc.Changed += RefreshSummonRows;
    }

    void OnDestroy()
    {
        Loc.Changed -= RefreshSummonRows;
        if (Instance == this) Instance = null;
    }

    public SettingsWindow Settings => settings;

    void BuildUI()
    {
        root = NewCanvas("HUD Canvas", transform, 10);

        // 데미지 숫자는 다른 UI 뒤에
        floatLayer = NewRect("Floats", root);
        Stretch(floatLayer);

        BuildTopBar();
        BuildBottomBar();

        messageText = NewText("Message", root, "", 30, TextAnchor.MiddleCenter);
        Place(messageText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -TopHeight - 40), new Vector2(1000, 50));
        messageText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

        BuildBossBar();
        BuildSummonWindow();
        BuildUpgradeWindow();
        BuildJackpot();
        BuildGameOverPanel();
        settings = new SettingsWindow(root);   // 맨 위에 보이게 마지막에 만든다
    }

    void BuildTopBar()
    {
        topBar = NewPanel("TopBar", root, PanelColor);
        topBar.anchorMin = new Vector2(0, 1);
        topBar.anchorMax = new Vector2(1, 1);
        topBar.pivot = new Vector2(0.5f, 1);
        topBar.sizeDelta = new Vector2(0, TopHeight);
        topBar.anchoredPosition = Vector2.zero;

        statusText = NewText("Status", topBar, "", 28, TextAnchor.MiddleLeft);
        statusText.supportRichText = true;
        var st = statusText.rectTransform;
        st.anchorMin = new Vector2(0, 0); st.anchorMax = new Vector2(1, 1);
        st.offsetMin = new Vector2(24, 0); st.offsetMax = new Vector2(-780, 0);

        // 오른쪽부터 차례로: 나가기, 웨이브 버튼, 배속, 설정
        float x = -16f;
        var (exit, _) = NewButton("ExitButton", topBar, "나가기", DarkBtn, () => GameManager.Instance.GoToTitle(), 22);
        PlaceRight(exit, ref x, 110);
        (waveButton, waveButtonText) = NewButton("WaveButton", topBar, "", OrangeBtn, () => WaveSpawner.Instance.StartNextWave(), 24);
        PlaceRight(waveButton, ref x, 330);
        (speedButton, speedButtonText) = NewButton("SpeedButton", topBar, "", GrayBtn, () => GameManager.Instance.ToggleSpeed(), 24);
        PlaceRight(speedButton, ref x, 140);
        var (settingsButton, _) = NewButton("SettingsButton", topBar, "설정", GrayBtn, () => settings.Toggle(), 22);
        PlaceRight(settingsButton, ref x, 120);
    }

    void BuildBossBar()
    {
        bossBar = NewPanel("BossBar", root, new Color(0f, 0f, 0f, 0.75f));
        Place(bossBar, new Vector2(0.5f, 1f), new Vector2(0, -TopHeight - 34), new Vector2(760, 40));
        bossBar.gameObject.AddComponent<Outline>().effectColor = new Color(1f, 0.35f, 0.3f, 0.9f);

        bossFill = NewPanel("Fill", bossBar, new Color(0.85f, 0.15f, 0.15f));
        bossFill.anchorMin = Vector2.zero;
        bossFill.anchorMax = Vector2.one;
        bossFill.pivot = new Vector2(0f, 0.5f);
        bossFill.offsetMin = new Vector2(3, 3);
        bossFill.offsetMax = new Vector2(-3, -3);

        bossText = NewText("Name", bossBar, "", 24, TextAnchor.MiddleCenter);
        Stretch(bossText.rectTransform);
        bossText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
        foreach (var img in bossBar.GetComponentsInChildren<Image>()) img.raycastTarget = false;
        bossBar.gameObject.SetActive(false);
    }

    // 가장 큰 보스의 체력을 보여준다
    void UpdateBossBar()
    {
        Enemy boss = null;
        foreach (Enemy e in Enemy.All)
            if (e.isBoss && (boss == null || e.maxHp > boss.maxHp)) boss = e;

        bool show = boss != null;
        bossBar.gameObject.SetActive(show);
        messageText.rectTransform.anchoredPosition = new Vector2(0, show ? -TopHeight - 95 : -TopHeight - 40);
        if (!show) return;

        float ratio = Mathf.Clamp01(boss.Hp / boss.maxHp);
        bossFill.anchorMax = new Vector2(ratio, 1f);
        bossFill.GetComponent<Image>().color = boss.IsEnraged ? new Color(1f, 0.45f, 0.1f) : new Color(0.85f, 0.15f, 0.15f);
        SetText(bossText, $"{Loc.T(boss.enemyName)}   {Mathf.CeilToInt(Mathf.Max(0f, boss.Hp))} / {Mathf.CeilToInt(boss.maxHp)}");
    }

    // 위쪽 바 맨 앞: "스테이지 3/10 · 갈림길" (무한 모드는 이름만)
    string StageLabel(GameManager gm)
    {
        int n = gm.StageNumber;
        string name = Loc.T(gm.stage.stageName);
        if (n <= 0) return name;
        if (cachedTotalStages < 0) cachedTotalStages = GameManager.TotalStages;
        string label = Loc.F("스테이지 {0}/{1}", n, cachedTotalStages) + " · " + name;
        return gm.stage.isBossStage ? $"<color=#FF6B5B>{label}</color>" : label;
    }

    void PlaceRight(Button b, ref float x, float width)
    {
        var rt = (RectTransform)b.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1, 0.5f);
        rt.pivot = new Vector2(1, 0.5f);
        rt.sizeDelta = new Vector2(width, TopHeight - 16);
        rt.anchoredPosition = new Vector2(x, 0);
        x -= width + 10f;
    }

    void BuildBottomBar()
    {
        bottomBar = NewPanel("BottomBar", root, PanelColor);
        bottomBar.anchorMin = new Vector2(0, 0);
        bottomBar.anchorMax = new Vector2(1, 0);
        bottomBar.pivot = new Vector2(0.5f, 0);
        bottomBar.sizeDelta = new Vector2(0, BottomHeight);
        bottomBar.anchoredPosition = Vector2.zero;

        (drawToggleButton, drawToggleText) = NewButton("DrawToggle", bottomBar, "유닛 뽑기", BlueBtn,
            () => { DrawWindowOpen = !DrawWindowOpen; SoundManager.Play(Sfx.Click); }, 30);
        PlaceLeft((RectTransform)drawToggleButton.transform, 16, 280);

        (upgradeToggleButton, upgradeToggleText) = NewButton("UpgradeToggle", bottomBar, "등급 강화", PurpleBtn,
            () => { UpgradeWindowOpen = !UpgradeWindowOpen; SoundManager.Play(Sfx.Click); }, 28);
        PlaceLeft((RectTransform)upgradeToggleButton.transform, 16 + 280 + 12, 210);

        (sellButton, sellButtonText) = NewButton("Sell", bottomBar, "판매", RedBtn, () => UnitSummoner.Instance.SellSelected(), 28);
        var sb = (RectTransform)sellButton.transform;
        sb.anchorMin = sb.anchorMax = new Vector2(1, 0.5f);
        sb.pivot = new Vector2(1, 0.5f);
        sb.sizeDelta = new Vector2(260, BottomHeight - 24);
        sb.anchoredPosition = new Vector2(-16, 0);

        infoText = NewText("Info", bottomBar, "", 26, TextAnchor.MiddleLeft);
        infoText.supportRichText = true;
        var it = infoText.rectTransform;
        it.anchorMin = new Vector2(0, 0); it.anchorMax = new Vector2(1, 1);
        it.offsetMin = new Vector2(16 + 280 + 12 + 210 + 30, 0); it.offsetMax = new Vector2(-300, 0);
    }

    void PlaceLeft(RectTransform rt, float x, float width)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 0.5f);
        rt.pivot = new Vector2(0, 0.5f);
        rt.sizeDelta = new Vector2(width, BottomHeight - 24);
        rt.anchoredPosition = new Vector2(x, 0);
    }

    RectTransform summonRows;
    readonly List<(Text name, Text units)> summonRowTexts = new List<(Text, Text)>();

    void BuildSummonWindow()
    {
        summonWindow = NewPanel("SummonWindow", root, WindowColor);
        Place(summonWindow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 520));
        summonWindow.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.15f);

        var title = NewText("Title", summonWindow, "유닛 뽑기", 36, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(600, 50));

        var (close, _) = NewButton("Close", summonWindow, "X", GrayBtn, () => DrawWindowOpen = false, 26);
        Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-34, -34), new Vector2(48, 48));

        summonRows = NewRect("Rows", summonWindow);
        summonRows.anchorMin = new Vector2(0, 1); summonRows.anchorMax = new Vector2(1, 1);
        summonRows.pivot = new Vector2(0.5f, 1);
        summonRows.sizeDelta = new Vector2(-60, 260);
        summonRows.anchoredPosition = new Vector2(0, -80);

        resultText = NewText("Result", summonWindow, "", 26, TextAnchor.MiddleCenter);
        resultText.supportRichText = true;
        Place(resultText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 140), new Vector2(700, 40));

        (drawButton, drawButtonText) = NewButton("Draw", summonWindow, "", BlueBtn, () => UnitSummoner.Instance.Draw(), 32);
        Place((RectTransform)drawButton.transform, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(320, 76));
    }

    // 등급별 확률과 나오는 유닛 (데이터는 게임 중에 안 바뀌니 한 번만 만든다)
    void BuildSummonRows()
    {
        UnitDatabase db = UnitSummoner.Instance != null ? UnitSummoner.Instance.database : null;
        if (db == null) return;
        float y = 0f;
        for (int i = 0; i < db.GradeCount; i++)
        {
            UnitGrade g = db.grades[i];
            var name = NewText("Grade" + i, summonRows, "", 28, TextAnchor.MiddleLeft);
            name.supportRichText = true;
            name.color = g.color;
            var nr = name.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0, 1); nr.pivot = new Vector2(0, 1);
            nr.sizeDelta = new Vector2(240, 40); nr.anchoredPosition = new Vector2(0, y);

            var list = NewText("Units" + i, summonRows, "", 24, TextAnchor.MiddleLeft);
            var lr = list.rectTransform;
            lr.anchorMin = new Vector2(0, 1); lr.anchorMax = new Vector2(1, 1); lr.pivot = new Vector2(0, 1);
            lr.offsetMin = new Vector2(250, y - 40); lr.offsetMax = new Vector2(0, y);
            summonRowTexts.Add((name, list));
            y -= 48f;
        }
        RefreshSummonRows();
    }

    // 등급 이름/확률/유닛 이름 (언어가 바뀌면 다시 쓴다)
    void RefreshSummonRows()
    {
        UnitDatabase db = UnitSummoner.Instance != null ? UnitSummoner.Instance.database : null;
        if (db == null) return;
        for (int i = 0; i < summonRowTexts.Count; i++)
        {
            UnitGrade g = db.grades[i];
            string chance = db.CanDraw(i) ? $"{db.ChancePercent(i):0.#}%" : Loc.T("합성 전용");
            summonRowTexts[i].name.text = $"{Loc.T(g.gradeName)}  <size=22>{chance}</size>";
            var units = new List<string>();
            foreach (Tower u in g.units) units.Add(Loc.T(u.towerName));
            summonRowTexts[i].units.text = string.Join(",  ", units);
        }
    }

    RectTransform upgradeRowsRoot;

    void BuildUpgradeWindow()
    {
        upgradeWindow = NewPanel("UpgradeWindow", root, WindowColor);
        Place(upgradeWindow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 560));
        upgradeWindow.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.15f);

        var title = NewText("Title", upgradeWindow, "등급 강화", 36, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(600, 50));
        var sub = NewText("Sub", upgradeWindow, "강화하면 그 등급 유닛 전체의 공격력이 올라가요", 22, TextAnchor.MiddleCenter);
        sub.color = new Color(0.75f, 0.75f, 0.8f);
        Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -78), new Vector2(700, 30));

        var (close, _) = NewButton("Close", upgradeWindow, "X", GrayBtn, () => UpgradeWindowOpen = false, 26);
        Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-34, -34), new Vector2(48, 48));

        upgradeRowsRoot = NewRect("Rows", upgradeWindow);
        upgradeRowsRoot.anchorMin = new Vector2(0, 1); upgradeRowsRoot.anchorMax = new Vector2(1, 1);
        upgradeRowsRoot.pivot = new Vector2(0.5f, 1);
        upgradeRowsRoot.sizeDelta = new Vector2(-80, 400);
        upgradeRowsRoot.anchoredPosition = new Vector2(0, -120);
    }

    void BuildUpgradeRows()
    {
        UnitDatabase db = UnitSummoner.Instance != null ? UnitSummoner.Instance.database : null;
        if (db == null) return;
        const float rowHeight = 80f;
        for (int i = 0; i < db.GradeCount; i++)
        {
            int grade = i;   // 버튼 클릭 때 쓸 값 (반복 변수를 그대로 쓰면 마지막 값만 남는다)
            float y = -i * rowHeight;
            UnitGrade g = db.grades[i];

            var name = NewText("Grade" + i, upgradeRowsRoot, g.gradeName, 30, TextAnchor.MiddleLeft);
            name.color = g.color;
            name.fontStyle = FontStyle.Bold;
            var nr = name.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0, 1); nr.pivot = new Vector2(0, 1);
            nr.sizeDelta = new Vector2(160, rowHeight - 12); nr.anchoredPosition = new Vector2(0, y);

            var level = NewText("Level" + i, upgradeRowsRoot, "", 26, TextAnchor.MiddleLeft);
            level.supportRichText = true;
            var lr = level.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0, 1); lr.pivot = new Vector2(0, 1);
            lr.sizeDelta = new Vector2(320, rowHeight - 12); lr.anchoredPosition = new Vector2(170, y);

            var (btn, label) = NewButton("Upgrade" + i, upgradeRowsRoot, "", PurpleBtn, () => UnitSummoner.Instance.Upgrade(grade), 26);
            var br = (RectTransform)btn.transform;
            br.anchorMin = br.anchorMax = new Vector2(1, 1); br.pivot = new Vector2(1, 1);
            br.sizeDelta = new Vector2(230, rowHeight - 16); br.anchoredPosition = new Vector2(0, y - 2);

            upgradeRows.Add(new UpgradeRow { level = level, button = btn, buttonText = label });
        }
    }

    void BuildJackpot()
    {
        // 화면 전체가 등급 색으로 번쩍
        flash = NewPanel("JackpotFlash", root, Color.clear).GetComponent<Image>();
        flash.raycastTarget = false;
        Stretch(flash.rectTransform);
        flash.gameObject.SetActive(false);

        // 가운데를 가로지르는 띠 + 큰 글자
        jackpotRoot = NewRect("Jackpot", root);
        jackpotRoot.anchorMin = new Vector2(0, 0.5f); jackpotRoot.anchorMax = new Vector2(1, 0.5f);
        jackpotRoot.pivot = new Vector2(0.5f, 0.5f);
        jackpotRoot.sizeDelta = new Vector2(0, 240);
        jackpotRoot.anchoredPosition = new Vector2(0, 60);
        jackpotGroup = jackpotRoot.gameObject.AddComponent<CanvasGroup>();
        jackpotGroup.blocksRaycasts = false;
        jackpotGroup.interactable = false;

        var band = NewPanel("Band", jackpotRoot, new Color(0, 0, 0, 0.7f)).GetComponent<Image>();
        band.raycastTarget = false;
        Stretch(band.rectTransform);
        jackpotLineTop = MakeLine("LineTop", 1f);
        jackpotLineBottom = MakeLine("LineBottom", 0f);

        jackpotTitle = NewText("Title", jackpotRoot, "", 100, TextAnchor.MiddleCenter);
        jackpotTitle.fontStyle = FontStyle.Bold;
        Place(jackpotTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 28), new Vector2(1200, 130));
        var o = jackpotTitle.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0, 0, 0, 0.9f);
        o.effectDistance = new Vector2(3, -3);

        jackpotSub = NewText("Sub", jackpotRoot, "", 40, TextAnchor.MiddleCenter);
        Place(jackpotSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(1200, 60));
        jackpotSub.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);

        jackpotRoot.gameObject.SetActive(false);
    }

    Image MakeLine(string name, float anchorY)
    {
        RectTransform rt = NewPanel(name, jackpotRoot, Color.white);
        rt.anchorMin = new Vector2(0, anchorY); rt.anchorMax = new Vector2(1, anchorY);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(0, 6);
        rt.anchoredPosition = Vector2.zero;
        var img = rt.GetComponent<Image>();
        img.raycastTarget = false;
        return img;
    }

    void BuildGameOverPanel()
    {
        gameOverPanel = NewPanel("GameOver", root, new Color(0, 0, 0, 0.6f));
        Stretch(gameOverPanel);

        var box = NewPanel("Box", gameOverPanel, WindowColor);
        Place(box, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 320));

        gameOverTitle = NewText("Title", box, "", 60, TextAnchor.MiddleCenter);
        Place(gameOverTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(580, 80));
        gameOverSub = NewText("Sub", box, "", 26, TextAnchor.MiddleCenter);
        Place(gameOverSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(580, 40));

        var (toTitle, _) = NewButton("ToTitle", box, "타이틀로", GrayBtn, () => GameManager.Instance.GoToTitle(), 30);
        Place((RectTransform)toTitle.transform, new Vector2(0.5f, 0f), new Vector2(-145, 70), new Vector2(260, 76));
        var (retry, _) = NewButton("Retry", box, "다시 하기", GreenBtn, () => GameManager.Instance.Restart(), 30);
        Place((RectTransform)retry.transform, new Vector2(0.5f, 0f), new Vector2(145, 70), new Vector2(260, 76));
        gameOverPanel.gameObject.SetActive(false);
    }

    // ── 매 프레임 갱신 ──

    void Update()
    {
        GameManager gm = GameManager.Instance;
        WaveSpawner spawner = WaveSpawner.Instance;
        UnitSummoner summoner = UnitSummoner.Instance;
        if (gm == null || spawner == null || summoner == null) return;

        // 위쪽 바
        SetText(statusText,
            $"{StageLabel(gm)}     <color=#FFD54A>{Loc.T("골드")} {gm.Gold}</color>     <color=#FF7070>{(gm.UsesEnemyLimit ? $"{Loc.T("적")} {Enemy.All.Count} / {gm.MaxAliveEnemies}" : $"{Loc.T("목숨")} {gm.Lives}")}</color>     {Loc.T("웨이브")} {spawner.CurrentWave}" + (spawner.IsEndless ? "" : $" / {spawner.TotalWaves}"));

        bool counting = spawner.IsCountingDown && !gm.IsOver;
        waveButton.interactable = counting;
        if (counting) SetText(waveButtonText, Loc.F("바로 시작 ({0}초 후 자동)", Mathf.CeilToInt(spawner.Countdown)));
        else if (spawner.IsWaveRunning && !gm.IsOver) SetText(waveButtonText, Loc.T("웨이브 진행 중..."));
        else SetText(waveButtonText, "-");

        speedButton.interactable = gm.State != GameState.Lose;
        SetText(speedButtonText, Loc.F("배속 x{0}", gm.IsFast ? gm.fastSpeed : 1f));
        speedButton.image.color = gm.IsFast ? OrangeBtn : GrayBtn;

        settings.Refresh();

        // 아래쪽 바
        drawToggleButton.interactable = !gm.IsOver;
        SetText(drawToggleText, DrawWindowOpen ? Loc.T("뽑기 창 닫기") : Loc.F("유닛 뽑기 ({0}G)", summoner.CurrentDrawCost));
        upgradeToggleButton.interactable = !gm.IsOver;
        SetText(upgradeToggleText, Loc.T(UpgradeWindowOpen ? "강화 창 닫기" : "등급 강화"));

        UnitDatabase db = summoner.database;
        BuildSpot sel = summoner.SelectedSpot;
        if (sel != null && sel.CurrentTower != null)
        {
            Tower t = sel.CurrentTower;
            UnitGrade g = db.grades[t.Grade];
            int lv = summoner.UpgradeLevel(t.Grade);
            string bonus = lv > 0 ? $" <color=#C9A2FF>{Loc.F("(강화 +{0}%)", (summoner.upgradeDamagePerLevel * lv * 100f).ToString("0"))}</color>" : "";
            SetText(infoText,
                $"<color=#{Hex(g.color)}>[{Loc.T(g.gradeName)}]</color> <b>{Loc.T(t.towerName)}</b>  ·  {t.AttackDescription}\n" +
                $"<size=22>{Loc.F("공격력 {0}{1}   공속 {2}/초   사거리 {3}", t.Damage.ToString("0.#"), bonus, t.fireRate, t.range)}</size>");
            sellButton.gameObject.SetActive(true);
            sellButton.interactable = !gm.IsOver;
            SetText(sellButtonText, Loc.F("판매 (+{0}G)", summoner.SellPriceOf(t)));
        }
        else
        {
            SetText(infoText, "");
            sellButton.gameObject.SetActive(false);
        }

        // 뽑기 창
        summonWindow.gameObject.SetActive(DrawWindowOpen && !gm.IsOver);
        if (summonWindow.gameObject.activeSelf)
        {
            SetText(drawButtonText, Loc.F("뽑기 ({0}G)", summoner.CurrentDrawCost));
            drawButton.image.color = gm.Gold >= summoner.CurrentDrawCost ? BlueBtn : GrayBtn;
            if (summoner.LastDrawn != null)
            {
                UnitGrade g = db.grades[summoner.LastDrawnGrade];
                SetText(resultText, Loc.F("방금 뽑은 유닛: {0}", $"<color=#{Hex(g.color)}>[{Loc.T(g.gradeName)}] {Loc.T(summoner.LastDrawn.towerName)}</color>"));
            }
            else SetText(resultText, Loc.T("아직 뽑은 유닛이 없어요"));
        }

        // 강화 창
        upgradeWindow.gameObject.SetActive(UpgradeWindowOpen && !gm.IsOver);
        if (upgradeWindow.gameObject.activeSelf)
        {
            for (int i = 0; i < upgradeRows.Count; i++)
            {
                UpgradeRow row = upgradeRows[i];
                int lv = summoner.UpgradeLevel(i);
                SetText(row.level, $"Lv {lv} / {summoner.maxUpgradeLevel}    <color=#C9A2FF>{Loc.F("공격력 +{0}%", (summoner.upgradeDamagePerLevel * lv * 100f).ToString("0"))}</color>");
                if (summoner.IsMaxUpgrade(i))
                {
                    SetText(row.buttonText, Loc.T("최대"));
                    row.button.interactable = false;
                    row.button.image.color = GrayBtn;
                }
                else
                {
                    int cost = summoner.UpgradeCost(i);
                    SetText(row.buttonText, Loc.F("강화 ({0}G)", cost));
                    row.button.interactable = true;
                    row.button.image.color = gm.Gold >= cost ? PurpleBtn : GrayBtn;
                }
            }
        }

        UpdateBossBar();

        // 알림 메시지 (끝날 때 서서히 사라짐)
        float left = messageUntil - Time.unscaledTime;
        messageText.enabled = left > 0f;
        if (left > 0f) messageText.color = new Color(1, 1, 1, Mathf.Clamp01(left / 0.4f));

        // 승리 / 패배 (다음 스테이지가 있으면 창 없이 자동으로 넘어간다)
        bool showPanel = gm.IsOver && !gm.MovingToNextStage;
        gameOverPanel.gameObject.SetActive(showPanel);
        if (showPanel)
        {
            bool win = gm.State == GameState.Win;
            SetText(gameOverTitle, Loc.T(win ? "모든 스테이지 클리어!" : "패배..."));
            gameOverTitle.color = win ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.4f, 0.4f);
            if (win) SetText(gameOverSub, Loc.F("남은 목숨 {0}", gm.Lives));
            else if (spawner.IsEndless)
                SetText(gameOverSub, Loc.F("웨이브 {0}에서 무너졌어요 (최고 기록 {1})", spawner.CurrentWave,
                                           StageRecords.BestWave(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)));
            else SetText(gameOverSub, Loc.F("웨이브 {0}에서 무너졌어요", spawner.CurrentWave));
        }
    }

    void LateUpdate()
    {
        if (jackpotRoot.gameObject.activeSelf) UpdateJackpot();

        float dt = Time.unscaledDeltaTime;
        for (int i = floats.Count - 1; i >= 0; i--)
        {
            FloatItem f = floats[i];
            f.age += dt;
            if (f.age >= FloatLife)
            {
                f.text.gameObject.SetActive(false);
                floatPool.Push(f.text);
                floats.RemoveAt(i);
                continue;
            }
            PlaceFloat(f);
        }
    }

    // 번쩍 → 글자가 크게 튀어나왔다가 자리 잡음 → 반짝이다 → 서서히 사라짐 (실제 시간 기준)
    void UpdateJackpot()
    {
        float t = Time.unscaledTime - jackpotStart;
        if (t >= JackpotTime)
        {
            jackpotRoot.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);
            return;
        }

        Color fc = Color.Lerp(Color.white, jackpotColor, 0.5f);
        fc.a = 0.6f * Mathf.Clamp01(1f - t / 0.45f);
        flash.color = fc;

        float k = Mathf.Clamp01(t / 0.25f);
        float pop = Mathf.Lerp(1.8f, 1f, 1f - (1f - k) * (1f - k));
        jackpotTitle.rectTransform.localScale = Vector3.one * pop;
        float shine = (Mathf.Sin(t * 14f) + 1f) / 2f;
        jackpotTitle.color = Color.Lerp(jackpotColor, Color.white, shine * 0.5f);

        // 띠는 위아래로 열리듯 나타난다
        jackpotRoot.localScale = new Vector3(1f, Mathf.Clamp01(t / 0.15f), 1f);
        jackpotGroup.alpha = t > JackpotTime - 0.4f ? (JackpotTime - t) / 0.4f : 1f;
    }

    void PlaceFloat(FloatItem f)
    {
        if (cam == null) return;
        float t = f.age / FloatLife;
        // 위로 떠오르며, 처음엔 살짝 커졌다가, 끝에 투명해짐
        Vector3 world = f.world + Vector3.up * (0.6f * (1f - (1f - t) * (1f - t)));
        Vector2 screen = cam.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(floatLayer, screen, null, out Vector2 local);
        f.text.rectTransform.anchoredPosition = local;
        float pop = t < 0.15f ? 1f + (0.15f - t) * 3f : 1f;
        f.text.rectTransform.localScale = Vector3.one * pop;
        Color c = f.text.color;
        c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        f.text.color = c;
    }

    Text MakeFloatText()
    {
        var t = NewText("Float", floatLayer, "", 20, TextAnchor.MiddleCenter);
        t.fontStyle = FontStyle.Bold;
        t.rectTransform.sizeDelta = new Vector2(160, 40);
        t.raycastTarget = false;
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
        return t;
    }
}
