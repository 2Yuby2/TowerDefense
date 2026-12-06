using System.Collections.Generic;
using UnityEngine;

// 유닛이 놓일 수 있는 자리. 뽑기를 하면 빈 자리 중 하나에 유닛이 놓이고, 드래그로 옮길 수 있다.
[RequireComponent(typeof(BoxCollider2D))]
public class BuildSpot : MonoBehaviour
{
    // 씬에 있는 모든 자리 목록 (뽑기할 때 빈 자리를 찾는 데 사용)
    public static readonly List<BuildSpot> All = new List<BuildSpot>();

    public Tower CurrentTower { get; private set; }
    public bool IsEmpty => CurrentTower == null;
    public float RoadDistance { get; set; }   // 길까지의 거리 (PlacementGrid가 채워 줌)
    public bool NearRoad { get; set; }        // 길 바로 옆 줄인지 (뽑은 유닛이 먼저 놓이는 곳)

    public float highlightAlpha = 0.35f;   // 드래그 중 놓을 칸의 밝기

    // 칸은 평소엔 안 보이고, 유닛을 누르고 있을 때만 보인다
    public static bool GridVisible { get; private set; }

    SpriteRenderer sr;
    Color baseColor;
    bool highlighted;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    void OnEnable()
    {
        All.Add(this);
        RefreshLook();
    }

    void OnDisable() { All.Remove(this); }

    public static void SetGridVisible(bool visible)
    {
        GridVisible = visible;
        foreach (BuildSpot s in All)
        {
            if (!visible) s.highlighted = false;
            s.RefreshLook();
        }
    }

    // 드래그 중 마우스 아래 칸을 밝게
    public void SetHighlighted(bool on)
    {
        if (highlighted == on) return;
        highlighted = on;
        RefreshLook();
    }

    void RefreshLook()
    {
        if (sr == null) return;
        sr.enabled = GridVisible;
        Color c = baseColor;
        if (highlighted) c.a = highlightAlpha;
        sr.color = c;
    }

    public void Place(Tower unitPrefab, int grade, Color gradeColor)
    {
        Clear();
        CurrentTower = Instantiate(unitPrefab, transform.position, Quaternion.identity);
        CurrentTower.Setup(unitPrefab, grade, gradeColor);
        if (PlacementGrid.Instance != null) CurrentTower.SetSize(PlacementGrid.Instance.UnitWorldSize);
    }

    // 이 자리의 유닛을 다른 빈 자리로 옮긴다
    public void MoveTowerTo(BuildSpot target)
    {
        if (IsEmpty || !target.IsEmpty) return;
        target.CurrentTower = CurrentTower;
        target.CurrentTower.transform.position = target.transform.position;
        CurrentTower = null;
    }

    // 두 자리의 유닛을 서로 바꾼다
    public void SwapTowerWith(BuildSpot other)
    {
        Tower mine = CurrentTower;
        CurrentTower = other.CurrentTower;
        other.CurrentTower = mine;
        SnapTower();
        other.SnapTower();
    }

    // 유닛을 이 자리 한가운데로 되돌린다 (드래그하다 놓았을 때)
    public void SnapTower()
    {
        if (CurrentTower != null) CurrentTower.transform.position = transform.position;
    }

    public void Clear()
    {
        if (CurrentTower != null) Destroy(CurrentTower.gameObject);
        CurrentTower = null;
    }
}
