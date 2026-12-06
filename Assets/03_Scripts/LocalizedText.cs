using UnityEngine;
using UnityEngine.UI;

// 고정된 글자(버튼 이름, 창 제목)에 붙여 두면 언어가 바뀔 때 자동으로 다시 번역된다.
// UIKit.NewText / NewButton이 글자가 있으면 알아서 붙여 준다.
[RequireComponent(typeof(Text))]
public class LocalizedText : MonoBehaviour
{
    public string key;   // 한국어 원문

    Text text;

    public void SetKey(string korean)
    {
        key = korean;
        Apply();
    }

    void OnEnable()
    {
        Loc.Changed += Apply;
        Apply();
    }

    void OnDisable()
    {
        Loc.Changed -= Apply;
    }

    void Apply()
    {
        if (string.IsNullOrEmpty(key)) return;
        if (text == null) text = GetComponent<Text>();
        text.text = Loc.T(key);
    }
}
