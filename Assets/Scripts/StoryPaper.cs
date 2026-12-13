using UnityEngine;

namespace VseNaSvoihMestah
{
    // Both story controllers paint in the same 1600 x 900 coordinate system.
    internal static class StoryPaper
    {
        public static readonly Color Ink = new Color(.22f,.115f,.055f);
        private static readonly Color Disabled = new Color(.55f,.46f,.34f);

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

        public static void Button(Rect r, Texture2D paper, string label, GUIStyle style, bool hover, bool enabled = true)
        {
            var old = GUI.color;
            GUI.color = enabled ? hover ? new Color(1,.87f,.67f) : Color.white : new Color(.82f,.79f,.75f);
            Panel(r, paper);
            GUI.color = old;
            Color previous = style.normal.textColor;
            var anchor = style.alignment;
            int size = style.fontSize;
            style.alignment = TextAnchor.MiddleCenter;
            style.normal.textColor = enabled ? Ink : Disabled;
            var content = new GUIContent(label);
            var text = new Rect(r.x + 12, r.y + 1, r.width - 24, r.height - 2);
            while (style.fontSize > 14 && style.CalcSize(content).x > text.width) style.fontSize--;
            style.Draw(text, content, false, false, false, false);
            style.fontSize = size;
            style.alignment = anchor;
            style.normal.textColor = previous;
        }
    }
}
