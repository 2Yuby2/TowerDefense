using System;
using System.Collections.Generic;
using UnityEngine;

// 길을 따라 이동하는 적. 끝까지 가면 목숨을 깎고, 죽으면 골드를 준다.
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

    public float Hp { get; private set; }
    public float DistanceTravelled { get; private set; }   // 많이 간 적일수록 큼
    public bool IsSlowed => slowUntil > Time.time;
    public Action<Enemy> onRemoved;                          // 사라질 때 알림 (WaveSpawner가 사용)

    const float MinDamageRatio = 0.2f;
    static readonly Color SlowTint = new Color(0.45f, 0.8f, 1f);

    EnemyPath path;
    int nextIndex;
    bool removed;

    SpriteRenderer sr;
    Color baseColor;
    float flash;         // 맞으면 1 → 0으로 줄어드는 하얀 번쩍임
    float slowAmount;    // 0.4 = 40% 느려짐
    float slowUntil;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    public void Init(EnemyPath enemyPath)
    {
        path = enemyPath;
        Hp = maxHp;
        transform.position = path.GetPoint(0);
        nextIndex = 1;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        UpdateLook();
        if (path == null || removed) return;

        float currentSpeed = speed * (IsSlowed ? 1f - slowAmount : 1f);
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

    // 맞으면 하얗게 번쩍, 둔화 중이면 파랗게
    void UpdateLook()
    {
        if (sr == null) return;
        flash = Mathf.Max(0f, flash - Time.deltaTime * 10f);
        Color c = IsSlowed ? Color.Lerp(baseColor, SlowTint, 0.6f) : baseColor;
        // 원래 색이 흰색(직접 그린 그림)이면 하얗게 번쩍여도 티가 안 나서 붉게 번쩍인다
        Color flashColor = baseColor.grayscale > 0.9f ? new Color(1f, 0.35f, 0.35f) : Color.white;
        sr.color = Color.Lerp(c, flashColor, flash);
    }

    // 방어력을 뺀 실제 데미지를 돌려준다
    public float DamageAfterArmor(float damage)
    {
        return Mathf.Max(damage - armor, damage * MinDamageRatio);
    }

    public void TakeDamage(float damage)
    {
        if (removed) return;
        float dealt = DamageAfterArmor(damage);
        Hp -= dealt;
        flash = 1f;

        string text = dealt >= 10f ? dealt.ToString("0") : dealt.ToString("0.#");
        Effects.FloatText(transform.position, text, armor > 0f && dealt < damage ? new Color(0.75f, 0.75f, 0.75f) : Color.white,
                          isBoss ? 26 : 20);

        if (Hp <= 0) Die();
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
