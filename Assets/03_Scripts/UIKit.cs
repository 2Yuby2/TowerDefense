using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// 코드로 uGUI를 만들 때 쓰는 도우미 모음 (게임 화면 HUD, 타이틀 화면, 설정 창이 같이 쓴다).
// 기준 해상도는 1920x1080.
public static class UIKit
{
    public static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.12f, 0.92f);
    public static readonly Color WindowColor = new Color(0.11f, 0.12f, 0.16f, 0.97f);
    public static readonly Color BlueBtn = new Color(0.25f, 0.5f, 0.95f);
    public static readonly Color GrayBtn = new Color(0.3f, 0.33f, 0.4f);
    public static readonly Color DarkBtn = new Color(0.2f, 0.2f, 0.22f);
    public static readonly Color RedBtn = new Color(0.85f, 0.3f, 0.3f);
    public static readonly Color GreenBtn = new Color(0.25f, 0.68f, 0.4f);
    public static readonly Color OrangeBtn = new Color(0.95f, 0.6f, 0.2f);
    public static readonly Color PurpleBtn = new Color(0.55f, 0.35f, 0.85f);

    static Font font;
    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    // 화면 전체를 덮는 캔버스
    public static RectTransform NewCanvas(string name, Transform parent, int sortingOrder)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return go.GetComponent<RectTransform>();
    }

    // 버튼이 눌리려면 EventSystem이 씬에 하나 있어야 한다
    public static void EnsureEventSystem()
    {
        if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    public static void SetText(Text t, string s)
    {
        if (t.text != s) t.text = s;   // 글자가 바뀔 때만 다시 그리게
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // anchor 지점을 기준으로 pos만큼 떨어진 곳에 size 크기로 놓는다
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static RectTransform NewPanel(string name, Transform parent, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    public static Text NewText(string name, Transform parent, string text, int size, TextAnchor align)
    {
        RectTransform rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = Font;
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        // 처음부터 글자가 있으면 고정 글자로 보고 언어가 바뀔 때 다시 번역되게 한다.
        // (매 프레임 바뀌는 글자는 ""로 만들고 SetText(t, Loc.T(...))로 쓴다)
        if (!string.IsNullOrEmpty(text)) t.gameObject.AddComponent<LocalizedText>().SetKey(text);
        return t;
    }

    public static (Button, Text) NewButton(string name, Transform parent, string label, Color color,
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

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
}
