using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 게임 화면 UI: 위쪽 바(골드/목숨/웨이브/소리/배속), 아래쪽 바(뽑기/선택한 유닛/판매),
// 뽑기 창, 알림 메시지, 승리/패배 창, 떠오르는 데미지 숫자.
// 씬에 따로 UI를 만들 필요 없이 이 컴포넌트가 실행될 때 코드로 전부 만든다.
public class GameHUD : MonoBehaviour
{
    public static GameHUD Instance { get; private set; }
    public static bool DrawWindowOpen { get; set; }

    // ── 크기와 색 (기준 해상도 1920x1080) ──
    const float TopHeight = 64f;
    const float BottomHeight = 100f;
    static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.12f, 0.92f);
    static readonly Color WindowColor = new Color(0.11f, 0.12f, 0.16f, 0.97f);
    static readonly Color BlueBtn = new Color(0.25f, 0.5f, 0.95f);
    static readonly Color GrayBtn = new Color(0.3f, 0.33f, 0.4f);
    static readonly Color RedBtn = new Color(0.85f, 0.3f, 0.3f);
    static readonly Color GreenBtn = new Color(0.25f, 0.68f, 0.4f);
    static readonly Color OrangeBtn = new Color(0.95f, 0.6f, 0.2f);

    static string pendingMessage;   // Instance가 생기기 전에 온 메시지

    Font font;
    RectTransform root, floatLayer;
    RectTransform topBar, bottomBar, summonWindow, gameOverPanel;

    Text statusText, waveButtonText, speedButtonText, sfxButtonText, musicButtonText;
    Button waveButton, speedButton, sfxButton, musicButton;
    Text drawToggleText, infoText, sellButtonText, resultText, drawButtonText;
    Button drawToggleButton, sellButton, drawButton;
    Text messageText;
    float messageUntil;
    Text gameOverTitle, gameOverSub;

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

    // 마우스가 UI 위에 있는지 (UI를 누를 때 뒤의 맵이 같이 클릭되지 않게)
    public static bool IsOverHUD(Vector2 screenPos)
    {
        if (Instance == null) return false;
        return Instance.Contains(Instance.topBar, screenPos)
            || Instance.Contains(Instance.bottomBar, screenPos)
            || Instance.Contains(Instance.summonWindow, screenPos)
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
        DrawWindowOpen = false;
        cam = Camera.main;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildUI();
        EnsureEventSystem();

        if (pendingMessage != null) { ShowMessage(pendingMessage); pendingMessage = null; }
    }

    void Start()
    {
        BuildSummonRows();
        SoundManager.StartMusic();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("HUD Canvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        root = canvasGo.GetComponent<RectTransform>();

        // 데미지 숫자는 다른 UI 뒤에
        floatLayer = NewRect("Floats", root);
        Stretch(floatLayer);

        BuildTopBar();
        BuildBottomBar();

        messageText = NewText("Message", root, "", 30, TextAnchor.MiddleCenter);
        Place(messageText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -TopHeight - 40), new Vector2(1000, 50));
        messageText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

        BuildSummonWindow();
        BuildGameOverPanel();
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
        st.offsetMin = new Vector2(24, 0); st.offsetMax = new Vector2(-900, 0);

        // 오른쪽부터 차례로: 웨이브 버튼, 배속, 배경음, 효과음
        float x = -16f;
        (waveButton, waveButtonText) = NewButton("WaveButton", topBar, "", OrangeBtn, () => WaveSpawner.Instance.StartNextWave(), 24);
        PlaceRight(waveButton, ref x, 330);
        (speedButton, speedButtonText) = NewButton("SpeedButton", topBar, "", GrayBtn, () => GameManager.Instance.ToggleSpeed(), 24);
        PlaceRight(speedButton, ref x, 140);
        (musicButton, musicButtonText) = NewButton("MusicButton", topBar, "", GrayBtn, () => SoundManager.MusicOn = !SoundManager.MusicOn, 22);
        PlaceRight(musicButton, ref x, 150);
        (sfxButton, sfxButtonText) = NewButton("SfxButton", topBar, "", GrayBtn, () => SoundManager.SfxOn = !SoundManager.SfxOn, 22);
        PlaceRight(sfxButton, ref x, 150);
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
        var dt = (RectTransform)drawToggleButton.transform;
        dt.anchorMin = dt.anchorMax = new Vector2(0, 0.5f);
        dt.pivot = new Vector2(0, 0.5f);
        dt.sizeDelta = new Vector2(280, BottomHeight - 24);
        dt.anchoredPosition = new Vector2(16, 0);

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
        it.offsetMin = new Vector2(320, 0); it.offsetMax = new Vector2(-300, 0);
    }

    RectTransform summonRows;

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
            string chance = db.CanDraw(i) ? $"{db.ChancePercent(i):0.#}%" : "합성 전용";
            var name = NewText("Grade" + i, summonRows, $"{g.gradeName}  <size=22>{chance}</size>", 28, TextAnchor.MiddleLeft);
            name.supportRichText = true;
            name.color = g.color;
            var nr = name.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0, 1); nr.pivot = new Vector2(0, 1);
            nr.sizeDelta = new Vector2(240, 40); nr.anchoredPosition = new Vector2(0, y);

            var units = new List<string>();
            foreach (Tower u in g.units) units.Add(u.towerName);
            var list = NewText("Units" + i, summonRows, string.Join(",  ", units), 24, TextAnchor.MiddleLeft);
            var lr = list.rectTransform;
            lr.anchorMin = new Vector2(0, 1); lr.anchorMax = new Vector2(1, 1); lr.pivot = new Vector2(0, 1);
            lr.offsetMin = new Vector2(250, y - 40); lr.offsetMax = new Vector2(0, y);
            y -= 48f;
        }
    }

    void BuildGameOverPanel()
    {
        gameOverPanel = NewPanel("GameOver", root, new Color(0, 0, 0, 0.6f));
        Stretch(gameOverPanel);

        var box = NewPanel("Box", gameOverPanel, WindowColor);
        Place(box, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 320));

        gameOverTitle = NewText("Title", box, "", 60, TextAnchor.MiddleCenter);
        Place(gameOverTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(480, 80));
        gameOverSub = NewText("Sub", box, "", 26, TextAnchor.MiddleCenter);
        Place(gameOverSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -140), new Vector2(480, 40));

        var (retry, _) = NewButton("Retry", box, "다시 하기", GreenBtn, () => GameManager.Instance.Restart(), 32);
        Place((RectTransform)retry.transform, new Vector2(0.5f, 0f), new Vector2(0, 70), new Vector2(280, 76));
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
            $"{gm.stage.stageName}     <color=#FFD54A>골드 {gm.Gold}</color>     <color=#FF7070>목숨 {gm.Lives}</color>     웨이브 {spawner.CurrentWave} / {spawner.TotalWaves}");

        bool counting = spawner.IsCountingDown && !gm.IsOver;
        waveButton.interactable = counting;
        if (counting) SetText(waveButtonText, $"바로 시작 ({Mathf.CeilToInt(spawner.Countdown)}초 후 자동)");
        else if (spawner.IsWaveRunning && !gm.IsOver) SetText(waveButtonText, "웨이브 진행 중...");
        else SetText(waveButtonText, "-");

        speedButton.interactable = gm.State != GameState.Lose;
        SetText(speedButtonText, gm.IsFast ? $"배속 x{gm.fastSpeed}" : "배속 x1");
        speedButton.image.color = gm.IsFast ? OrangeBtn : GrayBtn;

        SetText(sfxButtonText, SoundManager.SfxOn ? "효과음 켬" : "효과음 끔");
        sfxButton.image.color = SoundManager.SfxOn ? GrayBtn : new Color(0.2f, 0.2f, 0.22f);
        SetText(musicButtonText, SoundManager.MusicOn ? "배경음 켬" : "배경음 끔");
        musicButton.image.color = SoundManager.MusicOn ? GrayBtn : new Color(0.2f, 0.2f, 0.22f);

        // 아래쪽 바
        drawToggleButton.interactable = !gm.IsOver;
        SetText(drawToggleText, DrawWindowOpen ? "뽑기 창 닫기" : $"유닛 뽑기 ({summoner.CurrentDrawCost}G)");

        UnitDatabase db = summoner.database;
        BuildSpot sel = summoner.SelectedSpot;
        if (sel != null && sel.CurrentTower != null)
        {
            Tower t = sel.CurrentTower;
            UnitGrade g = db.grades[t.Grade];
            SetText(infoText,
                $"<color=#{ColorUtility.ToHtmlStringRGB(g.color)}>[{g.gradeName}]</color> <b>{t.towerName}</b>  ·  {t.AttackDescription}\n" +
                $"<size=22>공격력 {t.damage}   공속 {t.fireRate}/초   사거리 {t.range}</size>");
            sellButton.gameObject.SetActive(true);
            sellButton.interactable = !gm.IsOver;
            SetText(sellButtonText, $"판매 (+{summoner.SellPriceOf(t)}G)");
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
            SetText(drawButtonText, $"뽑기 ({summoner.CurrentDrawCost}G)");
            drawButton.image.color = gm.Gold >= summoner.CurrentDrawCost ? BlueBtn : GrayBtn;
            if (summoner.LastDrawn != null)
            {
                UnitGrade g = db.grades[summoner.LastDrawnGrade];
                SetText(resultText, $"방금 뽑은 유닛: <color=#{ColorUtility.ToHtmlStringRGB(g.color)}>[{g.gradeName}] {summoner.LastDrawn.towerName}</color>");
            }
            else SetText(resultText, "아직 뽑은 유닛이 없어요");
        }

        // 알림 메시지 (끝날 때 서서히 사라짐)
        float left = messageUntil - Time.unscaledTime;
        messageText.enabled = left > 0f;
        if (left > 0f) messageText.color = new Color(1, 1, 1, Mathf.Clamp01(left / 0.4f));

        // 승리 / 패배
        gameOverPanel.gameObject.SetActive(gm.IsOver);
        if (gm.IsOver)
        {
            bool win = gm.State == GameState.Win;
            SetText(gameOverTitle, win ? "승리!" : "패배...");
            gameOverTitle.color = win ? new Color(1f, 0.85f, 0.2f) : new Color(1f, 0.4f, 0.4f);
            SetText(gameOverSub, win ? $"남은 목숨 {gm.Lives}" : $"웨이브 {spawner.CurrentWave}에서 무너졌어요");
        }
    }

    void LateUpdate()
    {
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

    // ── UI 부품 만들기 도우미 ──

    static void SetText(Text t, string s)
    {
        if (t.text != s) t.text = s;   // 글자가 바뀔 때만 다시 그리게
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

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static RectTransform NewPanel(string name, Transform parent, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    Text NewText(string name, Transform parent, string text, int size, TextAnchor align)
    {
        RectTransform rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        return t;
    }

    (Button, Text) NewButton(string name, Transform parent, string label, Color color,
                             UnityEngine.Events.UnityAction onClick, int fontSize)
    {
        RectTransform rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0.88f, 0.88f, 0.88f);
        cb.highlightedColor = Color.white;                        // 마우스를 올리면 살짝 밝게
        cb.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        cb.selectedColor = cb.normalColor;                        // 누른 뒤에 밝은 채로 남지 않게
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.7f);
        cb.colorMultiplier = 1f;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        Text t = NewText("Label", rt, label, fontSize, TextAnchor.MiddleCenter);
        Stretch(t.rectTransform);
        return (btn, t);
    }
}
