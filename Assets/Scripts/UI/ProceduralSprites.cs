using UnityEngine;

// Simple shapes generated once at runtime, for placeholder indicators that
// need no art (e.g. the enemy morale dot, Phase 1.5 5.4.1).
public static class ProceduralSprites
{
    private static Sprite circle;
    private static Sprite white;

    // Plain white square, e.g. for Filled bar images (they need a sprite to fill).
    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
                {
                    name = "ProceduralWhite",
                    hideFlags = HideFlags.DontSave
                };
                Color32[] pixels = new Color32[16];
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i] = new Color32(255, 255, 255, 255);
                texture.SetPixels32(pixels);
                texture.Apply(false, true);

                white = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
                white.name = "ProceduralWhite";
                white.hideFlags = HideFlags.DontSave;
            }

            return white;
        }
    }

    // White anti-aliased circle; tint it with Image.color.
    public static Sprite Circle
    {
        get
        {
            if (circle == null)
                circle = CreateCircle(64);

            return circle;
        }
    }

    private static Sprite CreateCircle(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "ProceduralCircle",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        float radius = size * 0.5f;
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                // One pixel of soft edge.
                float alpha = Mathf.Clamp01(radius - distance);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        sprite.name = "ProceduralCircle";
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }
}
