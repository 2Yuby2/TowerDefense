using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static UIKit;

// 타이틀 화면. Title 씬에 하나 둔다. "게임 시작"을 누르면 Stages 목록의 첫 스테이지부터 시작한다.
// 다음 스테이지로는 승리 창의 "다음 스테이지" 버튼으로 넘어간다 (Build Profiles의 씬 순서대로).
// UI는 실행될 때 코드로 만든다.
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
    public string endlessScene = "Endless";   // 무한 모드 씬 이름

    // 배경에 떠다니는 등급 색 네모들
    static readonly Color[] GradeColors =
    {
        new Color(0.6f, 0.6f, 0.6f), new Color(0.2f, 0.75f, 1f), new Color(0.7f, 0.35f, 1f),
        new Color(1f, 0.6f, 0.1f), new Color(1f, 0.25f, 0.35f),
    };

    class Floater { public RectTransform rt; public Vector2 velocity; public float spin; }
    readonly List<Floater> floaters = new List<Floater>();

    RectTransform root, mainPanel;
    Text titleText, endlessText;
    SettingsWindow settings;

    public SettingsWindow Settings => settings;

    void Awake()
    {
        Time.timeScale = 1f;
        root = NewCanvas("Title Canvas", transform, 0);
        EnsureEventSystem();

        var bg = NewPanel("Background", root, new Color(0.07f, 0.08f, 0.13f));
        Stretch(bg);
        BuildFloaters();
        BuildMainPanel();
        settings = new SettingsWindow(root);   // 맨 나중에 만들어야 다른 UI 위에 보인다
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

        var (start, _) = NewButton("Start", mainPanel, "게임 시작", BlueBtn, StartGame, 44);
        Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(420, 100));

        // 무한 모드: 버튼 안에 최고 기록도 보여준다
        var (endless, et) = NewButton("Endless", mainPanel, "", PurpleBtn, StartEndless, 34);
        Place((RectTransform)endless.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -135), new Vector2(420, 90));
        endlessText = et;
        endlessText.supportRichText = true;

        var (settingsButton, _) = NewButton("Settings", mainPanel, "설정", GrayBtn, () => settings.Toggle(), 30);
        Place((RectTransform)settingsButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -240), new Vector2(420, 72));

        var (quit, _) = NewButton("Quit", mainPanel, "게임 종료", DarkBtn, Quit, 30);
        Place((RectTransform)quit.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(420, 72));
    }

    // 첫 스테이지부터 시작
    public void StartGame()
    {
        if (stages.Count == 0) { Debug.LogError("TitleMenu의 Stages 목록이 비어 있어요"); return; }
        LoadStage(stages[0].sceneName);
    }

    // 무한 모드 시작
    public void StartEndless()
    {
        LoadStage(endlessScene);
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
        settings.Refresh();
        int best = StageRecords.BestWave(endlessScene);
        SetText(endlessText, Loc.T("무한 모드") + (best > 0 ? $"\n<size=22>{Loc.F("최고 웨이브 {0}", best)}</size>" : ""));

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
