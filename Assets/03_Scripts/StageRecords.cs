using UnityEngine;

// 스테이지별 기록(클리어 여부, 최고 웨이브)을 저장한다. 게임을 껐다 켜도 남는다.
public static class StageRecords
{
    static string ClearKey(string scene) => $"record.{scene}.cleared";
    static string WaveKey(string scene) => $"record.{scene}.bestWave";

    public static bool IsCleared(string scene) => PlayerPrefs.GetInt(ClearKey(scene), 0) == 1;
    public static int BestWave(string scene) => PlayerPrefs.GetInt(WaveKey(scene), 0);

    // 게임이 끝났을 때 부른다. 더 좋은 기록만 남긴다.
    public static void Save(string scene, int wave, bool cleared)
    {
        if (wave > BestWave(scene)) PlayerPrefs.SetInt(WaveKey(scene), wave);
        if (cleared) PlayerPrefs.SetInt(ClearKey(scene), 1);
        PlayerPrefs.Save();
    }

    public static void Clear(string scene)
    {
        PlayerPrefs.DeleteKey(ClearKey(scene));
        PlayerPrefs.DeleteKey(WaveKey(scene));
    }
}
