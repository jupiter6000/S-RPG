using UnityEngine;

// Simple shapes generated once at runtime, for placeholder indicators that
// need no art (e.g. the enemy morale dot, Phase 1.5 5.4.1).
public static class ProceduralSprites
{
    private static Sprite circle;
    private static readonly System.Collections.Generic.Dictionary<string, Sprite> frames = new();

    // Rectangular outline with a vertical color gradient (top -> bottom), at an
    // exact pixel size so the gradient is not stretched. Cached per size and colors.
    // Used for the selected Unit Card outline (Unit Card Overhaul Addendum).
    public static Sprite GradientFrame(int width, int height, int thickness, Color top, Color bottom)
    {
        width = Mathf.Max(4, width);
        height = Mathf.Max(4, height);
        thickness = Mathf.Clamp(thickness, 1, Mathf.Min(width, height) / 2);

        string key = $"{width}x{height}x{thickness}:{top}:{bottom}";
        if (frames.TryGetValue(key, out Sprite cached) && cached != null)
            return cached;

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "ProceduralGradientFrame",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            // Texture rows go bottom -> top.
            Color rowColor = Color.Lerp(bottom, top, (float)y / (height - 1));
            Color32 row = rowColor;

            for (int x = 0; x < width; x++)
            {
                bool border = x < thickness || y < thickness || x >= width - thickness || y >= height - thickness;
                pixels[y * width + x] = border ? row : new Color32(0, 0, 0, 0);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = "ProceduralGradientFrame";
        sprite.hideFlags = HideFlags.DontSave;
        frames[key] = sprite;
        return sprite;
    }
    private static Sprite ellipseRing;
    private static Sprite ellipseFill;

    // Soft-edged 2:1 ellipse outline / filled ellipse, 1.5 x 0.75 world units
    // (one tile) at scale 1. Used for the Player / Enemy marker under units.
    public static Sprite EllipseRing => ellipseRing != null ? ellipseRing : ellipseRing = CreateEllipse(true);
    public static Sprite EllipseFill => ellipseFill != null ? ellipseFill : ellipseFill = CreateEllipse(false);

    private static Sprite CreateEllipse(bool ringOnly)
    {
        const int width = 192;
        const int height = 96;
        const float ringWidth = 0.09f; // of the radius

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = ringOnly ? "ProceduralEllipseRing" : "ProceduralEllipseFill",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.DontSave
        };

        Color32[] pixels = new Color32[width * height];
        float feather = 1.5f / height; // about 1.5 px of soft edge

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (x + 0.5f) / width * 2f - 1f;
                float v = (y + 0.5f) / height * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v); // 1 = the ellipse edge

                float outer = Mathf.Clamp01((1f - r) / feather);
                float alpha = outer;

                if (ringOnly)
                    alpha *= Mathf.Clamp01((r - (1f - ringWidth)) / feather);

                pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 128f);
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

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
