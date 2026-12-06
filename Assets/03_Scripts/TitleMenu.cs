using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UIKit;

// 타이틀 화면과 스테이지 선택 화면. Title 씬에 하나 둔다.
// UI는 실행될 때 코드로 만든다. 스테이지 목록은 Inspector의 Stages에서 고친다.
public class TitleMenu : MonoBehaviour
{
    [Serializable]
    public class StageEntry
    {
        public string sceneName = "Stage1";   // 불러올 씬 이름 (Build Profiles에 들어 있어야 한다)
        public StageData data;                // 이름/웨이브 수/시작 골드 표시용
    }

    public string gameTitle = "랜덤 타워 디펜스";
    public string subtitle = "뽑고, 합치고, 막아내라!";
    public List<StageEntry> stages = new List<StageEntry>();

    // 배경에 떠다니는 등급 색 네모들
    static readonly Color[] GradeColors =
    {
        new Color(0.6f, 0.6f, 0.6f), new Color(0.2f, 0.75f, 1f), new Color(0.7f, 0.35f, 1f),
        new Color(1f, 0.6f, 0.1f), new Color(1f, 0.25f, 0.35f),
    };

    class Floater { public RectTransform rt; public Vector2 velocity; public float spin; }
    readonly List<Floater> floaters = new List<Floater>();

    RectTransform root, mainPanel, stagePanel;
    Text sfxText, musicText, titleText;

    public bool StageSelectOpen => stagePanel != null && stagePanel.gameObject.activeSelf;

    void Awake()
    {
        Time.timeScale = 1f;
        root = NewCanvas("Title Canvas", transform, 0);
        EnsureEventSystem();

        var bg = NewPanel("Background", root, new Color(0.07f, 0.08f, 0.13f));
        Stretch(bg);
        BuildFloaters();
        BuildMainPanel();
        BuildStagePanel();
        ShowStageSelect(false);
    }

    void Start()
    {
        SoundManager.StartMusic();
    }

    void BuildFloaters()
    {
        var layer = NewRect("Floaters", root);
        Stretch(layer);
        var rng = new System.Random(7);
        for (int i = 0; i < 26; i++)
        {
            float size = 30 + (float)rng.NextDouble() * 70;
            var rt = NewPanel("Sq" + i, layer, Color.white);
            Color c = GradeColors[i % GradeColors.Length];
            c.a = 0.18f;
            rt.GetComponent<Image>().color = c;
            rt.GetComponent<Image>().raycastTarget = false;
            Place(rt, Vector2.zero, new Vector2((float)rng.NextDouble() * 1920, (float)rng.NextDouble() * 1080), new Vector2(size, size));
            floaters.Add(new Floater
            {
                rt = rt,
                velocity = new Vector2((float)rng.NextDouble() * 40 - 20, 15 + (float)rng.NextDouble() * 35),
                spin = (float)rng.NextDouble() * 60 - 30,
            });
        }
    }

