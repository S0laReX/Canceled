using System.Collections.Generic;
using UnityEngine;

namespace CancelBrawl.Beta
{
    /// <summary>
    /// Original icons for every power (projectiles, traps, supers), painted in code at start-up: no imported art, no
    /// external references. Each icon is a 128 px sprite with a dark outline so it reads over any background, and is
    /// shown with a soft glow in the owner's colour behind it. Effects respect "reduced effects" (fewer, calmer).
    /// </summary>
    public static class BrawlPowerSprites
    {
        public const int Size = 128;
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        private static Sprite glow;

        /// <summary>Icon ids. Unknown ids return null and callers keep their old primitive look.</summary>
        public static readonly string[] Ids =
        {
            "Decreto", "Etiqueta", "Token", "Tarjeta", "Nota", "Prohibido", "Flash", "Estocada", "Panel", "Foto",
            "Formularios", "Restaurar", "Burbuja", "Senal", "Sello", "Pesa", "Moneda"
        };

        public static Sprite Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (cache.TryGetValue(id, out Sprite sprite) && sprite) return sprite;
            if (System.Array.IndexOf(Ids, id) < 0) return null;
            var canvas = new Canvas32(Size);
            Paint(id, canvas);
            canvas.Outline(new Color32(18, 18, 26, 255), 3);
            sprite = canvas.ToSprite("Poder " + id);
            cache[id] = sprite; return sprite;
        }

        private static Sprite Glow()
        {
            if (glow) return glow;
            var canvas = new Canvas32(64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    float a = Mathf.Clamp01(1 - d); a *= a;
                    canvas.Set(x, y, new Color(1, 1, 1, a));
                }
            return glow = canvas.ToSprite("Brillo de poder");
        }

        /// <summary>The label a projectile or hazard uses → icon id.</summary>
        public static string ForLabel(string label)
        {
            switch (label)
            {
                case "Decreto": return "Decreto";
                case "Etiqueta": return "Etiqueta";
                case "Token": return "Token";
                case "Tarjeta": return "Tarjeta";
                case "Moneda": return "Moneda";
                default: return null;
            }
        }

        /// <summary>Icon of a super's burst, by style.</summary>
        public static string ForSuper(SuperStyle style)
        {
            switch (style)
            {
                case SuperStyle.Fan: return "Sello";
                case SuperStyle.Zone: return "Etiqueta";
                case SuperStyle.GroundWave: return "Pesa";
                case SuperStyle.Bubble: return "Burbuja";
                case SuperStyle.SafeSweep: return "Senal";
                case SuperStyle.TwoBursts: return "Formularios";
                case SuperStyle.DoubleWave: return "Tarjeta";
                case SuperStyle.Ring: return "Nota";
                case SuperStyle.Corridor: return "Panel";
                case SuperStyle.Flashes: return "Flash";
                case SuperStyle.Thrust: return "Estocada";
                case SuperStyle.Contracts: return "Decreto";
                default: return "Flash";
            }
        }

        /// <summary>Adds the icon (and its glow) as a child that faces the side camera; optional spin in degrees per second.</summary>
        public static Transform Attach(Transform parent, string id, float size, Color glowColor, float spin = 0, float bob = 0)
        {
            Sprite sprite = Get(id);
            if (!sprite || !parent) return null;
            var root = new GameObject("Icono " + id).transform;
            root.SetParent(parent, false);
            var halo = new GameObject("Brillo").AddComponent<SpriteRenderer>();
            halo.transform.SetParent(root, false); halo.sprite = Glow();
            halo.color = new Color(glowColor.r, glowColor.g, glowColor.b, .55f);
            halo.transform.localScale = Vector3.one * size * 1.7f / (64 / 100f);
            halo.sortingOrder = 40;
            var icon = new GameObject("Icono").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(root, false); icon.sprite = sprite;
            icon.transform.localScale = Vector3.one * size / (Size / 100f);
            icon.transform.localPosition = new Vector3(0, 0, -.01f);
            icon.sortingOrder = 41;
            var motion = root.gameObject.AddComponent<PowerIcon>();
            motion.Spin = BrawlFeedback.ReducedEffects ? spin * .3f : spin; motion.Bob = bob;
            return root;
        }

