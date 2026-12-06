using UnityEngine;
using UnityEngine.UI;
using static UIKit;

// 설정 창: 효과음, 배경음, 언어. 타이틀 화면과 게임 화면이 같이 쓴다.
// 만든 쪽에서 매 프레임 Refresh()를 불러 준다.
public class SettingsWindow
{
    public RectTransform Root { get; }

    readonly Text sfxText, musicText;
    readonly Button sfxButton, musicButton, koreanButton, englishButton;

    public bool IsOpen
    {
        get => Root.gameObject.activeSelf;
        set => Root.gameObject.SetActive(value);
    }

    public SettingsWindow(Transform parent)
    {
        Root = NewPanel("SettingsWindow", parent, WindowColor);
        Place(Root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 500));
        Root.gameObject.AddComponent<Outline>().effectColor = new Color(1, 1, 1, 0.15f);

        var title = NewText("Title", Root, "설정", 40, TextAnchor.MiddleCenter);
        Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -44), new Vector2(600, 56));

        var (close, _) = NewButton("Close", Root, "X", GrayBtn, Close, 26);
        Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(-34, -34), new Vector2(48, 48));

        // 한 줄 = 왼쪽 이름 + 오른쪽 버튼
        Label("효과음", -130);
        (sfxButton, sfxText) = NewButton("Sfx", Root, "", GrayBtn, () => { SoundManager.SfxOn = !SoundManager.SfxOn; SoundManager.Play(Sfx.Click); }, 28);
        Place((RectTransform)sfxButton.transform, new Vector2(0.5f, 1f), new Vector2(140, -130), new Vector2(300, 64));

        Label("배경음", -215);
        (musicButton, musicText) = NewButton("Music", Root, "", GrayBtn, () => { SoundManager.MusicOn = !SoundManager.MusicOn; SoundManager.Play(Sfx.Click); }, 28);
        Place((RectTransform)musicButton.transform, new Vector2(0.5f, 1f), new Vector2(140, -215), new Vector2(300, 64));

        // 언어 이름은 번역하지 않는다 (어느 언어에서든 자기 이름으로 보여야 찾기 쉽다)
        Label("언어", -300);
        (koreanButton, _) = NewButton("Korean", Root, "", GrayBtn, () => SetLanguage(Language.Korean), 28);
        Place((RectTransform)koreanButton.transform, new Vector2(0.5f, 1f), new Vector2(63, -300), new Vector2(146, 64));
        koreanButton.GetComponentInChildren<Text>().text = "한국어";
        (englishButton, _) = NewButton("English", Root, "", GrayBtn, () => SetLanguage(Language.English), 28);
        Place((RectTransform)englishButton.transform, new Vector2(0.5f, 1f), new Vector2(217, -300), new Vector2(146, 64));
        englishButton.GetComponentInChildren<Text>().text = "English";

        var (ok, _) = NewButton("Ok", Root, "닫기", BlueBtn, Close, 30);
        Place((RectTransform)ok.transform, new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(260, 72));

        IsOpen = false;
        Refresh();
    }

    void Label(string text, float y)
    {
        var t = NewText("Label", Root, text, 30, TextAnchor.MiddleLeft);
        Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(-170, y), new Vector2(240, 64));
    }

    void SetLanguage(Language lang)
    {
        Loc.Current = lang;
        SoundManager.Play(Sfx.Click);
    }

    void Close()
    {
        IsOpen = false;
        SoundManager.Play(Sfx.Click);
    }

    public void Toggle()
    {
        IsOpen = !IsOpen;
        SoundManager.Play(Sfx.Click);
    }

    // 켬/끔과 고른 언어 표시
    public void Refresh()
    {
        if (!IsOpen) return;
        bool sfx = SoundManager.SfxOn, music = SoundManager.MusicOn;
        SetText(sfxText, Loc.T(sfx ? "켬" : "끔"));
        sfxButton.image.color = sfx ? GreenBtn : DarkBtn;
        SetText(musicText, Loc.T(music ? "켬" : "끔"));
        musicButton.image.color = music ? GreenBtn : DarkBtn;

        bool korean = Loc.Current == Language.Korean;
        koreanButton.image.color = korean ? BlueBtn : DarkBtn;
        englishButton.image.color = korean ? DarkBtn : BlueBtn;
    }
}
