using UnityEngine;

// 적이 지나가는 길. 이 오브젝트의 "자식 오브젝트"들이 순서대로 경유지가 된다.
// 맵을 바꾸고 싶으면 자식(P0, P1, ...)을 옮기거나 추가/삭제하면 된다.
// Loop를 켜면 마지막 경유지에서 다시 첫 경유지로 이어지는 고리 길이 된다 (적이 끝없이 돈다).
public class EnemyPath : MonoBehaviour
{
    public bool loop;

    public int Count => transform.childCount;

    // 길 조각 개수 (고리면 마지막 → 처음 조각이 하나 더 있다)
    public int SegmentCount => loop ? Count : Count - 1;

    public Vector3 GetPoint(int index)
    {
        return transform.GetChild(index).position;
    }

    // i번째 길 조각의 시작점과 끝점
    public void GetSegment(int i, out Vector3 a, out Vector3 b)
    {
        a = GetPoint(i);
        b = GetPoint((i + 1) % Count);
    }

    // Scene 창에서 길을 선으로 보여준다 (게임 화면에는 안 보임)
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < Count; i++) Gizmos.DrawWireSphere(GetPoint(i), 0.15f);
        for (int i = 0; i < SegmentCount; i++)
        {
            GetSegment(i, out Vector3 a, out Vector3 b);
            Gizmos.DrawLine(a, b);
        }
    }
}
