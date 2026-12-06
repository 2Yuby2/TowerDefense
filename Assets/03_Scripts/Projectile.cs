using System.Collections.Generic;
using UnityEngine;

// 타워가 쏘는 총알. 목표 적을 따라가서 맞으면 타워의 공격 방식대로 데미지를 준다.
public class Projectile : MonoBehaviour
{
    public float speed = 8f;

    Enemy target;
    AttackInfo attack;
    Vector3 lastTargetPos;

    public void Init(Enemy enemy, AttackInfo info)
    {
        target = enemy;
        attack = info;
        lastTargetPos = enemy.transform.position;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = info.color;
    }

    void Update()
    {
        // 목표가 이미 죽었으면 마지막 위치까지만 날아가고 사라진다
        if (target != null) lastTargetPos = target.transform.position;

        transform.position = Vector3.MoveTowards(transform.position, lastTargetPos, speed * Time.deltaTime);

        if (transform.position == lastTargetPos)
        {
            attack.Hit(target, lastTargetPos);
            Destroy(gameObject);
        }
    }
}

// 총알이 들고 가는 공격 정보. 쏜 타워가 그 사이에 팔려도 공격은 그대로 들어간다.
public struct AttackInfo
{
    public AttackType type;
    public float damage;
    public Color color;
    public float splashRadius;
    public float slowAmount, slowDuration;
    public int chainCount;
    public float chainRange, chainFalloff;

    public AttackInfo(Tower t)
    {
        type = t.attackType;
        damage = t.damage;
        color = t.projectileColor;
        splashRadius = t.splashRadius;
        slowAmount = t.slowAmount;
        slowDuration = t.slowDuration;
        chainCount = t.chainCount;
        chainRange = t.chainRange;
        chainFalloff = t.chainFalloff;
    }

    // 맞은 자리(pos)에 공격을 적용한다. target은 이미 죽었으면 null일 수 있다.
    public void Hit(Enemy target, Vector3 pos)
    {
        switch (type)
        {
            case AttackType.Splash:
                Effects.Ring(pos, splashRadius, color);
                SoundManager.Play(Sfx.Boom);
                float rSqr = splashRadius * splashRadius;
                // 맞으면서 죽는 적이 목록에서 빠지므로 복사본으로 돈다
                foreach (Enemy e in new List<Enemy>(Enemy.All))
                    if (e != null && (e.transform.position - pos).sqrMagnitude <= rSqr)
                        e.TakeDamage(damage);
                break;

            case AttackType.Slow:
                if (target == null) return;
                target.ApplySlow(slowAmount, slowDuration);
                target.TakeDamage(damage);
                Effects.Burst(pos, color, 5, 1.5f, 0.1f);
                SoundManager.Play(Sfx.Freeze);
                break;

            case AttackType.Chain:
                if (target == null) return;
                Chain(target);
                SoundManager.Play(Sfx.Zap);
                break;

            default:
                if (target == null) return;
                target.TakeDamage(damage);
                break;
        }
    }

    // 맞은 적에서 아직 안 맞은 가장 가까운 적으로 번개가 튄다
    void Chain(Enemy first)
    {
        var hit = new HashSet<Enemy>();
        Enemy current = first;
        Vector3 from = first.transform.position;
        float dmg = damage;

        for (int i = 0; i <= chainCount && current != null; i++)
        {
            Vector3 at = current.transform.position;
            if (i > 0) Effects.Line(from, at, color);
            hit.Add(current);
            current.TakeDamage(dmg);
            from = at;
            dmg *= chainFalloff;
            current = Nearest(at, hit);
        }
    }

    Enemy Nearest(Vector3 pos, HashSet<Enemy> exclude)
    {
        Enemy best = null;
        float bestSqr = chainRange * chainRange;
        foreach (Enemy e in Enemy.All)
        {
            if (exclude.Contains(e) || e.Hp <= 0f) continue;   // 이번 프레임에 이미 죽은 적은 건너뜀
            float d = (e.transform.position - pos).sqrMagnitude;
            if (d <= bestSqr) { best = e; bestSqr = d; }
        }
        return best;
    }
}