    void BuildMainPanel()
    {
        mainPanel = NewRect("Main", root);
        Stretch(mainPanel);

        titleText = NewText("Title", mainPanel, gameTitle, 120, TextAnchor.MiddleCenter);
        titleText.fontStyle = FontStyle.Bold;
        Place(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 250), new Vector2(1400, 160));
        var o = titleText.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0, 0, 0, 0.8f);
        o.effectDistance = new Vector2(4, -4);

        var sub = NewText("Subtitle", mainPanel, subtitle, 40, TextAnchor.MiddleCenter);
        sub.color = new Color(1f, 0.85f, 0.4f);
        Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(1200, 60));

        var (start, _) = NewButton("Start", mainPanel, "게임 시작", BlueBtn, () => { SoundManager.Play(Sfx.Click); ShowStageSelect(true); }, 44);
        Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(420, 100));

        var (sfx, st) = NewButton("Sfx", mainPanel, "", GrayBtn, () => SoundManager.SfxOn = !SoundManager.SfxOn, 28);
        Place((RectTransform)sfx.transform, new Vector2(0.5f, 0.5f), new Vector2(-105, -140), new Vector2(200, 66));
        sfxText = st;
        var (music, mt) = NewButton("Music", mainPanel, "", GrayBtn, () => SoundManager.MusicOn = !SoundManager.MusicOn, 28);
        Place((RectTransform)music.transform, new Vector2(0.5f, 0.5f), new Vector2(105, -140), new Vector2(200, 66));
        musicText = mt;

        var (quit, _) = NewButton("Quit", mainPanel, "게임 종료", DarkBtn, Quit, 30);
        Place((RectTransform)quit.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -240), new Vector2(420, 76));
    }

    void BuildStagePanel()
    {
        stagePanel = NewRect("StageSelect", root);
        Stretch(stagePanel);

        var title = NewText("Title", stagePanel, "스테이지 선택", 64, TextAnchor.MiddleCenter);
        title.fontStyle = FontStyle.Bold;
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -120), new Vector2(1000, 90));
        title.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

        const float cardW = 380f, cardH = 460f, gap = 40f;
        float totalW = stages.Count * cardW + Mathf.Max(0, stages.Count - 1) * gap;
        for (int i = 0; i < stages.Count; i++)
        {
            StageEntry entry = stages[i];
            float x = -totalW / 2f + cardW / 2f + i * (cardW + gap);
            BuildStageCard(entry, i, new Vector2(x, -10), new Vector2(cardW, cardH));
        }

        var (back, _) = NewButton("Back", stagePanel, "뒤로", GrayBtn, () => { SoundManager.Play(Sfx.Click); ShowStageSelect(false); }, 32);
        Place((RectTransform)back.transform, new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(300, 80));
    }

    void BuildStageCard(StageEntry entry, int index, Vector2 pos, Vector2 size)
    {
        var card = NewPanel("Stage" + (index + 1), stagePanel, WindowColor);
        Place(card, new Vector2(0.5f, 0.5f), pos, size);
        bool cleared = StageRecords.IsCleared(entry.sceneName);
        card.gameObject.AddComponent<Outline>().effectColor = cleared ? new Color(1f, 0.8f, 0.2f, 0.8f) : new Color(1, 1, 1, 0.15f);

        string name = entry.data != null ? entry.data.stageName : entry.sceneName;
        var nameText = NewText("Name", card, name, 44, TextAnchor.MiddleCenter);
        nameText.fontStyle = FontStyle.Bold;
        Place(nameText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(size.x - 20, 60));

        int waves = entry.data != null ? entry.data.waves.Count : 0;
        string info = entry.data != null
            ? $"웨이브 {waves}개\n시작 골드 {entry.data.startGold}G\n목숨 {entry.data.startLives}"
            : "";
        var infoText = NewText("Info", card, info, 28, TextAnchor.MiddleCenter);
        infoText.color = new Color(0.8f, 0.82f, 0.88f);
        infoText.lineSpacing = 1.2f;
        Place(infoText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(size.x - 20, 150));

        int best = StageRecords.BestWave(entry.sceneName);
        string record = cleared ? "<color=#FFD54A>★ 클리어</color>"
                      : best > 0 ? $"최고 기록: 웨이브 {best}" + (waves > 0 ? $" / {waves}" : "")
                      : "<color=#888888>아직 기록 없음</color>";
        var recordText = NewText("Record", card, record, 30, TextAnchor.MiddleCenter);
        recordText.supportRichText = true;
        Place(recordText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(size.x - 20, 50));

        string scene = entry.sceneName;
        var (play, _) = NewButton("Play", card, "시작", GreenBtn, () => LoadStage(scene), 36);
        Place((RectTransform)play.transform, new Vector2(0.5f, 0f), new Vector2(0, 66), new Vector2(size.x - 80, 84));
    }

    public void ShowStageSelect(bool show)
    {
        mainPanel.gameObject.SetActive(!show);
        stagePanel.gameObject.SetActive(show);
    }

    public void LoadStage(string sceneName)
    {
        SoundManager.Play(Sfx.Click);
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"'{sceneName}' 씬이 Build Profiles의 씬 목록에 없어요. 'TowerDefense → 샘플 씬 다시 만들기'를 다시 실행해 주세요.");
            return;
        }
        SceneManager.LoadScene(sceneName);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        SetText(sfxText, SoundManager.SfxOn ? "효과음 켬" : "효과음 끔");
        SetText(musicText, SoundManager.MusicOn ? "배경음 켬" : "배경음 끔");

        // 제목이 살짝 둥실둥실
        float t = Time.unscaledTime;
        titleText.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(t * 2f) * 0.02f);

        // 배경 네모들은 위로 떠오르며 돌다가 화면 밖으로 나가면 아래에서 다시 나온다
        float dt = Time.unscaledDeltaTime;
        foreach (Floater f in floaters)
        {
            Vector2 p = f.rt.anchoredPosition + f.velocity * dt;
            if (p.y > 1150) p = new Vector2(UnityEngine.Random.Range(0f, 1920f), -80);
            if (p.x < -80) p.x = 2000; else if (p.x > 2000) p.x = -80;
            f.rt.anchoredPosition = p;
            f.rt.Rotate(0, 0, f.spin * dt);
        }
    }
}
