using System;
using System.Collections.Generic;
using UnityEngine;

// 길을 따라 이동하는 적. 끝까지 가면 목숨을 깎고, 죽으면 골드를 준다.
// 특수 능력(재생, 보호막, 분열, 보스 패턴)은 값이 0이 아닐 때만 켜진다.
public class Enemy : MonoBehaviour
{
    // 지금 살아있는 모든 적 목록 (타워가 목표를 찾을 때 사용)
    public static readonly List<Enemy> All = new List<Enemy>();

    public string enemyName = "일반 적";
    public float maxHp = 10f;
    public float speed = 2f;
    public float armor = 0f;        // 방어력: 맞을 때마다 데미지에서 이만큼 빠진다 (최소 20%는 들어감)
    public int goldReward = 5;      // 죽였을 때 받는 골드
    public int damageToBase = 1;    // 끝까지 갔을 때 깎이는 목숨
    public bool isBoss;             // 보스는 둔화가 절반만 먹히고, 등장/처치 때 연출이 크다

    [Header("재생: 한동안 안 맞으면 체력이 다시 찬다")]
    public float regenPerSecond = 0f;
    public float regenDelay = 1.5f;      // 마지막으로 맞은 뒤 이만큼 지나야 재생 시작

    [Header("보호막: 처음 몇 번은 맞아도 데미지가 없다")]
    public int shieldHits = 0;

    [Header("분열: 죽으면 작은 적이 나온다")]
    public Enemy splitInto;
    public int splitCount = 0;

    [Header("보스 패턴")]
    [Range(0f, 1f)] public float enrageAtHp = 0f;   // 체력이 이 비율 아래로 내려가면 분노 (0이면 없음)
    public float enrageSpeedMultiplier = 1.6f;
    public Enemy summonPrefab;                      // 주기적으로 불러내는 졸개
    public int summonCount = 0;
    public float summonEvery = 8f;

    public float Hp { get; private set; }
    public float DistanceTravelled { get; private set; }   // 많이 간 적일수록 큼
    public bool IsSlowed => slowUntil > Time.time;
    public int ShieldLeft { get; private set; }
    public bool IsEnraged { get; private set; }
    public float HpScale { get; private set; } = 1f;       // 스테이지/웨이브 체력 배율 (분열한 적과 졸개도 따라간다)
    public Action<Enemy> onRemoved;                          // 사라질 때 알림 (WaveSpawner가 사용)

    const float MinDamageRatio = 0.2f;
    static readonly Color SlowTint = new Color(0.45f, 0.8f, 1f);
    static readonly Color EnrageTint = new Color(1f, 0.3f, 0.25f);

    EnemyPath path;
    int nextIndex;
    bool removed;

    SpriteRenderer sr;
    Color baseColor;
    float flash;         // 맞으면 1 → 0으로 줄어드는 하얀 번쩍임
    float slowAmount;    // 0.4 = 40% 느려짐
    float slowUntil;
    float lastHitTime = -100f;
    float summonTimer;
    SpriteRenderer shieldView;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    // 길의 처음에서 출발. hpScale = 체력 배율
    public void Init(EnemyPath enemyPath, float hpScale = 1f)
    {
        InitAt(enemyPath, 1, enemyPath.GetPoint(0), 0f, hpScale);
    }

    // 길 중간에서 출발 (분열한 적, 보스가 부른 졸개)
    public void InitAt(EnemyPath enemyPath, int nextPoint, Vector3 position, float travelled, float hpScale)
    {
        path = enemyPath;
        HpScale = hpScale;
        maxHp *= hpScale;
        Hp = maxHp;
        transform.position = position;
        nextIndex = nextPoint;
        DistanceTravelled = travelled;
        ShieldLeft = shieldHits;
        summonTimer = summonEvery;
        if (ShieldLeft > 0) CreateShieldView();
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        UpdateLook();
        if (path == null || removed) return;

        UpdateAbilities();

        float currentSpeed = speed * (IsSlowed ? 1f - slowAmount : 1f) * (IsEnraged ? enrageSpeedMultiplier : 1f);
        Vector3 target = path.GetPoint(nextIndex);
        Vector3 before = transform.position;
        transform.position = Vector3.MoveTowards(before, target, currentSpeed * Time.deltaTime);
        DistanceTravelled += Vector3.Distance(before, transform.position);

        if (transform.position == target)
        {
            nextIndex++;
            if (nextIndex >= path.Count)
            {
                if (path.loop) nextIndex = 0;   // 고리 길: 처음으로 돌아가 계속 돈다
                else ReachEnd();
            }
        }
    }

    void UpdateAbilities()
    {
        // 재생
        if (regenPerSecond > 0f && Hp < maxHp && Time.time - lastHitTime >= regenDelay)
            Hp = Mathf.Min(maxHp, Hp + regenPerSecond * HpScale * Time.deltaTime);

        // 졸개 부르기
        if (summonPrefab != null && summonCount > 0)
        {
            summonTimer -= Time.deltaTime;
            if (summonTimer <= 0f)
            {
                summonTimer = summonEvery;
                Effects.Ring(transform.position, 1.5f, baseColor, 0.4f);
                for (int i = 0; i < summonCount; i++)
                    SpawnChild(summonPrefab, i, summonCount);
            }
        }
    }

