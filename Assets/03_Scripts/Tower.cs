using UnityEngine;

// 공격 방식
public enum AttackType
{
    Single,   // 한 마리만 때린다
    Splash,   // 맞은 곳 주변 적을 모두 때린다
    Slow,     // 때리고 느리게 만든다
    Chain,    // 맞은 적에서 가까운 적으로 번개가 튄다
}

// 사거리 안의 적을 자동으로 쏘는 유닛(타워).
public class Tower : MonoBehaviour
{
    public string towerName = "기본 타워";
    public AttackType attackType = AttackType.Single;
    public float range = 2.5f;        // 사거리
    public float fireRate = 1f;       // 1초에 몇 발
    public float damage = 3f;
    public Projectile projectilePrefab;
    public Color projectileColor = new Color(1f, 0.9f, 0.2f);
    public SpriteRenderer gradeFrame; // 등급 색을 보여주는 테두리 (자식 오브젝트)

    [Header("범위 공격 (Splash)")]
    public float splashRadius = 1.2f;

    [Header("둔화 (Slow)")]
    [Range(0f, 0.9f)] public float slowAmount = 0.4f;   // 0.4 = 40% 느려짐
    public float slowDuration = 1.5f;

    [Header("연쇄 번개 (Chain)")]
    public int chainCount = 3;          // 첫 목표 다음에 몇 번 더 튀는지
    public float chainRange = 1.8f;     // 튈 수 있는 거리
    [Range(0f, 1f)] public float chainFalloff = 0.8f;   // 튈 때마다 데미지 배율

    public Tower SourcePrefab { get; private set; }   // 어떤 프리팹에서 나왔는지 (합성할 때 "같은 유닛"인지 비교)
    public int Grade { get; private set; }

    // 등급 강화가 반영된 실제 공격력
    public float Damage => damage * (UnitSummoner.Instance != null ? UnitSummoner.Instance.DamageMultiplier(Grade) : 1f);

    float cooldown;
    Vector3 baseScale;
    bool selected;
    Color gradeColor = Color.gray;
    Vector3 frameBaseScale;

    GameObject rangeView;   // 사거리 원 (선택/드래그 중에만 보임)
    bool mergeHint;         // 합성 상대로 반짝이는 중

    void Awake()
    {
        baseScale = transform.localScale;
        if (gradeFrame != null) frameBaseScale = gradeFrame.transform.localScale;
    }

    void OnDestroy()
    {
        if (rangeView != null) Destroy(rangeView);
    }

    public void Setup(Tower prefab, int grade, Color color)
    {
        SourcePrefab = prefab;
        Grade = grade;
        gradeColor = color;
        if (gradeFrame != null) gradeFrame.color = color;
    }

    // 공격 방식 설명 (UI에 표시)
    public string AttackDescription
    {
        get
        {
            switch (attackType)
            {
                case AttackType.Splash: return Loc.F("범위 공격 (반경 {0})", splashRadius);
                case AttackType.Slow: return Loc.F("둔화 {0}% ({1}초)", (slowAmount * 100).ToString("0"), slowDuration);
                case AttackType.Chain: return Loc.F("연쇄 번개 ({0}회 튐)", chainCount);
                default: return Loc.T("단일 공격");
            }
        }
    }

    // 유닛 크기 (월드 단위, 1 = 칸 크기 1). PlacementGrid의 Cell Size x Unit Scale로 정해진다
    public void SetSize(float worldSize)
    {
        baseScale = new Vector3(worldSize, worldSize, 1f);
        transform.localScale = selected ? baseScale * 1.2f : baseScale;
    }

    // 선택되면 살짝 커지고 사거리 원이 보인다
    public void SetSelected(bool on)
    {
        selected = on;
        transform.localScale = on ? baseScale * 1.2f : baseScale;
        ShowRange(on);
    }

    public void ShowRange(bool show)
    {
        if (show && rangeView == null) rangeView = CreateRangeView();
        if (rangeView != null) rangeView.SetActive(show);
    }

    GameObject CreateRangeView()
    {
        // 타워 자식으로 두면 타워 크기(선택 시 커짐)를 따라 같이 커지므로 따로 만든다
        var root = new GameObject(towerName + " 사거리");
        float d = range * 2f;
        root.transform.localScale = new Vector3(d, d, 1f);

        var fill = new GameObject("Fill").AddComponent<SpriteRenderer>();
        fill.transform.SetParent(root.transform, false);
        fill.sprite = Shapes.Circle;
        fill.color = new Color(1f, 1f, 1f, 0.07f);
        fill.sortingOrder = 2;

        var ring = new GameObject("Ring").AddComponent<SpriteRenderer>();
        ring.transform.SetParent(root.transform, false);
        ring.sprite = Shapes.Ring;
        ring.color = new Color(1f, 1f, 1f, 0.55f);
        ring.sortingOrder = 3;
        return root;
    }

    // 끌고 있는 유닛과 합성할 수 있는 유닛은 테두리가 반짝인다
    public void SetMergeHint(bool on)
    {
        mergeHint = on;
        if (!on && gradeFrame != null)
        {
            gradeFrame.color = gradeColor;
            gradeFrame.transform.localScale = frameBaseScale;
        }
    }

    void LateUpdate()
    {
        if (rangeView != null && rangeView.activeSelf)
            rangeView.transform.position = new Vector3(transform.position.x, transform.position.y, 0f);

        if (mergeHint && gradeFrame != null)
        {
            float t = (Mathf.Sin(Time.unscaledTime * 10f) + 1f) / 2f;
            gradeFrame.color = Color.Lerp(gradeColor, Color.white, t);
            gradeFrame.transform.localScale = frameBaseScale * (1f + 0.15f * t);
        }
    }

    void Update()
    {
        cooldown -= Time.deltaTime;

        Enemy target = FindTarget();
        if (target == null) return;

        if (cooldown <= 0f)
        {
            Shoot(target);
            cooldown = 1f / fireRate;
        }
    }

    // 사거리 안에서 "가장 많이 전진한 적"을 고른다 (기지에 제일 가까운 적)
    Enemy FindTarget()
    {
        Enemy best = null;
        float rangeSqr = range * range;
        foreach (Enemy e in Enemy.All)
        {
            if ((e.transform.position - transform.position).sqrMagnitude > rangeSqr) continue;
            if (best == null || e.DistanceTravelled > best.DistanceTravelled) best = e;
        }
        return best;
    }

    void Shoot(Enemy target)
    {
        if (projectilePrefab == null) return;
        Projectile p = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        p.Init(target, new AttackInfo(this));
        SoundManager.Play(Sfx.Shoot);
    }

    // 유닛을 선택하면 Scene 창에 사거리 원이 보인다
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
