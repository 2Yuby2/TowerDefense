using UnityEngine;

// 코드로 만드는 기본 도형 스프라이트 (사거리 원, 이펙트용). 이미지 파일이 필요 없다.
// 스프라이트 크기는 모두 1칸(월드 1) = 지름 1.
public static class Shapes
{
    const int Size = 256;

    static Sprite circle, ring, square;

    public static Sprite Circle => circle != null ? circle : circle = Make(false);
    public static Sprite Ring => ring != null ? ring : ring = Make(true);

    public static Sprite Square
    {
        get
        {
            if (square != null) return square;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
            return square;
        }
    }

    // 원(채움) 또는 고리(테두리만). 가장자리를 부드럽게 깎는다.
    static Sprite Make(bool isRing)
    {
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[Size * Size];
        float r = Size / 2f;
        const float thickness = 4f;   // 고리 두께 (픽셀)
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float d = new Vector2(x + 0.5f - r, y + 0.5f - r).magnitude;
            float a = Mathf.Clamp01(r - d);   // 바깥 가장자리
            if (isRing) a *= Mathf.Clamp01(d - (r - thickness));   // 안쪽 비우기
            px[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255));
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }
}
