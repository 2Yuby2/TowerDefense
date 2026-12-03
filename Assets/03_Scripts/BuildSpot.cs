using UnityEngine;

// 타워를 지을 수 있는 자리. 클릭하면 TowerBuilder가 여기에 타워를 짓는다.
[RequireComponent(typeof(BoxCollider2D))]
public class BuildSpot : MonoBehaviour
{
    public Tower CurrentTower { get; private set; }
    public bool IsEmpty => CurrentTower == null;

    public bool TryBuild(Tower towerPrefab)
    {
        if (!IsEmpty) return false;
        if (!GameManager.Instance.TrySpendGold(towerPrefab.cost))
        {
            Debug.Log("골드가 부족해요");
            return false;
        }
        CurrentTower = Instantiate(towerPrefab, transform.position, Quaternion.identity);
        return true;
    }
}
