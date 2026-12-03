using UnityEngine;

// 게임이 시작되면 맵을 바둑판 칸으로 나눠서, 길이 아닌 칸마다 유닛 자리(BuildSpot)를 만든다.
// 길(EnemyPath)을 바꾸면 칸도 자동으로 맞춰진다.
public class PlacementGrid : MonoBehaviour
{
    public EnemyPath path;
    public BuildSpot spotPrefab;

    public Vector2Int min = new Vector2Int(-9, -4);   // 칸을 만들 범위 (왼쪽 아래 칸 좌표)
    public Vector2Int max = new Vector2Int(9, 4);     // 칸을 만들 범위 (오른쪽 위 칸 좌표)
    public float cellSize = 1f;
    public float roadBlockDistance = 0.5f;            // 길 중심선에서 이 거리보다 가까운 칸은 막힘

    void Awake()
    {
        for (int x = min.x; x <= max.x; x++)
        for (int y = min.y; y <= max.y; y++)
        {
            Vector3 center = CellCenter(x, y);
            float roadDistance = DistanceToRoad(center);
            if (roadDistance < roadBlockDistance) continue;

            BuildSpot spot = Instantiate(spotPrefab, center, Quaternion.identity, transform);
            spot.name = $"Cell_{x}_{y}";
            spot.RoadDistance = roadDistance;
        }
    }

    Vector3 CellCenter(int x, int y)
    {
        return transform.position + new Vector3(x * cellSize, y * cellSize, 0f);
    }

    // 이 위치에서 가장 가까운 길까지의 거리
    float DistanceToRoad(Vector3 p)
    {
        float best = float.MaxValue;
        for (int i = 1; i < path.Count; i++)
        {
            Vector3 a = path.GetPoint(i - 1);
            Vector3 b = path.GetPoint(i);
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            best = Mathf.Min(best, Vector3.Distance(p, a + ab * t));
        }
        return best;
    }

    // Scene 창에서 칸이 생길 자리를 미리 보여준다 (Play 안 해도 보임)
    void OnDrawGizmos()
    {
        if (path == null) return;
        for (int x = min.x; x <= max.x; x++)
        for (int y = min.y; y <= max.y; y++)
        {
            Vector3 c = CellCenter(x, y);
            Gizmos.color = DistanceToRoad(c) < roadBlockDistance ? new Color(1f, 0f, 0f, 0.3f) : new Color(1f, 1f, 1f, 0.3f);
            Gizmos.DrawWireCube(c, Vector3.one * cellSize * 0.9f);
        }
    }
}
