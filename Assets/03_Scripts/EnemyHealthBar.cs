using UnityEngine;

// 적 머리 위 체력바. 한 번이라도 맞으면 보이기 시작한다.
// 적 프리팹의 자식 "HealthBar"에 붙어 있고, 그 아래 배경(background)과 채움(fill) 그림이 있다.
public class EnemyHealthBar : MonoBehaviour
{
    public SpriteRenderer background;
    public SpriteRenderer fill;
    public float width = 0.6f;      // 체력바 가로 길이 (월드 단위, 적 크기와 상관없이 같음)
    public float height = 0.08f;
    public float yOffset = 0.4f;    // 적 중심에서 위로 얼마나 띄울지
    public Color fullColor = new Color(0.3f, 0.9f, 0.3f);
    public Color lowColor = new Color(0.95f, 0.2f, 0.2f);

    Enemy enemy;

    void Awake()
    {
        enemy = GetComponentInParent<Enemy>();

        // 적 크기(스케일)가 달라도 체력바는 항상 같은 크기로 보이게
        Vector3 parentScale = transform.parent.lossyScale;
        transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f);
        transform.localPosition = new Vector3(0f, yOffset / parentScale.y, 0f);

        background.transform.localScale = new Vector3(width, height, 1f);
        SetVisible(false);
    }

    void LateUpdate()
    {
        float ratio = Mathf.Clamp01(enemy.Hp / enemy.maxHp);
        if (ratio >= 1f) { SetVisible(false); return; }

        SetVisible(true);
        // 왼쪽 끝을 고정한 채로 오른쪽부터 줄어들게
        fill.transform.localScale = new Vector3(width * ratio, height, 1f);
        fill.transform.localPosition = new Vector3(-width * (1f - ratio) / 2f, 0f, 0f);
        fill.color = Color.Lerp(lowColor, fullColor, ratio);
    }

    void SetVisible(bool visible)
    {
        background.enabled = visible;
        fill.enabled = visible;
    }

    public bool IsVisible => fill.enabled;
}
