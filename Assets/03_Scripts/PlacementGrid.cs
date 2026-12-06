using UnityEngine;

// 게임이 시작되면 맵을 바둑판 칸으로 나눠서, 길과 겹치지 않는 칸마다 유닛 자리(BuildSpot)를 만든다.
// 길(EnemyPath)을 바꾸면 칸도 자동으로 맞춰진다.
//
// 이 오브젝트의 위치가 판 한가운데. 길(EnemyPath)도 칸 좌표에 맞춰 놓여 있어야 칸과 딱 맞는다
// (샘플 씬 만들기가 길을 칸 한가운데로 지나가게 만들어 준다).
//
// 크기 조절:
//   Unit Scale : 칸 크기 대비 유닛 크기. 0.75 = 칸의 75%. (Inspector에서, Play 중에 바꿔도 바로 보임)
//   Spot Fill  : 칸 그림이 칸을 얼마나 채우는지. 1이면 칸끼리 틈 없이 붙는다.
//   Cell Size, Columns, Rows : 칸 크기와 개수. 길도 같이 옮겨야 하므로
//              TowerDefenseSetup.cs 맨 위의 값을 바꾸고 "샘플 씬 다시 만들기"로 바꾼다.
public class PlacementGrid : MonoBehaviour
{
    public static PlacementGrid Instance { get; private set; }

    public EnemyPath path;
    public System.Collections.Generic.List<EnemyPath> extraPaths = new System.Collections.Generic.List<EnemyPath>();   // 입구가 여러 개일 때
    public System.Collections.Generic.List<Vector2Int> blockedCells = new System.Collections.Generic.List<Vector2Int>(); // 바위 등 유닛을 못 놓는 칸
    public BuildSpot spotPrefab;

    [Header("크기")]
    [Min(0.3f)] public float cellSize = 1.25f;
    [Range(0.2f, 1.2f)] public float unitScale = 0.75f;
    [Range(0.5f, 1f)] public float spotFill = 0.92f;

    [Header("판 크기 (칸 개수)")]
    [Min(1)] public int columns = 15;
    [Min(1)] public int rows = 7;

    [Header("길")]
    public float roadHalfWidth = 0.4f;   // 길 그림 폭의 절반. 이것과 겹치는 칸은 안 만든다
    [Tooltip("고리 길(Loop)일 때 고리 안쪽에만 칸을 만든다")]
    public bool insideLoopOnly;

    public float UnitWorldSize => cellSize * unitScale;

    void Awake()
    {
        Instance = this;
        for (int x = 0; x < columns; x++)
        for (int y = 0; y < rows; y++)
        {
            Vector3 center = CellToWorld(x, y);
            if (blockedCells.Contains(new Vector2Int(x, y)) || !CanBuildAt(center)) continue;

            BuildSpot spot = Instantiate(spotPrefab, center, Quaternion.identity, transform);
            spot.name = $"Cell_{x}_{y}";
            spot.transform.localScale = new Vector3(cellSize * spotFill, cellSize * spotFill, 1f);
            spot.RoadDistance = DistanceToRoad(center);
            spot.NearRoad = RoadGap(center) <= cellSize;   // 길 바로 옆 줄
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Play 중에 Inspector에서 Unit Scale을 바꾸면 놓여 있는 유닛 크기도 바로 바뀐다
    void OnValidate()
    {
        if (!Application.isPlaying || Instance != this) return;
        foreach (BuildSpot s in BuildSpot.All)
            if (s.CurrentTower != null) s.CurrentTower.SetSize(UnitWorldSize);
    }

    // 칸 좌표(왼쪽 아래 칸 = 0,0) → 월드 위치. 판 밖(-1 등)도 계산할 수 있다 (길 입구/출구용)
    public Vector3 CellToWorld(float x, float y)
    {
        return CellToWorld(transform.position, columns, rows, cellSize, x, y);
    }

    public static Vector3 CellToWorld(Vector3 center, int columns, int rows, float cellSize, float x, float y)
    {
        return center + new Vector3((x - (columns - 1) / 2f) * cellSize, (y - (rows - 1) / 2f) * cellSize, 0f);
    }

    // 이 칸에 유닛 자리를 만들 수 있는지
    bool CanBuildAt(Vector3 center)
    {
        if (OverlapsRoad(center)) return false;
        if (insideLoopOnly && path.loop && !InsideLoop(center)) return false;
        return true;
    }

    // 점이 고리 길로 둘러싸인 안쪽인지 (다각형 안/밖 판정: 오른쪽으로 선을 그어 길과 몇 번 만나는지 센다)
    bool InsideLoop(Vector3 p)
    {
        bool inside = false;
        for (int i = 0; i < path.SegmentCount; i++)
        {
            path.GetSegment(i, out Vector3 a, out Vector3 b);
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                inside = !inside;
        }
        return inside;
    }

    // 칸(네모)이 길과 겹치는지
    bool OverlapsRoad(Vector3 center)
    {
        return RoadGap(center) < 0f;
    }

    // 칸 가장자리와 길 가장자리 사이의 틈 (음수면 겹침)
    // 네모 칸이라 가로/세로 중 더 먼 쪽 거리(체비쇼프 거리)로 잰다
    // 첫 번째 길 + 추가 입구 길
    System.Collections.Generic.IEnumerable<EnemyPath> AllPaths()
    {
        if (path != null) yield return path;
        foreach (EnemyPath p in extraPaths) if (p != null) yield return p;
    }

    float RoadGap(Vector3 center)
    {
        float best = float.MaxValue;
        foreach (EnemyPath path in AllPaths())
        for (int i = 0; i < path.SegmentCount; i++)
        {
            path.GetSegment(i, out Vector3 a, out Vector3 b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 0.05f));
            for (int k = 0; k <= steps; k++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)k / steps);
                float d = Mathf.Max(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y));
                if (d < best) best = d;
            }
        }
        return best - roadHalfWidth - cellSize * spotFill / 2f;
    }

    // 이 위치에서 가장 가까운 길 중심선까지의 거리
    float DistanceToRoad(Vector3 p)
    {
        float best = float.MaxValue;
        foreach (EnemyPath path in AllPaths())
        for (int i = 0; i < path.SegmentCount; i++)
        {
            path.GetSegment(i, out Vector3 a, out Vector3 b);
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            best = Mathf.Min(best, Vector3.Distance(p, a + ab * t));
        }
        return best;
    }

    // Scene 창에서 칸이 생길 자리를 미리 보여준다 (Play 안 해도 보임)
    void OnDrawGizmos()
    {
        if (path == null || path.Count < 2) return;
        for (int x = 0; x < columns; x++)
        for (int y = 0; y < rows; y++)
        {
            Vector3 c = CellToWorld(x, y);
            bool ok = !blockedCells.Contains(new Vector2Int(x, y)) && CanBuildAt(c);
            Gizmos.color = ok ? new Color(1f, 1f, 1f, 0.3f) : new Color(1f, 0f, 0f, 0.3f);
            Gizmos.DrawWireCube(c, Vector3.one * cellSize * spotFill);
        }
    }
}
