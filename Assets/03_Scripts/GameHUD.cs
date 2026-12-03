using UnityEngine;

// 화면 위/아래에 골드, 목숨, 웨이브, 버튼을 그리는 임시 UI.
// (OnGUI는 빠르게 틀을 잡기 위한 방식이고, 나중에 예쁜 UI로 바꾸면 된다)
public class GameHUD : MonoBehaviour
{
    const float TopHeight = 50f;
    const float BottomHeight = 60f;

    // 마우스가 UI 영역 위에 있는지 (타워 건설 클릭과 겹치지 않게)
    public static bool IsOverHUD(Vector2 screenPos)
    {
        float yFromTop = Screen.height - screenPos.y;
        return yFromTop < TopHeight || yFromTop > Screen.height - BottomHeight;
    }

    void OnGUI()
    {
        GameManager gm = GameManager.Instance;
        WaveSpawner spawner = WaveSpawner.Instance;
        TowerBuilder builder = TowerBuilder.Instance;
        if (gm == null || spawner == null || builder == null) return;

        GUI.skin.label.fontSize = 20;
        GUI.skin.button.fontSize = 18;
        GUI.skin.box.fontSize = 28;

        // ── 위쪽: 상태 표시 ──
        GUI.Box(new Rect(0, 0, Screen.width, TopHeight), "");
        GUI.Label(new Rect(15, 12, 900, 30),
            $"{gm.stage.stageName}    골드: {gm.Gold}    목숨: {gm.Lives}    웨이브: {spawner.CurrentWave} / {spawner.TotalWaves}");

        GUI.enabled = spawner.CanStartNextWave;
        string waveText = spawner.IsWaveRunning ? "웨이브 진행 중..." : "다음 웨이브 시작";
        if (GUI.Button(new Rect(Screen.width - 210, 8, 200, 34), waveText))
            spawner.StartNextWave();
        GUI.enabled = true;

        // ── 아래쪽: 타워 선택 버튼 ──
        GUI.Box(new Rect(0, Screen.height - BottomHeight, Screen.width, BottomHeight), "");
        for (int i = 0; i < builder.towerPrefabs.Length; i++)
        {
            Tower t = builder.towerPrefabs[i];
            string label = (i == builder.selectedIndex ? "▶ " : "") + $"{t.towerName} ({t.cost}G)";
            if (GUI.Button(new Rect(10 + i * 210, Screen.height - BottomHeight + 10, 200, 40), label))
                builder.selectedIndex = i;
        }

        // ── 승리 / 패배 창 ──
        if (gm.IsOver)
        {
            string msg = gm.State == GameState.Win ? "승리!" : "패배...";
            Rect box = new Rect(Screen.width / 2f - 150, Screen.height / 2f - 90, 300, 180);
            GUI.Box(box, msg);
            if (GUI.Button(new Rect(box.x + 50, box.y + 110, 200, 45), "다시 하기"))
                gm.Restart();
        }
    }
}
