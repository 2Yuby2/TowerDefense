using System.Collections.Generic;
using UnityEngine;

// 화면 효과 모음: 파티클 터짐, 퍼지는 고리, 번개 줄기, 화면 흔들림, 떠오르는 글자.
// 처음 쓰일 때 씬에 자동으로 생긴다. 어디서든 Effects.Burst(...)처럼 부르면 된다.
public class Effects : MonoBehaviour
{
    static Effects instance;

    static Effects Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("Effects").AddComponent<Effects>();
            return instance;
        }
    }

    // 잠깐 보였다 사라지는 그림 하나
    class Piece
    {
        public SpriteRenderer sr;
        public Vector3 velocity;
        public float life, maxLife;
        public Vector3 startScale, endScale;
        public Color color;
        public bool shrinkAlpha = true;
    }

    readonly List<Piece> active = new List<Piece>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

    Camera cam;
    Vector3 camBasePos;
    float shakeTime, shakeStrength;

    void Awake()
    {
        cam = Camera.main;
        if (cam != null) camBasePos = cam.transform.position;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ── 공개 함수 ──

    // 작은 원들이 사방으로 튀는 효과 (적 처치, 합성)
    public static void Burst(Vector3 pos, Color color, int count = 10, float speed = 3f, float size = 0.15f)
    {
        Effects fx = Instance;
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized * Random.Range(0.4f, 1f) * speed;
            float s = size * Random.Range(0.7f, 1.3f);
            fx.Spawn(Shapes.Circle, pos, color, dir, Random.Range(0.3f, 0.55f),
                     Vector3.one * s, Vector3.zero, 30);
        }
    }

    // 퍼지는 고리 (범위 공격, 합성)
    public static void Ring(Vector3 pos, float radius, Color color, float duration = 0.3f)
    {
        Instance.Spawn(Shapes.Ring, pos, color, Vector3.zero, duration,
                       Vector3.one * radius * 0.4f, Vector3.one * radius * 2f, 29);
    }

    // 두 점을 잇는 번쩍이는 줄 (연쇄 번개)
    public static void Line(Vector3 a, Vector3 b, Color color, float width = 0.08f, float duration = 0.15f)
    {
        Vector3 mid = (a + b) / 2f;
        float len = Vector3.Distance(a, b);
        float angle = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        Piece p = Instance.Spawn(Shapes.Square, mid, color, Vector3.zero, duration,
                                 new Vector3(len, width, 1f), new Vector3(len, width * 0.3f, 1f), 31);
        p.sr.transform.rotation = Quaternion.Euler(0, 0, angle);
    }

    // 레전드/신화 등장: 고리 여러 겹 + 빛기둥 + 큰 터짐 + 화면 흔들림
    public static void Jackpot(Vector3 pos, Color color)
    {
        Effects fx = Instance;
        Ring(pos, 0.9f, Color.white, 0.35f);
        Ring(pos, 1.8f, color, 0.6f);
        Ring(pos, 2.8f, color, 0.9f);
        Burst(pos, color, 40, 7f, 0.22f);
        Burst(pos, Color.white, 16, 4f, 0.12f);

        // 하늘에서 내려오는 빛기둥
        Color pillar = color; pillar.a = 0.75f;
        fx.Spawn(Shapes.Square, pos + Vector3.up * 6f, pillar, Vector3.zero, 0.9f,
                 new Vector3(1.1f, 12f, 1f), new Vector3(0.05f, 12f, 1f), 28);
        Shake(0.25f, 0.35f);
    }

    // 화면 흔들림 (목숨이 깎일 때)
    public static void Shake(float strength = 0.15f, float duration = 0.2f)
    {
        Effects fx = Instance;
        fx.shakeStrength = Mathf.Max(fx.shakeStrength, strength);
        fx.shakeTime = Mathf.Max(fx.shakeTime, duration);
    }

    // 월드 위치에 떠오르는 글자 (데미지 숫자, 골드 획득)
    public static void FloatText(Vector3 worldPos, string text, Color color, int fontSize = 22)
    {
        if (GameHUD.Instance != null) GameHUD.Instance.ShowFloatText(worldPos, text, color, fontSize);
    }

    // ── 내부 ──

    Piece Spawn(Sprite sprite, Vector3 pos, Color color, Vector3 velocity, float life,
                Vector3 startScale, Vector3 endScale, int order)
    {
        SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : CreateRenderer();
        sr.gameObject.SetActive(true);
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        sr.transform.position = new Vector3(pos.x, pos.y, 0f);
        sr.transform.rotation = Quaternion.identity;
        sr.transform.localScale = startScale;

        var p = new Piece
        {
            sr = sr, velocity = velocity, life = life, maxLife = life,
            startScale = startScale, endScale = endScale, color = color,
        };
        active.Add(p);
        return p;
    }

    SpriteRenderer CreateRenderer()
    {
        var go = new GameObject("fx");
        go.transform.SetParent(transform, false);
        return go.AddComponent<SpriteRenderer>();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            Piece p = active[i];
            p.life -= dt;
            if (p.life <= 0f)
            {
                p.sr.gameObject.SetActive(false);
                pool.Push(p.sr);
                active.RemoveAt(i);
                continue;
            }

            float t = 1f - p.life / p.maxLife;   // 0 → 1
            p.sr.transform.position += p.velocity * dt;
            p.velocity *= 1f - 4f * dt;           // 점점 느려짐
            p.sr.transform.localScale = Vector3.Lerp(p.startScale, p.endScale, t);
            Color c = p.color;
            if (p.shrinkAlpha) c.a *= 1f - t;
            p.sr.color = c;
        }
    }

    void LateUpdate()
    {
        if (cam == null) return;
        if (shakeTime > 0f)
        {
            // 게임이 멈춰도(패배) 흔들림은 끝나도록 실제 시간 기준
            shakeTime -= Time.unscaledDeltaTime;
            Vector2 offset = Random.insideUnitCircle * shakeStrength;
            cam.transform.position = camBasePos + new Vector3(offset.x, offset.y, 0f);
            if (shakeTime <= 0f) shakeStrength = 0f;
        }
        else
        {
            cam.transform.position = camBasePos;
        }
    }
}
