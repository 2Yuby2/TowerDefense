using System;
using System.Collections.Generic;
using UnityEngine;

// 길을 따라 이동하는 적. 끝까지 가면 목숨을 깎고, 죽으면 골드를 준다.
public class Enemy : MonoBehaviour
{
    // 지금 살아있는 모든 적 목록 (타워가 목표를 찾을 때 사용)
    public static readonly List<Enemy> All = new List<Enemy>();

    public float maxHp = 10f;
    public float speed = 2f;
    public int goldReward = 5;      // 죽였을 때 받는 골드
    public int damageToBase = 1;    // 끝까지 갔을 때 깎이는 목숨

    public float Hp { get; private set; }
    public float DistanceTravelled { get; private set; }   // 많이 간 적일수록 큼
    public Action<Enemy> onRemoved;                          // 사라질 때 알림 (WaveSpawner가 사용)

    EnemyPath path;
    int nextIndex;
    bool removed;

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
        if (path == null || removed) return;

        Vector3 target = path.GetPoint(nextIndex);
        Vector3 before = transform.position;
        transform.position = Vector3.MoveTowards(before, target, speed * Time.deltaTime);
        DistanceTravelled += Vector3.Distance(before, transform.position);

        if (transform.position == target)
        {
            nextIndex++;
            if (nextIndex >= path.Count) ReachEnd();
        }
    }

    public void TakeDamage(float damage)
    {
        if (removed) return;
        Hp -= damage;
        if (Hp <= 0) Die();
    }

    void Die()
    {
        GameManager.Instance.AddGold(goldReward);
        Remove();
    }

    void ReachEnd()
    {
        GameManager.Instance.LoseLife(damageToBase);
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
