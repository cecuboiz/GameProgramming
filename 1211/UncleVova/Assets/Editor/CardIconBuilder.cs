using System.IO;
using UnityEditor;
using UnityEngine;

// Makes the level-up card pictures (#25): simple icons drawn in code (flame,
// snowflake, lightning, ...) and pictures of the 4 gun models rendered from 3D.
// Saved as sprites in Assets/Art/Icons and collected in Assets/Data/CardIcons.asset.
public static class CardIconBuilder
{
    const string IconDir = "Assets/Art/Icons";
    const string AssetPath = "Assets/Data/CardIcons.asset";
    const int Size = 128;

    public static CardIcons Build(WeaponRoster weapons)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(IconDir)) AssetDatabase.CreateFolder("Assets/Art", "Icons");

        var cards = (Upgrades.Card[])System.Enum.GetValues(typeof(Upgrades.Card));
        var sprites = new Sprite[cards.Length];
        foreach (Upgrades.Card card in cards)
        {
            Painter p = Draw(card, weapons);
            sprites[(int)card] = SaveSprite(p, card.ToString());
        }

        var asset = AssetDatabase.LoadAssetAtPath<CardIcons>(AssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<CardIcons>();
            AssetDatabase.CreateAsset(asset, AssetPath);
        }
        asset.icons = sprites;
        EditorUtility.SetDirty(asset);
        return asset;
    }

    // ------------------------------------------------------------------ the pictures

    static readonly Color Yellow = new Color(1f, 0.85f, 0.15f);
    static readonly Color White = new Color(1f, 1f, 1f, 0.9f);

    static Painter Draw(Upgrades.Card card, WeaponRoster weapons)
    {
        var p = new Painter(Size);
        switch (card)
        {
            case Upgrades.Card.FireBall:
                p.Disc(64, 48, 34, new Color(1f, 0.35f, 0.05f));
                p.Poly(new Color(1f, 0.35f, 0.05f), 30, 52, 98, 52, 84, 92, 74, 80, 64, 122, 52, 86, 40, 98);
                p.Disc(64, 42, 19, new Color(1f, 0.85f, 0.2f));
                p.Poly(new Color(1f, 0.85f, 0.2f), 46, 44, 82, 44, 72, 72, 64, 94, 56, 70);
                break;

            case Upgrades.Card.IceBall:
            {
                Color ice = new Color(0.6f, 0.9f, 1f);
                for (int a = 0; a < 6; a++)
                {
                    float ang = a * 60f * Mathf.Deg2Rad + Mathf.PI / 2f;
                    Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                    Vector2 end = new Vector2(64, 64) + dir * 50f;
                    p.Line(64, 64, end.x, end.y, 5f, ice);
                    Vector2 mid = new Vector2(64, 64) + dir * 32f;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float b = ang + side * 45f * Mathf.Deg2Rad;
                        Vector2 tip = mid + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * 15f;
                        p.Line(mid.x, mid.y, tip.x, tip.y, 3.5f, ice);
                    }
                }
                p.Disc(64, 64, 9, Color.white);
                break;
            }

            case Upgrades.Card.LightningBall:
                p.Poly(new Color(0.75f, 0.5f, 1f), 76, 124, 34, 62, 60, 62, 46, 4, 96, 74, 70, 74, 90, 124);
                p.Poly(new Color(1f, 0.95f, 0.6f), 72, 112, 46, 68, 66, 68, 58, 30, 84, 70, 64, 70, 78, 112);
                break;

            case Upgrades.Card.PoisonBall:
            {
                Color green = new Color(0.35f, 0.9f, 0.2f);
                p.Disc(60, 46, 32, green);
                p.Poly(green, 31, 56, 89, 56, 60, 116);
                p.Disc(48, 54, 8, new Color(1f, 1f, 1f, 0.55f));
                p.Disc(98, 96, 10, new Color(0.55f, 1f, 0.35f));
                p.Disc(106, 72, 6, new Color(0.55f, 1f, 0.35f));
                p.Disc(94, 118, 5, new Color(0.55f, 1f, 0.35f));
                break;
            }

            case Upgrades.Card.RapidFire:
                for (int i = 0; i < 3; i++) p.Disc(44 + 30 * i, 64, 13, Yellow);
                p.Line(6, 50, 24, 50, 4, White); p.Line(4, 64, 26, 64, 4, White); p.Line(6, 78, 24, 78, 4, White);
                break;

            case Upgrades.Card.MultiShot:
                p.Line(64, 14, 28, 96, 3, White); p.Line(64, 14, 64, 108, 3, White); p.Line(64, 14, 100, 96, 3, White);
                p.Disc(28, 96, 13, Yellow); p.Disc(64, 108, 13, Yellow); p.Disc(100, 96, 13, Yellow);
                break;

            case Upgrades.Card.HeavyBall:
                p.Ring(64, 100, 15, 6, new Color(0.55f, 0.55f, 0.6f));
                p.Disc(64, 56, 40, new Color(0.3f, 0.3f, 0.36f));
                p.Disc(50, 72, 10, new Color(0.65f, 0.65f, 0.72f));
                break;

            case Upgrades.Card.BigBall:
                p.Disc(74, 62, 42, Yellow);
                p.Disc(60, 78, 11, new Color(1f, 1f, 0.8f));
                p.Disc(18, 24, 11, Yellow);
                break;

            case Upgrades.Card.Bouncy:
                p.Line(8, 28, 38, 100, 4, White); p.Line(38, 100, 68, 28, 4, White); p.Line(68, 28, 98, 100, 4, White);
                p.Disc(104, 106, 14, Yellow);
                break;

            case Upgrades.Card.SwiftFeet:
            {
                Color c = new Color(0.4f, 1f, 0.5f);
                p.Poly(c, 14, 20, 40, 20, 74, 64, 40, 108, 14, 108, 48, 64);
                p.Poly(c, 54, 20, 80, 20, 114, 64, 80, 108, 54, 108, 88, 64);
                break;
            }

            case Upgrades.Card.FastBall:
                p.Line(8, 64, 80, 64, 7, new Color(1f, 1f, 1f, 0.75f));
                p.Line(22, 44, 72, 44, 4, new Color(1f, 1f, 1f, 0.5f));
                p.Line(22, 84, 72, 84, 4, new Color(1f, 1f, 1f, 0.5f));
                p.Disc(94, 64, 22, Yellow);
                break;

            case Upgrades.Card.ExtraHeart:
            {
                Color red = new Color(1f, 0.25f, 0.3f);
                p.Disc(42, 76, 26, red);
                p.Disc(86, 76, 26, red);
                p.Poly(red, 18, 70, 110, 70, 64, 14);
                p.Line(98, 108, 122, 108, 6, Color.white);
                p.Line(110, 96, 110, 120, 6, Color.white);
                break;
            }

            default:   // weapons: picture of the 3D model
            {
                int index = card - Upgrades.Card.WeaponPistol;
                WeaponRoster.Weapon w = weapons != null ? weapons.Get(index) : null;

                // Colored badge behind each gun, so the 4 guns are easy to tell apart.
                Color[] badge =
                {
                    new Color(1f, 0.78f, 0.2f),    // pistol: gold
                    new Color(0.3f, 0.6f, 1f),     // rifle: blue
                    new Color(1f, 0.35f, 0.25f),   // hand cannon: red
                    new Color(0.35f, 0.9f, 0.4f),  // scatter gun: green
                };
                Color b = badge[Mathf.Clamp(index, 0, badge.Length - 1)];
                p.Disc(64, 64, 56, new Color(b.r * 0.55f, b.g * 0.55f, b.b * 0.55f, 0.95f));
                p.Ring(64, 64, 54, 6, b);
                if (w == null || w.prefab == null || !p.DrawModel(w.prefab))
                    p.Poly(new Color(0.6f, 0.6f, 0.65f), 14, 70, 110, 70, 110, 88, 14, 88);   // fallback: plain gun shape
                break;
            }
        }
        p.Outline(4f, new Color(0.05f, 0.05f, 0.1f, 0.95f));
        return p;
    }

    static Sprite SaveSprite(Painter p, string name)
    {
        string path = IconDir + "/Icon_" + name + ".png";
        var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels(p.pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ------------------------------------------------------------------ tiny 2D painter

    class Painter
    {
        public readonly Color[] pixels;
        readonly int size;

        public Painter(int size)
        {
            this.size = size;
            pixels = new Color[size * size];
        }

        void Blend(int x, int y, Color c, float coverage)
        {
            if (x < 0 || y < 0 || x >= size || y >= size || coverage <= 0f) return;
            float a = c.a * Mathf.Clamp01(coverage);
            Color d = pixels[y * size + x];
            float outA = a + d.a * (1f - a);
            if (outA <= 0f) return;
            Color o = (c * a + d * d.a * (1f - a)) / outA;
            o.a = outA;
            pixels[y * size + x] = o;
        }

        public void Disc(float cx, float cy, float r, Color c)
        {
            for (int y = (int)(cy - r - 1); y <= cy + r + 1; y++)
                for (int x = (int)(cx - r - 1); x <= cx + r + 1; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    Blend(x, y, c, r - d + 0.5f);
                }
        }

        public void Ring(float cx, float cy, float r, float width, Color c)
        {
            for (int y = (int)(cy - r - width); y <= cy + r + width; y++)
                for (int x = (int)(cx - r - width); x <= cx + r + width; x++)
                {
                    float d = Mathf.Abs(Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)) - r);
                    Blend(x, y, c, width / 2f - d + 0.5f);
                }
        }

        // Thick line with round ends.
        public void Line(float x0, float y0, float x1, float y1, float width, Color c)
        {
            Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1);
            float r = width / 2f;
            int minX = (int)(Mathf.Min(x0, x1) - r - 1), maxX = (int)(Mathf.Max(x0, x1) + r + 1);
            int minY = (int)(Mathf.Min(y0, y1) - r - 1), maxY = (int)(Mathf.Max(y0, y1) + r + 1);
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 pt = new Vector2(x + 0.5f, y + 0.5f);
                    Vector2 ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(pt - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                    float d = Vector2.Distance(pt, a + ab * t);
                    Blend(x, y, c, r - d + 0.5f);
                }
        }

        // Filled polygon (x, y pairs), 4x4 supersampled for smooth edges.
        public void Poly(Color c, params float[] xy)
        {
            int n = xy.Length / 2;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                minX = Mathf.Min(minX, xy[2 * i]); maxX = Mathf.Max(maxX, xy[2 * i]);
                minY = Mathf.Min(minY, xy[2 * i + 1]); maxY = Mathf.Max(maxY, xy[2 * i + 1]);
            }
            for (int y = (int)minY - 1; y <= maxY + 1; y++)
                for (int x = (int)minX - 1; x <= maxX + 1; x++)
                {
                    int inside = 0;
                    for (int sy = 0; sy < 4; sy++)
                        for (int sx = 0; sx < 4; sx++)
                            if (Inside(xy, n, x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f)) inside++;
                    Blend(x, y, c, inside / 16f);
                }
        }

        static bool Inside(float[] xy, int n, float px, float py)
        {
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = xy[2 * i], yi = xy[2 * i + 1], xj = xy[2 * j], yj = xy[2 * j + 1];
                if ((yi > py) != (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        // Dark border around everything drawn so far (readable on any card color).
        public void Outline(float radius, Color c)
        {
            var under = new Color[pixels.Length];
            int r = Mathf.CeilToInt(radius);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float best = 0f;
                    for (int dy = -r; dy <= r && best < 1f; dy++)
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int sx = x + dx, sy = y + dy;
                            if (sx < 0 || sy < 0 || sx >= size || sy >= size) continue;
                            float a = pixels[sy * size + sx].a;
                            if (a <= best) continue;
                            float fall = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                            best = Mathf.Max(best, a * fall);
                        }
                    under[y * size + x] = new Color(c.r, c.g, c.b, c.a * best);
                }

            for (int i = 0; i < pixels.Length; i++)
            {
                Color top = pixels[i], bottom = under[i];
                float outA = top.a + bottom.a * (1f - top.a);
                if (outA <= 0f) { pixels[i] = Color.clear; continue; }
                Color o = (top * top.a + bottom * bottom.a * (1f - top.a)) / outA;
                o.a = outA;
                pixels[i] = o;
            }
        }

        // Renders a 3D prefab (e.g. a gun) from the side and paints it in.
        // Rendered twice (black / white background) to get clean transparency.
        public bool DrawModel(GameObject prefab)
        {
            var pru = new PreviewRenderUtility();
            try
            {
                GameObject go = pru.InstantiatePrefabInScene(prefab);
                Renderer[] rends = go.GetComponentsInChildren<Renderer>();
                if (rends.Length == 0) return false;
                Bounds b = rends[0].bounds;
                foreach (Renderer r in rends) b.Encapsulate(r.bounds);

                // Look along the thinnest axis; the longest axis lies across the picture.
                Vector3 s = b.size;
                Vector3[] axes = { Vector3.right, Vector3.up, Vector3.forward };
                float[] ext = { s.x, s.y, s.z };
                int view = 0;
                for (int i = 1; i < 3; i++) if (ext[i] < ext[view]) view = i;
                int a1 = (view + 1) % 3, a2 = (view + 2) % 3;
                int longAxis = ext[a1] >= ext[a2] ? a1 : a2;
                int upAxis = longAxis == a1 ? a2 : a1;

                Camera cam = pru.camera;
                cam.orthographic = true;
                cam.orthographicSize = Mathf.Max(ext[longAxis], ext[upAxis]) * 0.58f;
                float dist = s.magnitude * 2f + 1f;
                cam.transform.position = b.center - axes[view] * dist;
                cam.transform.LookAt(b.center, axes[upAxis]);
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = dist * 2f + s.magnitude;

                pru.lights[0].intensity = 1.3f;
                pru.lights[0].transform.rotation = Quaternion.LookRotation(axes[view] + axes[upAxis] * -0.6f);
                pru.lights[1].intensity = 0.7f;
                pru.ambientColor = new Color(0.45f, 0.45f, 0.5f);

                Texture2D black = Shot(pru, Color.black);
                Texture2D white = Shot(pru, Color.white);
                if (black == null || white == null) return false;

                bool any = false;
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                        Color cb = black.GetPixelBilinear(u, v), cw = white.GetPixelBilinear(u, v);
                        float alpha = 1f - ((cw.r - cb.r) + (cw.g - cb.g) + (cw.b - cb.b)) / 3f;
                        alpha = Mathf.Clamp01(alpha);
                        if (alpha < 0.02f) continue;
                        const float brighten = 1.7f;   // the guns render quite dark
                        Color c = new Color(Mathf.Min(1f, cb.r / alpha * brighten), Mathf.Min(1f, cb.g / alpha * brighten),
                                            Mathf.Min(1f, cb.b / alpha * brighten), 1f);
                        Blend(x, y, c, alpha);
                        any = true;
                    }
                return any;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Weapon icon render failed, using a plain shape: " + e.Message);
                return false;
            }
            finally
            {
                pru.Cleanup();
            }
        }

        Texture2D Shot(PreviewRenderUtility pru, Color background)
        {
            pru.BeginStaticPreview(new Rect(0, 0, size * 2, size * 2));
            pru.camera.clearFlags = CameraClearFlags.SolidColor;
            pru.camera.backgroundColor = background;
            pru.Render(true, false);
            return pru.EndStaticPreview();
        }
    }
}
