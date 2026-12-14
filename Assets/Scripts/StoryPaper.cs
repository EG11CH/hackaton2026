using UnityEngine;

namespace SNimiYaDoma
{
    // Both story controllers paint in the same 1600 x 900 coordinate system.
    internal static class StoryPaper
    {
        public static readonly Color Ink = new Color(.22f,.115f,.055f);
        private static readonly Color Disabled = new Color(.35f,.25f,.18f);

        public static readonly Color Rust = new Color(.48f, .17f, .09f);
        public static readonly Rect Resume = new Rect(598,460,404,76);
        public static Font InterfaceFont(Font fallback)
        {
            var shotek = Resources.Load<Font>("Shotek");
            if (shotek == null && System.Array.IndexOf(Font.GetOSInstalledFontNames(), "Shotek") >= 0)
                shotek = Font.CreateDynamicFontFromOSFont("Shotek", 24);
            return shotek != null && shotek.HasCharacter('Я') ? shotek : fallback;
        }

        public static void Pause(Texture2D paper, GUIStyle text, Vector2 pointer)
        {
            Color old = GUI.color;
            GUI.color = new Color(.1f,.05f,.02f,.72f);
            GUI.DrawTexture(new Rect(0,0,1600,900), Texture2D.whiteTexture);
            GUI.color = old;
            Panel(new Rect(494,300,612,290),paper);
            Label(new Rect(540,340,520,90),"Пауза",text,Ink,TextAnchor.MiddleCenter);
            Button(Resume,paper,"Продолжить · Esc",text,Resume.Contains(pointer));
        }

        public static void Panel(Rect r, Texture2D texture)
        {
            if (texture == null) return;
            // Keep the source border and embroidery at constant scale. Skip outer transparent margins.
            float corner = Mathf.Min(46f, r.height * .48f, r.width * .42f);
            float ux = .124f, uy = ux * texture.width / texture.height;
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                float x = col == 0 ? r.x : col == 1 ? r.x + corner : r.xMax - corner;
                float y = row == 0 ? r.y : row == 1 ? r.y + corner : r.yMax - corner;
                float u = col == 0 ? .022f : col == 1 ? ux : 1 - ux;
                float v = row == 2 ? .050f : row == 1 ? uy : 1 - uy;
                var source = new Rect(u, v, col == 1 ? 1 - 2*ux : ux - .022f, row == 1 ? 1 - 2*uy : uy - .05f);
                var target = new Rect(x, y, col == 1 ? r.width - 2*corner : corner, row == 1 ? r.height - 2*corner : corner);
                // Adjacent quads overlap by a screen pixel to avoid seams at fractional scales.
                float overlap = Mathf.Min(5, 1.2f / Mathf.Max(.2f, GUI.matrix.lossyScale.x));
                if (col > 0) target.xMin -= overlap;
                if (row > 0) target.yMin -= overlap;
                GUI.DrawTextureWithTexCoords(target, texture, source);
            }
        }

        // Measure with the same font and wrapping rules as the actual label.
        public static void Label(Rect box, string value, GUIStyle style, Color color, TextAnchor? anchor = null)
        {
            if (string.IsNullOrEmpty(value) || box.width <= 0 || box.height <= 0) return;
            var content = new GUIContent(value);
            int size = style.fontSize;
            var alignment = style.alignment;
            var previous = style.normal.textColor;
            var clipping = style.clipping;
            style.alignment = anchor ?? alignment;
            style.normal.textColor = color;
            style.clipping = TextClipping.Clip;
            while (style.fontSize > 1)
            {
                style.CalcMinMaxWidth(content, out float word, out float line);
                if ((style.wordWrap ? word : line) <= box.width - 1 &&
                    style.CalcHeight(content, box.width) <= box.height - 1) break;
                style.fontSize--;
            }
            style.Draw(box, content, false, false, false, false);
            style.fontSize = size;
            style.alignment = alignment;
            style.normal.textColor = previous;
            style.clipping = clipping;
        }

        public static void Button(Rect r, Texture2D paper, string label, GUIStyle style, bool hover, bool enabled = true)
        {
            var old = GUI.color;
            GUI.color = enabled ? hover ? new Color(1,.87f,.67f) : Color.white : new Color(.82f,.79f,.75f);
            Panel(r, paper);
            GUI.color = old;
            float padX = Mathf.Min(28, r.width * .11f);
            float padY = Mathf.Min(13, r.height * .18f);
            var text = new Rect(r.x + padX, r.y + padY, r.width - 2*padX, r.height - 2*padY);
            Label(text, label, style, enabled ? Ink : Disabled, TextAnchor.MiddleCenter);
        }
    }
}
