using System.Collections.Generic;
using UnityEngine;

// 유닛이 놓일 수 있는 자리. 뽑기를 하면 빈 자리 중 하나에 유닛이 놓인다.
[RequireComponent(typeof(BoxCollider2D))]
public class BuildSpot : MonoBehaviour
{
    // 씬에 있는 모든 자리 목록 (뽑기할 때 빈 자리를 찾는 데 사용)
    public static readonly List<BuildSpot> All = new List<BuildSpot>();

    public Tower CurrentTower { get; private set; }
    public bool IsEmpty => CurrentTower == null;
    public float RoadDistance { get; set; }   // 길까지의 거리 (PlacementGrid가 채워 줌)

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public void Place(Tower unitPrefab, int grade, Color gradeColor)
    {
        Clear();
        CurrentTower = Instantiate(unitPrefab, transform.position, Quaternion.identity);
        CurrentTower.Setup(unitPrefab, grade, gradeColor);
    }

    // 이 자리의 유닛을 다른 빈 자리로 옮긴다
    public void MoveTowerTo(BuildSpot target)
    {
        if (IsEmpty || !target.IsEmpty) return;
        target.CurrentTower = CurrentTower;
        target.CurrentTower.transform.position = target.transform.position;
        CurrentTower = null;
    }

    public void Clear()
    {
        if (CurrentTower != null) Destroy(CurrentTower.gameObject);
        CurrentTower = null;
    }
}
