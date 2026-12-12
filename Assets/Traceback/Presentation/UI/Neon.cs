using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Traceback.Presentation
{
    public enum NeonIcon
    {
        Bandwidth,
        Shield,
        Trace,
        Integrity,
        Attack,
        Lock
    }

    // Procedural neon art: sprites and textures are drawn in code once per app run and cached.
    public static class Neon
    {
        private const int RoundedSize = 64;
        private const float RoundedRadius = 16f;
        private const float RoundedBorder = 20f;
        private const float EdgeStroke = 3f;
        private const int GlowSize = 128;
        private const float GlowCore = 48f;
        private const float GlowFalloff = 40f;
        private const float GlowBorder = 60f;
        private const int GridSize = 64;
        private const int IconSize = 64;
        private const float PixelsPerUnit = 100f;

        private static Sprite _rounded;
        private static Sprite _roundedEdge;
        private static Sprite _glow;
        private static Sprite _gradient;
        private static Texture2D _grid;
        private static readonly Sprite[] Icons = new Sprite[6];

        public static Sprite Rounded
        {
            get
            {
                if (_rounded == null)
                {
                    _rounded = MakeSprite(RoundedSize, RoundedSize, RoundedBorder, (x, y) =>
                    {
                        float d = RoundedBoxDistance(x - 32f, y - 32f, 32f, 32f, RoundedRadius);
                        return Mathf.Clamp01(0.5f - d);
                    });
                }

                return _rounded;
            }
        }

        public static Sprite RoundedEdge
        {
            get
            {
                if (_roundedEdge == null)
                {
                    _roundedEdge = MakeSprite(RoundedSize, RoundedSize, RoundedBorder, (x, y) =>
                    {
                        float d = RoundedBoxDistance(x - 32f, y - 32f, 32f, 32f, RoundedRadius);
                        return Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(d + EdgeStroke + 0.5f);
                    });
                }

                return _roundedEdge;
            }
        }

        // Meant to sit behind a panel and extend past it.
        public static Sprite Glow
        {
            get
            {
                if (_glow == null)
                {
                    float half = GlowCore * 0.5f;
                    float c = GlowSize * 0.5f;
                    _glow = MakeSprite(GlowSize, GlowSize, GlowBorder, (x, y) =>
                    {
                        float d = RoundedBoxDistance(x - c, y - c, half, half, RoundedRadius);
                        return 1f - Smooth(Mathf.Clamp01(d / GlowFalloff));
                    });
                }

                return _glow;
            }
        }

        // White, alpha 1 at the top and 0.6 at the bottom. Tint with Image.color.
        public static Sprite VerticalGradient
        {
            get
            {
                if (_gradient == null)
                {
                    var tex = NewTexture(4, 64, TextureWrapMode.Clamp);
                    var pixels = new Color[4 * 64];
                    for (int y = 0; y < 64; y++)
                    {
                        float a = Mathf.Lerp(0.6f, 1f, y / 63f);
                        for (int x = 0; x < 4; x++)
                        {
                            pixels[y * 4 + x] = new Color(1f, 1f, 1f, a);
                        }
                    }

                    tex.SetPixels(pixels);
                    tex.Apply(false, false);
                    _gradient = Sprite.Create(tex, new Rect(0, 0, 4, 64), new Vector2(0.5f, 0.5f), PixelsPerUnit);
                    _gradient.hideFlags = HideFlags.DontSave;
                }

                return _gradient;
            }
        }

        // 64x64 tile: 1 px lines on the left column and bottom row, and a scanline on every 4th row. Tint through RawImage.color.
        public static Texture2D GridTexture
        {
            get
            {
                if (_grid == null)
                {
                    var tex = NewTexture(GridSize, GridSize, TextureWrapMode.Repeat);
                    var pixels = new Color[GridSize * GridSize];
                    for (int y = 0; y < GridSize; y++)
                    {
                        for (int x = 0; x < GridSize; x++)
                        {
                            float a = 0f;
                            if (y % 4 == 0)
                            {
                                a = 0.5f;
                            }

                            if (x == 0 || y == 0)
                            {
                                a = 1f;
                            }

                            pixels[y * GridSize + x] = new Color(1f, 1f, 1f, a);
                        }
                    }

                    tex.SetPixels(pixels);
                    tex.Apply(false, false);
                    _grid = tex;
                }

                return _grid;
            }
        }

        public static Sprite Icon(NeonIcon icon)
        {
            int index = (int)icon;
            if (index < 0 || index >= Icons.Length)
            {
                throw new ArgumentOutOfRangeException("icon", "Unknown icon: " + icon);
            }

            if (Icons[index] == null)
            {
                Func<float, float, bool> shape = ShapeFor(icon);
                Icons[index] = MakeSprite(IconSize, IconSize, 0f, (x, y) => Coverage(shape, x, y));
            }

            return Icons[index];
        }

        // A rounded fill with an outline child. Returns the fill image.
        public static Image Panel(string name, RectTransform parent, Color fill, Color edge)
        {
            RectTransform rt = Ui.Rect(name, parent);
            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.color = fill;

            RectTransform edgeRt = Ui.Rect("Edge", rt);
            Ui.Stretch(edgeRt);
            Image outline = edgeRt.gameObject.AddComponent<Image>();
            outline.sprite = RoundedEdge;
            outline.type = Image.Type.Sliced;
            outline.color = edge;
            outline.raycastTarget = false;
            return image;
        }

        // Adds a soft halo directly behind the target, as its previous sibling. It follows the target's rect.
        // A soft halo around a label's letters, drawn by the font shader's underlay (no extra quads, follows the text exactly).
        public static void TextGlow(TMP_Text text, Color color)
        {
            Material material = new Material(text.fontSharedMaterial);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", color);
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", 0f);
            material.SetFloat("_UnderlayDilate", 0.6f);
            material.SetFloat("_UnderlaySoftness", 0.9f);
            text.fontSharedMaterial = material;
        }

        public static Image AddGlow(RectTransform target, Color color, float spread)
        {
            var parent = (RectTransform)target.parent;
            RectTransform rt = Ui.Rect("Glow", parent);
            rt.SetSiblingIndex(target.GetSiblingIndex());

            Image image = rt.gameObject.AddComponent<Image>();
            image.sprite = Glow;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;

            LayoutElement element = rt.gameObject.AddComponent<LayoutElement>();
            element.ignoreLayout = true;

            GlowFollower follower = rt.gameObject.AddComponent<GlowFollower>();
            follower.Target = target;
            follower.Spread = spread;
            follower.Sync();
            return image;
        }

        // Adds the gradient and the grid as the first two children of parent.
        public static void Backdrop(RectTransform parent)
        {
            RectTransform grid = Ui.Rect("Grid", parent);
            Ui.Stretch(grid);
            RawImage raw = grid.gameObject.AddComponent<RawImage>();
            raw.texture = GridTexture;
            raw.color = Theme.Grid;
            raw.raycastTarget = false;
            grid.gameObject.AddComponent<GridTiler>();
            grid.SetAsFirstSibling();

            RectTransform back = Ui.Rect("Backdrop", parent);
            Ui.Stretch(back);
            Image image = back.gameObject.AddComponent<Image>();
            image.sprite = VerticalGradient;
            image.color = Color.white;
            image.raycastTarget = false;
            VerticalTint tint = back.gameObject.AddComponent<VerticalTint>();
            tint.Top = Theme.PanelAlt;
            tint.Bottom = Theme.Navy;
            back.SetAsFirstSibling();
        }

        // ---- drawing ----

        private static Texture2D NewTexture(int width, int height, TextureWrapMode wrap)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = wrap;
            return tex;
        }

        // Coverage is evaluated at the pixel centre, with x and y in pixels (origin bottom left).
        private static Sprite MakeSprite(int width, int height, float border, Func<float, float, float> coverage)
        {
            Texture2D tex = NewTexture(width, height, TextureWrapMode.Clamp);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = new Color(1f, 1f, 1f, coverage(x + 0.5f, y + 0.5f));
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        // Signed distance to a rounded box centred at the origin with the given half size.
        private static float RoundedBoxDistance(float px, float py, float halfW, float halfH, float radius)
        {
            float qx = Mathf.Abs(px) - (halfW - radius);
            float qy = Mathf.Abs(py) - (halfH - radius);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static float Smooth(float t)
        {
            return t * t * (3f - 2f * t);
        }

        // 4x4 supersampling of a boolean shape gives anti-aliased edges.
        private static float Coverage(Func<float, float, bool> shape, float cx, float cy)
        {
            int hits = 0;
            for (int j = 0; j < 4; j++)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (shape(cx - 0.5f + (i + 0.5f) / 4f, cy - 0.5f + (j + 0.5f) / 4f))
                    {
                        hits++;
                    }
                }
            }

            return hits / 16f;
        }

        private static Func<float, float, bool> ShapeFor(NeonIcon icon)
        {
            switch (icon)
            {
                case NeonIcon.Bandwidth:
                {
                    Vector2[] bolt = { new Vector2(38, 60), new Vector2(12, 32), new Vector2(29, 32), new Vector2(22, 4), new Vector2(52, 38), new Vector2(34, 38) };
                    return (x, y) => InPolygon(bolt, x, y);
                }
                case NeonIcon.Shield:
                {
                    Vector2[] outer = { new Vector2(32, 60), new Vector2(8, 52), new Vector2(8, 32), new Vector2(32, 4), new Vector2(56, 32), new Vector2(56, 52) };
                    Vector2[] inner = new Vector2[outer.Length];
                    for (int i = 0; i < outer.Length; i++)
                    {
                        inner[i] = new Vector2(32, 32) + (outer[i] - new Vector2(32, 32)) * 0.7f;
                    }

                    return (x, y) => InPolygon(outer, x, y) && !InPolygon(inner, x, y);
                }
                case NeonIcon.Trace:
                    return (x, y) =>
                    {
                        float r = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 32f) * (y - 32f));
                        return (r >= 19f && r <= 27f) || r <= 7f;
                    };
                case NeonIcon.Integrity:
                    return (x, y) =>
                    {
                        float m = Mathf.Abs(x - 32f) + Mathf.Abs(y - 32f);
                        return (m >= 20f && m <= 29f) || m <= 10f;
                    };
                case NeonIcon.Attack:
                {
                    Vector2[] upper = { new Vector2(8, 36), new Vector2(32, 60), new Vector2(56, 36), new Vector2(56, 27), new Vector2(32, 51), new Vector2(8, 27) };
                    Vector2[] lower = { new Vector2(8, 18), new Vector2(32, 42), new Vector2(56, 18), new Vector2(56, 9), new Vector2(32, 33), new Vector2(8, 9) };
                    return (x, y) => InPolygon(upper, x, y) || InPolygon(lower, x, y);
                }
                case NeonIcon.Lock:
                    return (x, y) =>
                    {
                        bool body = x >= 12f && x <= 52f && y >= 6f && y <= 34f;
                        float r = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 34f) * (y - 34f));
                        bool shackle = y >= 34f && r >= 9f && r <= 17f;
                        float kr = Mathf.Sqrt((x - 32f) * (x - 32f) + (y - 23f) * (y - 23f));
                        bool keyhole = kr <= 5f || (Mathf.Abs(x - 32f) <= 2.5f && y >= 11f && y <= 23f);
                        return (body && !keyhole) || shackle;
                    };
                default:
                    throw new ArgumentOutOfRangeException("icon", "Unknown icon: " + icon);
            }
        }

        private static bool InPolygon(Vector2[] poly, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                if ((poly[i].y > y) != (poly[j].y > y)
                    && x < (poly[j].x - poly[i].x) * (y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        // ---- helper components ----

        // Keeps a glow sibling around its target, also when a layout group moves or resizes the target.
        private sealed class GlowFollower : MonoBehaviour
        {
            public RectTransform Target;
            public float Spread;

            private void LateUpdate()
            {
                if (Target == null)
                {
                    Destroy(gameObject);
                    return;
                }

                Sync();
            }

            public void Sync()
            {
                if (Target == null)
                {
                    return;
                }

                var rt = (RectTransform)transform;
                rt.anchorMin = Target.anchorMin;
                rt.anchorMax = Target.anchorMax;
                rt.offsetMin = Target.offsetMin - new Vector2(Spread, Spread);
                rt.offsetMax = Target.offsetMax + new Vector2(Spread, Spread);
            }
        }

        // Sizes the uv rectangle so one grid tile covers 64 canvas units.
        private sealed class GridTiler : MonoBehaviour
        {
            private void OnEnable()
            {
                Apply();
            }

            private void OnRectTransformDimensionsChange()
            {
                Apply();
            }

            private void Apply()
            {
                var raw = GetComponent<RawImage>();
                if (raw == null)
                {
                    return;
                }

                Rect r = ((RectTransform)transform).rect;
                raw.uvRect = new Rect(0f, 0f, r.width / GridSize, r.height / GridSize);
            }
        }

        // Colors the top and bottom vertices of an image differently.
        private sealed class VerticalTint : BaseMeshEffect
        {
            public Color Top = Color.white;
            public Color Bottom = Color.white;

            public override void ModifyMesh(VertexHelper vh)
            {
                if (!IsActive() || vh.currentVertCount == 0)
                {
                    return;
                }

                Rect r = graphic.rectTransform.rect;
                var v = new UIVertex();
                for (int i = 0; i < vh.currentVertCount; i++)
                {
                    vh.PopulateUIVertex(ref v, i);
                    float t = r.height > 0f ? Mathf.Clamp01((v.position.y - r.yMin) / r.height) : 1f;
                    Color tint = Color.Lerp(Bottom, Top, t);
                    Color baseColor = v.color;
                    v.color = new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a * tint.a);
                    vh.SetUIVertex(v, i);
                }
            }
        }
    }
}
