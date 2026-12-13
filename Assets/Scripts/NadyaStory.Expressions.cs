using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private float smileStarted;
        private Texture2D deskLight, dedication, smile;
        private readonly Texture2D[] eyelids = new Texture2D[5];
        private int lidStyle = -1;

        private void ReleaseMakeupDetails()
        {
            if (deskLight != null) Destroy(deskLight);
            if (dedication != null) Destroy(dedication);
            if (smile != null) Destroy(smile);
            ClearEyelids();
        }

        private void ClearEyelids()
        {
            for (int i = 0; i < eyelids.Length; i++)
            {
                if (eyelids[i] != null) Destroy(eyelids[i]);
                eyelids[i] = null;
            }
        }

        private static Texture2D CreateDeskLight()
        {
            const int w = 256, h = 144;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = x / (float)w, v = y / (float)h;
                float glow = Mathf.Exp(-3.1f * (1 - u) * (1 - u) - 2.4f * (1 - v) * (1 - v));
                float shade = Mathf.Pow(1 - 0.50f * (u + v), 4);
                float light = 0.19f * glow - 0.24f * shade;
                pixels[y * w + x] = light > 0 ? new Color(1, 0.81f, 0.47f, light)
                    : new Color(0.19f, 0.08f, 0.12f, -light);
            }
            return CreateFaceLayer(new Rect(0, 0, w, h), pixels);
        }

        private void DrawToolShadow(Rect icon, int tool, float lift)
        {
            Color saved = GUI.color;
            float offset = 4 + lift * 6;
            for (int i = -1; i <= 1; i++)
            {
                float shift = offset + i * (1.6f + lift);
                GUI.color = new Color(0.22f, 0.105f, 0.06f, (i == 0 ? 0.18f : 0.085f) * (1 - lift * 0.35f));
                DrawToolIcon(new Rect(icon.x - shift, icon.y + shift, icon.width, icon.height), tool);
            }
            GUI.color = saved;
        }

        private int BlinkFrame(float time)
        {
            if (referencePreview || makeupStep == MakeupStep.Reference ||
                (holdingTool && (activeCosmetic == (int)Cosmetic.Shadow ||
                activeCosmetic == (int)Cosmetic.Liner || activeCosmetic == (int)Cosmetic.Lashes ||
                activeCosmetic == (int)Cosmetic.Concealer))) return 0;
            float t = time % 9.7f;
            t -= t < 5 ? 3.2f : 8.5f;
            if (t < 0 || t >= 0.24f) return 0;
            return Mathf.RoundToInt(5 * Mathf.SmoothStep(0, 1, Mathf.Min(t / 0.09f, (0.24f - t) / 0.12f)));
        }

        private static readonly Rect LidPatch = new Rect(219f/1119, 600f/1406, 665f/1119, 154f/1406);

        private void DrawEyelids(Rect face, int frame, int[] look)
        {
            int liner = look[(int)Cosmetic.Liner], lashes = look[(int)Cosmetic.Lashes];
            int shadow = look[(int)Cosmetic.Shadow];
            int style = ((shadow + 1) * 4 + lashes + 1) * 3 + liner + 1;
            if (lidStyle != style)
            {
                ClearEyelids();
                lidStyle = style;
            }
            if (eyelids[frame - 1] == null)
                eyelids[frame - 1] = CreateLids(frame / 5f, liner, lashes, shadow);
            GUI.DrawTexture(MapZone(face, LidPatch), eyelids[frame - 1]);
        }

        private static Texture2D CreateLids(float closed, int liner, int lashes, int shadow)
        {
            const int w = 665, h = 154;
            var bounds = new Rect(0, 0, w, h);
            var pixels = new Color32[w*h];
            Color skin = new Color(0.90f, 0.65f, 0.46f);
            if (shadow >= 0) skin = Color.Lerp(skin, Options[(int)Cosmetic.Shadow][shadow].Tint, 0.32f);
            Color32 ink = liner < 0 ? new Color(0.38f, 0.21f, 0.15f) : Options[(int)Cosmetic.Liner][liner].Tint;
            for (int eye = 0; eye < 2; eye++)
            {
                int start = eye == 0 ? 34 : 424;
                int dir = eye == 0 ? -1 : 1;
                var edgePoints = new Vector2[214];
                for (int i = 0; i < edgePoints.Length; i++)
                {
                    float t = i / (float)(edgePoints.Length - 1);
                    float arc = 4*t*(1-t);
                    float baseY = eye == 0 ? 74 + 35*t : 112 - 38*t;
                    float top = baseY - 44 * arc - 6;
                    float bottom = baseY + 32 * arc + 3;
                    float edge = Mathf.Lerp(top, bottom, closed);
                    int x = start + i;
                    for (int y = (int)top - 8; y <= edge; y++)
                    {
                        float alpha = Mathf.SmoothStep(0, 1, (y - top + 8) / 8f);
                        float grain = (Mathf.PerlinNoise(x * 0.43f, y * 0.43f) - 0.5f) * 0.13f;
                        Color color = skin * (0.92f + 0.12f * (edge-y) / 100 + grain);
                        color.a = alpha * 0.985f;
                        pixels[(h-1-y)*w+x] = color;
                    }
                    edgePoints[i] = new Vector2(x, edge);
                }
                // Finish the skin first so it cannot cover outward-pointing lashes.
                for (int i = 1; i < edgePoints.Length; i++)
                {
                    Vector2 point = edgePoints[i];
                    PaintSegment(pixels, bounds, edgePoints[i-1], point, liner < 0 ? 5 : 7, ink);
                    if (lashes >= 0 && i > 14 && i < edgePoints.Length - 10 && i % (lashes == 2 ? 18 : 26) == 0)
                        PaintSegment(pixels, bounds, point, point + new Vector2(dir * 7, Mathf.Lerp(-14, 10, closed)), 2.5f, ink);
                }
            }
            return CreateFaceLayer(bounds, pixels);
        }

        // Each pair after the start is a quadratic control point and its endpoint.
        private static void Pen(Color32[] pixels, Rect bounds, Color32 ink, float width, params float[] xy)
        {
            Vector2 a = new Vector2(xy[0], xy[1]);
            for (int i = 2; i < xy.Length; i += 4)
            {
                Vector2 b = new Vector2(xy[i], xy[i+1]), c = new Vector2(xy[i+2], xy[i+3]);
                Vector2 prev = a;
                for (int j = 1; j <= 16; j++)
                {
                    float t = j / 16f;
                    Vector2 next = Vector2.Lerp(Vector2.Lerp(a,b,t), Vector2.Lerp(b,c,t), t);
                    if (next != prev)
                        PaintSegment(pixels, bounds, prev, next, width * (0.83f + 0.26f*t), ink);
                    prev = next;
                }
                a = c;
            }
        }

        private static Texture2D CreateSmile()
        {
            var bounds = new Rect(0,0,360,114);
            var pixels = new Color32[360*114];
            Color32 lip = new Color32(116,50,42,218);
            Color32 crease = new Color32(134,61,42,116);
            Pen(pixels,bounds,lip,6, 41,37, 49,47, 60,49, 80,52, 94,51);
            Pen(pixels,bounds,lip,6, 268,51, 294,53, 309,47, 316,44, 322,36);
            Pen(pixels,bounds,crease,4, 34,43, 35,35, 44,32);
            Pen(pixels,bounds,crease,4, 318,31, 327,32, 329,41);
            Pen(pixels,bounds,new Color32(255,208,167,119),5, 147,79, 177,88, 212,78);
            return CreateFaceLayer(bounds,pixels);
        }

        private void DrawSmile(Rect portrait, float strength)
        {
            if (smile == null) smile = CreateSmile();
            Rect area = MapZone(portrait, new Rect(380f/1119, (993 - 14*strength)/1406, 360f/1119, (100+14*strength)/1406));
            DrawTintedLayer(area, smile, new Color(1,1,1,strength));
        }

        private static Texture2D CreateDedication()
        {
            var bounds = new Rect(0,0,650,112);
            var pixels = new Color32[650*112];
            var blue = new Color32(48,58,86,244);
            void Write(params float[] path) => Pen(pixels, bounds, blue, 5, path);
            // Наде
            Write(12,40, 35,4, 43,19, 46,26, 23,83);
            Write(19,54, 51,49, 90,41);
            Write(94,12, 72,53, 69,74, 69,85, 93,65);
            Write(129,48, 112,33, 95,62, 81,99, 123,61, 138,34, 128,51, 109,96, 149,63);
            Write(182,47, 166,30, 147,59, 129,98, 177,58, 187,32, 180,50, 155,123, 136,103, 128,93, 198,61);
            Write(192,65, 231,55, 218,42, 205,36, 193,63, 184,94, 247,56);
            Pen(pixels,bounds,new Color32(169,61,66,235),5, 304,85, 251,31, 279,26, 295,21, 305,46,
                328,7, 339,27, 350,46, 304,85);
            // Лена
            Write(370,73, 384,96, 421,27, 442,-5, 437,30, 421,110, 461,60);
            Write(458,63, 501,49, 484,39, 469,32, 459,62, 454,94, 509,52);
            Write(513,37, 505,60, 499,74);
            Write(503,57, 521,53, 540,51);
            Write(547,35, 510,104, 565,57);
            Write(603,42, 580,29, 565,59, 553,95, 597,54, 611,29, 601,43, 576,98, 640,46);
            Pen(pixels,bounds,new Color32(48,58,86,178),3, 399,101, 482,81, 616,82);
            return CreateFaceLayer(bounds,pixels);
        }

        private void DrawDedication(Rect print)
        {
            if (dedication == null) dedication = CreateDedication();
            Rect area = MapZone(print,new Rect(0.148f,0.855f,0.704f,0.119f));
            Matrix4x4 old = TurnDrawingAt(area.center,-1.7f);
            GUI.DrawTexture(area,dedication);
            GUI.matrix = old;
        }
    }
}
