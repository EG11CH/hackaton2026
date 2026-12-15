using UnityEngine;

namespace VseNaSvoihMestah
{
    public sealed partial class NadyaStory
    {
        private static readonly Rect OnionArea = new Rect(570, 185, 460, 495);
        private readonly bool[] onionSkin = new bool[4];
        private readonly Texture2D[] scales = new Texture2D[4];
        private int skinHeld = -1;

        // Follow the curved veins from the neck to the root. Rendering and picking share the same mask.
        private static int ScaleAt(float u, float v)
        {
            float t = Mathf.Clamp01((v - .13f) / .86f);
            float breadth = Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * t)), .72f);
            float center = .5f + .11f * (1 - t) * (1 - t) + .022f * Mathf.Sin(t * 7);
            for (int i = 0; i < 3; i++)
            {
                float edge = center + (i - 1) * .27f * breadth + .046f * Mathf.Sin(6 * t + i * 2.3f)
                    + .012f * Mathf.Sin(24 * t + 5 * i) + .004f * Mathf.Sin(90 * t);
                if (u < edge) return i;
            }
            return 3;
        }

        private void PrepareOnion(Texture2D raw)
        {
            if (scales[0] != null) return;
            Rect uv = SpriteUv(raw);
            const int size = 512;
            var data = new Color32[4][];
            for (int i = 0; i < scales.Length; i++) data[i] = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) / size, v = (y + .5f) / size;
                int index = ScaleAt(u, 1 - v);
                Color color = raw.GetPixelBilinear(uv.x + u * uv.width, uv.y + v * uv.height);
                if (index != ScaleAt(u + .006f, 1 - v)) color = Color.Lerp(color, new Color(.36f,.15f,.03f,color.a), .49f);
                else if (index != ScaleAt(u - .009f, 1 - v)) color = Color.Lerp(color, new Color(1,.9f,.62f,color.a), .62f);
                data[index][y * size + x] = color;
            }
            for (int i = 0; i < scales.Length; i++)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels32(data[i]);
                tex.Apply(false, true);
                scales[i] = tex;
            }
        }

        private void ReleaseOnion()
        {
            foreach (var piece in scales) if (piece != null) Destroy(piece);
        }
        private Vector2 skinGrab;

        private void LeaveOnion()
        {
            skinHeld = -1;
            view = View.Preparation;
        }

        private void UpdateOnion(Vector2 pointer)
        {
            var raw = ItemTexture(Item.Onion);
            if (ClickPressed())
            {
                if (CabinetBack.Contains(pointer))
                {
                    LeaveOnion();
                    return;
                }
                if (!SpriteContains(OnionArea, raw, pointer)) return;
                Rect bulb = FittedSprite(OnionArea, raw);
                int index = ScaleAt((pointer.x - bulb.x) / bulb.width, (pointer.y - bulb.y) / bulb.height);
                if (onionSkin[index]) return;
                skinGrab = pointer;
                skinHeld = index;
            }
            if (skinHeld < 0) return;
            if (Vector2.Distance(pointer, skinGrab) >= 122)
            {
                onionSkin[skinHeld] = true;
                PlaySound(paperSound);
                if (System.Array.TrueForAll(onionSkin, removed => removed))
                {
                    SetIngredient(Item.Onion, IngredientState.Peeled);
                    LeaveOnion();
                }
                skinHeld = -1;
            }
            if (MouseReleased()) skinHeld = -1;
        }

        private void DrawOnion()
        {
            GUI.DrawTextureWithTexCoords(Stage, preparationBackground, new Rect(.35f, .34f, .31f, .31f));
            var raw = ItemTexture(Item.Onion);
            Rect bulb = FittedSprite(OnionArea, raw);
            Ellipse(new Rect(598, 601, 412, 65), new Color(.3f, .12f, .04f, .28f));
            DrawSceneSprite(ResizeAtCenter(bulb, .94f, .89f), peeledOnionArt);
            PrepareOnion(raw);
            int removed = 0;
            Vector2 pointer = Pointer();
            for (int i = 0; i < onionSkin.Length; i++)
            {
                Rect slice = bulb;
                Matrix4x4 old = GUI.matrix;
                if (onionSkin[i])
                {
                    removed++;
                    slice = new Rect(340 + i * 35, 510 - i * 29, 162, 176);
                    old = TurnDrawingAt(slice.center, -48 + i * 18);
                }
                else if (skinHeld == i)
                {
                    slice.position += pointer - skinGrab;
                    old = TurnDrawingAt(slice.center, (pointer.x - skinGrab.x) * .17f);
                }
                GUI.DrawTexture(slice, scales[i]);
                GUI.matrix = old;
            }
            DrawQuest("Луковица  " + removed + "/4", new[] { "Потяни чешуйку за край в сторону." });
            DrawButton(CabinetBack, "Назад");
        }
    }
}
