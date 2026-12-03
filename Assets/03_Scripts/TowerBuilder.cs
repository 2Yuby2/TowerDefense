using UnityEngine;
using UnityEngine.InputSystem;

// 마우스로 빈 건설 자리(BuildSpot)를 클릭하면, 선택된 타워를 짓는다.
public class TowerBuilder : MonoBehaviour
{
    public static TowerBuilder Instance { get; private set; }

    public Tower[] towerPrefabs;      // 지을 수 있는 타워 종류 (화면 아래 버튼으로 표시됨)
    public int selectedIndex = 0;

    public Tower Selected => towerPrefabs.Length > 0 ? towerPrefabs[selectedIndex] : null;

    Camera cam;

    void Awake()
    {
        Instance = this;
        cam = Camera.main;
    }

    void Update()
    {
        if (GameManager.Instance.IsOver) return;

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;

        Vector2 screenPos = mouse.position.ReadValue();
        if (GameHUD.IsOverHUD(screenPos)) return;   // UI 버튼 누른 건 무시

        Vector2 worldPos = cam.ScreenToWorldPoint(screenPos);
        Collider2D hit = Physics2D.OverlapPoint(worldPos);
        if (hit != null && hit.TryGetComponent(out BuildSpot spot) && Selected != null)
        {
            spot.TryBuild(Selected);
        }
    }
}
