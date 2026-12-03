using UnityEngine;

// 타워가 쏘는 총알. 목표 적을 따라가서 맞으면 데미지를 준다.
public class Projectile : MonoBehaviour
{
    public float speed = 8f;

    Enemy target;
    float damage;
    Vector3 lastTargetPos;

    public void Init(Enemy enemy, float dmg)
    {
        target = enemy;
        damage = dmg;
        lastTargetPos = enemy.transform.position;
    }

    void Update()
    {
        // 목표가 이미 죽었으면 마지막 위치까지만 날아가고 사라진다
        if (target != null) lastTargetPos = target.transform.position;

        transform.position = Vector3.MoveTowards(transform.position, lastTargetPos, speed * Time.deltaTime);

        if (transform.position == lastTargetPos)
        {
            if (target != null) target.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}