        /// <summary>A short-lived icon that drifts, grows a little and fades out (bursts of notes, flashes, slashes).</summary>
        public static void Burst(string id, Vector3 position, float size, Color glowColor, int count = 1, float speed = 2.5f, float life = .55f, Vector3 direction = default)
        {
            if (Get(id) == null) return;
            if (BrawlFeedback.ReducedEffects) count = Mathf.Max(1, count / 2);
            for (int i = 0; i < count; i++)
            {
                var holder = new GameObject("Efecto " + id).transform;
                holder.position = position;
                Attach(holder, id, size, glowColor);
                var fade = holder.gameObject.AddComponent<PowerIconFade>();
                Vector3 dir = direction.sqrMagnitude > .01f ? direction.normalized : Vector3.up;
                float spread = count > 1 ? Mathf.Lerp(-40, 40, i / (float)(count - 1)) : 0;
                fade.Velocity = Quaternion.AngleAxis(spread, Vector3.forward) * dir * speed;
                fade.Life = life; fade.Spin = BrawlFeedback.ReducedEffects ? 0 : Random.Range(-90f, 90f);
            }
        }

        // ───────────────────────── painting ─────────────────────────
        private static readonly Color Ink = new Color(.1f, .1f, .14f), White = new Color(.97f, .97f, .99f),
            Paper = new Color(.96f, .92f, .8f), Gold = new Color(1f, .8f, .2f), GoldDark = new Color(.78f, .55f, .1f),
            Red = new Color(.9f, .16f, .2f), Pink = new Color(1f, .35f, .68f), Blue = new Color(.25f, .5f, 1f),
            Cyan = new Color(.25f, .95f, .95f), Grey = new Color(.55f, .57f, .62f), Steel = new Color(.82f, .85f, .9f),
            Lime = new Color(.75f, 1f, .2f);

