using UnityEngine;

// 사거리 안의 적을 자동으로 쏘는 유닛(타워).
public class Tower : MonoBehaviour
{
    public string towerName = "기본 타워";
    public float range = 2.5f;        // 사거리
    public float fireRate = 1f;       // 1초에 몇 발
    public float damage = 3f;
    public Projectile projectilePrefab;
    public SpriteRenderer gradeFrame; // 등급 색을 보여주는 테두리 (자식 오브젝트)

    public Tower SourcePrefab { get; private set; }   // 어떤 프리팹에서 나왔는지 (합성할 때 "같은 유닛"인지 비교)
    public int Grade { get; private set; }

    float cooldown;
    Vector3 baseScale;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    public void Setup(Tower prefab, int grade, Color gradeColor)
    {
        SourcePrefab = prefab;
        Grade = grade;
        if (gradeFrame != null) gradeFrame.color = gradeColor;
    }

    // 선택되면 살짝 커진다
    public void SetSelected(bool selected)
    {
        transform.localScale = selected ? baseScale * 1.2f : baseScale;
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
        p.Init(target, damage);
    }

    // 유닛을 선택하면 Scene 창에 사거리 원이 보인다
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, range);
    }
}