    // 나와 같은 자리, 같은 진행도에서 작은 적을 내보낸다 (조금씩 흩어지게)
    void SpawnChild(Enemy prefab, int i, int count)
    {
        Vector3 offset = (Vector3)(UnityEngine.Random.insideUnitCircle * 0.25f);
        float back = (i - (count - 1) / 2f) * 0.05f;   // 진행도를 살짝 달리 해서 타겟 순서가 생기게
        if (WaveSpawner.Instance != null)
            WaveSpawner.Instance.SpawnAt(prefab, path, nextIndex, transform.position + offset, DistanceTravelled + back, HpScale);
    }

    // 맞으면 하얗게 번쩍, 둔화 중이면 파랗게, 분노하면 빨갛게
    void UpdateLook()
    {
        if (sr == null) return;
        flash = Mathf.Max(0f, flash - Time.deltaTime * 10f);
        Color c = baseColor;
        if (IsEnraged) c = Color.Lerp(baseColor, EnrageTint, 0.5f + 0.2f * Mathf.Sin(Time.time * 12f));
        if (IsSlowed) c = Color.Lerp(c, SlowTint, 0.6f);
        // 원래 색이 흰색(직접 그린 그림)이면 하얗게 번쩍여도 티가 안 나서 붉게 번쩍인다
        Color flashColor = baseColor.grayscale > 0.9f ? new Color(1f, 0.35f, 0.35f) : Color.white;
        sr.color = Color.Lerp(c, flashColor, flash);

        if (shieldView != null)
        {
            shieldView.enabled = ShieldLeft > 0;
            shieldView.transform.localScale = Vector3.one * (1.5f + 0.06f * Mathf.Sin(Time.time * 6f));
        }
    }

    void CreateShieldView()
    {
        if (shieldView != null) return;
        shieldView = new GameObject("Shield").AddComponent<SpriteRenderer>();
        shieldView.transform.SetParent(transform, false);
        shieldView.sprite = Shapes.Ring;
        shieldView.color = new Color(0.5f, 0.9f, 1f, 0.9f);
        shieldView.sortingOrder = (sr != null ? sr.sortingOrder : 10) + 1;
    }

    // 방어력을 뺀 실제 데미지를 돌려준다
    public float DamageAfterArmor(float damage)
    {
        return Mathf.Max(damage - armor, damage * MinDamageRatio);
    }

    public void TakeDamage(float damage)
    {
        if (removed) return;
        lastHitTime = Time.time;

        // 보호막이 남아 있으면 한 번 막는다
        if (ShieldLeft > 0)
        {
            ShieldLeft--;
            flash = 0.5f;
            Effects.Ring(transform.position, 0.6f, new Color(0.5f, 0.9f, 1f), 0.2f);
            Effects.FloatText(transform.position, Loc.T("막힘"), new Color(0.5f, 0.9f, 1f), 18);
            return;
        }

        float dealt = DamageAfterArmor(damage);
        Hp -= dealt;
        flash = 1f;

        string text = dealt >= 10f ? dealt.ToString("0") : dealt.ToString("0.#");
        Effects.FloatText(transform.position, text, armor > 0f && dealt < damage ? new Color(0.75f, 0.75f, 0.75f) : Color.white,
                          isBoss ? 26 : 20);

        if (Hp <= 0) { Die(); return; }

        if (!IsEnraged && enrageAtHp > 0f && Hp <= maxHp * enrageAtHp) Enrage();
    }

    void Enrage()
    {
        IsEnraged = true;
        Effects.Ring(transform.position, 2.2f, EnrageTint, 0.5f);
        Effects.Shake(0.25f, 0.3f);
        SoundManager.Play(Sfx.LifeLost);
        GameHUD.ShowMessage(Loc.F("{0}이(가) 분노했어요!", Loc.T(enemyName)));
    }

    // 둔화: 더 센 둔화가 들어오면 덮어쓰고, 시간은 더 긴 쪽으로
    public void ApplySlow(float amount, float duration)
    {
        if (removed) return;
        if (isBoss) amount *= 0.5f;
        if (!IsSlowed || amount >= slowAmount) slowAmount = amount;
        slowUntil = Mathf.Max(slowUntil, Time.time + duration);
    }

    void Die()
    {
        GameManager.Instance.AddGold(goldReward);
        Effects.Burst(transform.position, baseColor, isBoss ? 30 : 10, isBoss ? 5f : 3f, isBoss ? 0.25f : 0.15f);
        if (isBoss)
        {
            Effects.Ring(transform.position, 2.5f, baseColor, 0.5f);
            Effects.Shake(0.2f, 0.3f);
        }
        Effects.FloatText(transform.position + Vector3.up * 0.3f, $"+{goldReward}G", new Color(1f, 0.85f, 0.2f), 20);
        SoundManager.Play(isBoss ? Sfx.Boom : Sfx.EnemyDie);

        // 분열: 죽은 자리에서 작은 적이 나온다
        if (splitInto != null)
            for (int i = 0; i < splitCount; i++) SpawnChild(splitInto, i, splitCount);

        Remove();
    }

    void ReachEnd()
    {
        GameManager.Instance.LoseLife(damageToBase);
        Effects.Shake(isBoss ? 0.35f : 0.12f, isBoss ? 0.4f : 0.2f);
        Remove();
    }

    void Remove()
    {
        if (removed) return;
        removed = true;
        onRemoved?.Invoke(this);
        Destroy(gameObject);
    }
}