        private static void Paint(string id, Canvas32 c)
        {
            switch (id)
            {
                case "Decreto":
                    c.RoundRect(22, 14, 106, 114, 8, Paper);
                    for (int i = 0; i < 5; i++) c.Rect(34, 84 - i * 13, 94 - (i == 4 ? 26 : 0), 88 - i * 13, Grey);
                    c.Circle(84, 30, 17, Red); c.Circle(84, 30, 9, new Color(.65f, .08f, .1f));
                    break;
                case "Etiqueta":
                    c.RoundRect(10, 22, 118, 106, 22, Pink);
                    c.Rect(44, 34, 54, 94, White); c.Rect(74, 34, 84, 94, White);
                    c.Rect(30, 52, 98, 62, White); c.Rect(30, 68, 98, 78, White);
                    break;
                case "Token":
                    c.Circle(64, 64, 52, GoldDark); c.Circle(64, 64, 45, Gold); c.Ring(64, 64, 34, 5, GoldDark);
                    c.Ring(64, 64, 17, 6, GoldDark); c.Rect(74, 52, 84, 76, Gold);
                    break;
                case "Tarjeta":
                    c.RoundRect(18, 26, 110, 102, 6, White);
                    c.Rect(18, 82, 110, 102, Blue);
                    for (int i = 0; i < 3; i++) c.Rect(30, 64 - i * 14, 98 - i * 18, 70 - i * 14, Grey);
                    break;
                case "Nota":
                    c.Ellipse(44, 34, 22, 15, Ink); c.Ellipse(44, 34, 13, 8, new Color(.3f, .3f, .38f));
                    c.Rect(60, 34, 70, 108, Ink);
                    c.Line(70, 108, 100, 84, 9, Ink); c.Line(100, 84, 96, 64, 7, Ink);
                    break;
                case "Prohibido":
                    c.Circle(64, 64, 54, Red); c.Circle(64, 64, 40, White);
                    c.Line(36, 92, 92, 36, 14, Red);
                    break;
                case "Flash":
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4;
                        c.Line(64, 64, 64 + Mathf.Cos(a) * (i % 2 == 0 ? 58 : 38), 64 + Mathf.Sin(a) * (i % 2 == 0 ? 58 : 38), 12, Gold);
                    }
                    c.Circle(64, 64, 26, new Color(1f, .97f, .7f)); c.Circle(64, 64, 14, White);
                    break;
                case "Estocada":
                    c.Line(8, 58, 120, 70, 16, Steel); c.Line(16, 60, 118, 69, 6, White);
                    c.Rect(8, 44, 18, 84, GoldDark);
                    break;
                case "Panel":
                    c.Rect(14, 14, 114, 114, Grey); c.Rect(22, 22, 106, 106, new Color(.3f, .32f, .38f));
                    c.Rect(28, 74, 100, 90, Ink); c.Rect(28, 40, 86, 56, Ink); c.Rect(92, 40, 100, 56, Red);
                    break;
                case "Foto":
                    c.Rect(18, 10, 110, 118, White); c.Rect(26, 34, 102, 110, new Color(.5f, .75f, .85f));
                    c.Circle(64, 86, 13, new Color(.25f, .25f, .32f)); c.RoundRect(42, 34, 86, 72, 14, new Color(.25f, .25f, .32f));
                    break;
                case "Formularios":
                    c.Rect(30, 18, 110, 92, new Color(.85f, .82f, .74f)); c.Rect(22, 26, 102, 100, Paper);
                    c.Rect(14, 34, 94, 108, White);
                    for (int i = 0; i < 4; i++) c.Rect(24, 90 - i * 13, 84, 94 - i * 13, Grey);
                    c.Rect(24, 42, 52, 52, Red);
                    break;
                case "Restaurar":
                    c.Ring(64, 64, 42, 12, Cyan);
                    c.Rect(60, 10, 128, 52, new Color(0, 0, 0, 0), true);
                    c.Triangle(96, 64, 120, 64, 108, 82, Cyan);
                    c.Circle(64, 64, 10, Lime);
                    break;
                case "Burbuja":
                    c.Circle(64, 64, 54, new Color(.6f, .9f, 1f, .45f)); c.Ring(64, 64, 52, 5, new Color(.8f, .97f, 1f));
                    c.Ellipse(44, 86, 12, 7, White);
                    break;
                case "Senal":
                    c.Rect(58, 12, 70, 70, Steel); c.Circle(64, 76, 10, Lime);
                    for (int i = 1; i <= 3; i++) { c.Arc(64, 76, 16 + i * 14, 4, 20, 160, Lime); }
                    break;
                case "Sello":
                    c.RoundRect(44, 70, 84, 112, 10, new Color(.55f, .35f, .2f));
                    c.Rect(30, 44, 98, 70, new Color(.4f, .25f, .15f)); c.Rect(22, 26, 106, 44, Red);
                    break;
                case "Moneda":
                    c.Circle(64, 64, 54, GoldDark); c.Circle(64, 64, 47, Gold); c.Ring(64, 64, 40, 3, GoldDark);
                    c.Rect(58, 30, 70, 98, GoldDark); c.Rect(42, 70, 86, 80, GoldDark); c.Rect(42, 48, 86, 58, GoldDark);
                    break;
                case "Pesa":
                    c.Rect(20, 58, 108, 70, Steel);
                    c.RoundRect(10, 34, 34, 94, 6, Ink); c.RoundRect(94, 34, 118, 94, 6, Ink);
                    c.RoundRect(30, 42, 42, 86, 4, new Color(.95f, .55f, .15f)); c.RoundRect(86, 42, 98, 86, 4, new Color(.95f, .55f, .15f));
                    break;
            }
        }

        /// <summary>Tiny raster canvas (y up) for the icons.</summary>
        private sealed class Canvas32
        {
            private readonly int size;
            private readonly Color[] px;
            public Canvas32(int size) { this.size = size; px = new Color[size * size]; }
            public void Set(int x, int y, Color c) { if (x >= 0 && y >= 0 && x < size && y < size) px[y * size + x] = c; }
            private void Blend(int x, int y, Color c, bool replace = false)
            {
                if (x < 0 || y < 0 || x >= size || y >= size) return;
                int i = y * size + x;
                if (replace) { px[i] = c; return; }
                Color d = px[i]; float a = c.a + d.a * (1 - c.a);
                px[i] = a <= 0 ? Color.clear : new Color((c.r * c.a + d.r * d.a * (1 - c.a)) / a, (c.g * c.a + d.g * d.a * (1 - c.a)) / a, (c.b * c.a + d.b * d.a * (1 - c.a)) / a, a);
            }
            public void Rect(int x0, int y0, int x1, int y1, Color c, bool replace = false)
            { for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) Blend(x, y, c, replace); }
            public void RoundRect(int x0, int y0, int x1, int y1, int r, Color c)
            {
                for (int y = y0; y < y1; y++)
                    for (int x = x0; x < x1; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(x0 + r - x, x - (x1 - 1 - r))), dy = Mathf.Max(0, Mathf.Max(y0 + r - y, y - (y1 - 1 - r)));
                        if (dx * dx + dy * dy <= r * r) Blend(x, y, c);
                    }
            }
            public void Circle(float cx, float cy, float r, Color c) => Ellipse(cx, cy, r, r, c);
            public void Ellipse(float cx, float cy, float rx, float ry, Color c)
            {
                for (int y = Mathf.FloorToInt(cy - ry); y <= cy + ry; y++)
                    for (int x = Mathf.FloorToInt(cx - rx); x <= cx + rx; x++)
                    { float u = (x - cx) / rx, v = (y - cy) / ry; if (u * u + v * v <= 1) Blend(x, y, c); }
            }
            public void Ring(float cx, float cy, float r, float width, Color c) => Arc(cx, cy, r, width, 0, 360, c);
            public void Arc(float cx, float cy, float r, float width, float fromDeg, float toDeg, Color c)
            {
                for (int y = Mathf.FloorToInt(cy - r - width); y <= cy + r + width; y++)
                    for (int x = Mathf.FloorToInt(cx - r - width); x <= cx + r + width; x++)
                    {
                        float d = new Vector2(x - cx, y - cy).magnitude;
                        if (Mathf.Abs(d - r) > width * .5f) continue;
                        float a = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg; if (a < 0) a += 360;
                        if (a >= fromDeg && a <= toDeg) Blend(x, y, c);
                    }
            }
            public void Line(float x0, float y0, float x1, float y1, float width, Color c)
            {
                Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1), ab = b - a; float len2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
                for (int y = Mathf.FloorToInt(Mathf.Min(y0, y1) - width); y <= Mathf.Max(y0, y1) + width; y++)
                    for (int x = Mathf.FloorToInt(Mathf.Min(x0, x1) - width); x <= Mathf.Max(x0, x1) + width; x++)
                    {
                        Vector2 p = new Vector2(x, y); float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                        if ((a + ab * t - p).magnitude <= width * .5f) Blend(x, y, c);
                    }
            }
            public void Triangle(float ax, float ay, float bx, float by, float cx, float cy, Color c)
            {
                for (int y = Mathf.FloorToInt(Mathf.Min(ay, Mathf.Min(by, cy))); y <= Mathf.Max(ay, Mathf.Max(by, cy)); y++)
                    for (int x = Mathf.FloorToInt(Mathf.Min(ax, Mathf.Min(bx, cx))); x <= Mathf.Max(ax, Mathf.Max(bx, cx)); x++)
                    {
                        float d1 = (x - bx) * (ay - by) - (ax - bx) * (y - by), d2 = (x - cx) * (by - cy) - (bx - cx) * (y - cy), d3 = (x - ax) * (cy - ay) - (cx - ax) * (y - ay);
                        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                        if (!(neg && pos)) Blend(x, y, c);
                    }
            }
            /// <summary>Dark rim around every painted pixel so icons stand out on bright and dark stages alike.</summary>
            public void Outline(Color32 ink, int width)
            {
                var source = (Color[])px.Clone();
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        if (source[y * size + x].a > .5f) continue;
                        bool near = false;
                        for (int dy = -width; dy <= width && !near; dy++)
                            for (int dx = -width; dx <= width && !near; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx >= 0 && ny >= 0 && nx < size && ny < size && dx * dx + dy * dy <= width * width && source[ny * size + nx].a > .5f) near = true;
                            }
                        if (near) px[y * size + x] = ink;
                    }
            }
            public Sprite ToSprite(string name)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                texture.SetPixels(px); texture.Apply(false, true);
                return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            }
        }
    }

    /// <summary>Spin and gentle bob for an attached power icon.</summary>
    public sealed class PowerIcon : MonoBehaviour
    {
        public float Spin, Bob;
        private float clock;
        private Vector3 basePosition;
        private void Start() => basePosition = transform.localPosition;
        private void Update()
        {
            clock += Time.deltaTime;
            // Keep facing the side camera whatever the parent's rotation is.
            transform.rotation = Quaternion.Euler(0, 0, Spin * clock);
            if (Bob > 0) transform.localPosition = basePosition + Vector3.up * Mathf.Sin(clock * 4) * Bob;
        }
    }

    /// <summary>Drifts and fades a burst icon, then removes it.</summary>
    public sealed class PowerIconFade : MonoBehaviour
    {
        public Vector3 Velocity; public float Life = .5f, Spin;
        private float age;
        private SpriteRenderer[] renderers;
        private float[] alphas;
        private void Start()
        {
            renderers = GetComponentsInChildren<SpriteRenderer>();
            alphas = new float[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) alphas[i] = renderers[i].color.a;
        }
        private void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / Mathf.Max(.05f, Life));
            transform.position += Velocity * Time.deltaTime;
            Velocity *= Mathf.Exp(-3 * Time.deltaTime);
            transform.localScale = Vector3.one * (.8f + .5f * Mathf.Sin(t * Mathf.PI * .5f));
            transform.rotation = Quaternion.Euler(0, 0, Spin * age);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!renderers[i]) continue;
                Color c = renderers[i].color; c.a = alphas[i] * (1 - t * t); renderers[i].color = c;
            }
            if (age >= Life) Destroy(gameObject);
        }
    }
}
