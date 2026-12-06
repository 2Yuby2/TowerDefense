using System.IO;
using UnityEditor;
using UnityEngine;

// 02_Sprites의 Units / Enemies / Tiles / Effects 폴더에 그림(PNG)을 넣으면
// 픽셀아트에 맞는 설정을 자동으로 해 준다.
//  - 흐려지지 않게 (Filter Mode: Point, 압축 없음)
//  - 그림 크기가 32x32든 64x64든 게임 안에서 같은 크기로 보이게 (Pixels Per Unit 자동 계산)
//      유닛/적/효과/기지: 그림 한 장 = 1칸 기준 크기 (게임이 유닛 크기에 맞춰 줄인다)
//      Grass(바닥): 그림 한 장 = 칸 1개,  Road(길): 그림 한 장 = 길 폭
// 처음 넣을 때만 설정한다. 그 뒤에 Inspector에서 직접 바꾼 값은 그대로 둔다.
public class PixelArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetImporter.importSettingsMissing) return;   // 이미 한 번 가져온 그림은 건드리지 않는다
        string dir = Path.GetDirectoryName(assetPath).Replace(Path.DirectorySeparatorChar, '/');
        bool isTile = dir == TowerDefenseSetup.TileArtDir;
        if (!isTile && dir != TowerDefenseSetup.UnitArtDir && dir != TowerDefenseSetup.EnemyArtDir
            && dir != TowerDefenseSetup.EffectArtDir) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        // 타일을 반복해서 깔려면 그림 모양 그대로(FullRect) 잘라야 한다
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        importer.SetTextureSettings(settings);

        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        string name = Path.GetFileNameWithoutExtension(assetPath);
        float worldSize = 1f;
        if (isTile && name == "Grass") worldSize = TowerDefenseSetup.CellSize;
        else if (isTile && name == "Road") worldSize = TowerDefenseSetup.RoadWidth;
        importer.spritePixelsPerUnit = Mathf.Max(1, Mathf.Max(width, height)) / worldSize;
    }
}
