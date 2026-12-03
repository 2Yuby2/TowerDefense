using UnityEngine;

// 적이 지나가는 길. 이 오브젝트의 "자식 오브젝트"들이 순서대로 경유지가 된다.
// 맵을 바꾸고 싶으면 자식(P0, P1, ...)을 옮기거나 추가/삭제하면 된다.
public class EnemyPath : MonoBehaviour
{
    public int Count => transform.childCount;

    public Vector3 GetPoint(int index)
    {
        return transform.GetChild(index).position;
    }

    // Scene 창에서 길을 선으로 보여준다 (게임 화면에는 안 보임)
    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        for (int i = 0; i < transform.childCount; i++)
        {
            Gizmos.DrawWireSphere(GetPoint(i), 0.15f);
            if (i > 0) Gizmos.DrawLine(GetPoint(i - 1), GetPoint(i));
        }
    }
}
