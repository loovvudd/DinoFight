using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DinoFight.UI
{
    /// <summary>Texto de píxeles nítido a cualquier resolución, con sombra y contorno.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PixelText : MaskableGraphic
    {
        [SerializeField] private PixelFont font;
        [SerializeField, TextArea] private string text = "TEXTO";
        [SerializeField, Min(1)] private int pixelSize = 1;
        [SerializeField] private TextAnchor alignment = TextAnchor.MiddleCenter;
        [SerializeField, Min(0)] private int letterSpacing = 1;
        [SerializeField, Min(0)] private int lineSpacing = 4;
        [SerializeField] private bool outline;
        [SerializeField] private Color outlineColor = new(0.09f, 0.07f, 0.13f, 1f);
        [SerializeField] private bool wrap;

        private static readonly Vector2Int[] OutlineOffsets =
            { new(-1, 0), new(1, 0), new(0, 1), new(0, -1), new(-1, -1), new(1, -1), new(-1, 1), new(1, 1), new(0, -2), new(-1, -2), new(1, -2) };

        public override Texture mainTexture => font != null && font.Texture != null ? font.Texture : s_WhiteTexture;

        public string Text
        {
            get => text;
            set
            {
                if (text == value) return;
                text = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            if (font == null || font.Texture == null || string.IsNullOrEmpty(text)) return;

            List<string> lines = BreakLines();
            int step = font.LineHeight + lineSpacing;
            int totalHeight = lines.Count * step - lineSpacing;
            Rect rect = rectTransform.rect;
            float top = VerticalStart(rect, totalHeight * pixelSize);

            for (int i = 0; i < lines.Count; i++)
            {
                float left = HorizontalStart(rect, Measure(lines[i]) * pixelSize);
                float y = top - i * step * pixelSize;
                if (outline)
                    foreach (Vector2Int offset in OutlineOffsets)
                        AddLine(helper, lines[i], left + offset.x * pixelSize, y + offset.y * pixelSize, WithAlpha(outlineColor));
                AddLine(helper, lines[i], left, y, color);
            }
        }

        private Color WithAlpha(Color value) => new(value.r, value.g, value.b, value.a * color.a);

        private void AddLine(VertexHelper helper, string line, float x, float top, Color tint)
        {
            float width = font.Texture.width, height = font.Texture.height;
            foreach (char character in line)
            {
                if (!font.TryGetGlyph(character, out PixelFont.Glyph glyph))
                {
                    x += (font.SpaceWidth + letterSpacing) * pixelSize;
                    continue;
                }
                float yMax = top + glyph.rise * pixelSize;
                float yMin = yMax - glyph.height * pixelSize;
                float xMax = x + glyph.width * pixelSize;
                float u0 = glyph.x / width, u1 = (glyph.x + glyph.width) / width;
                float v1 = 1f - glyph.y / height, v0 = 1f - (glyph.y + glyph.height) / height;

                int start = helper.currentVertCount;
                Color32 vertexColor = tint;
                helper.AddVert(new Vector3(x, yMin), vertexColor, new Vector2(u0, v0));
                helper.AddVert(new Vector3(x, yMax), vertexColor, new Vector2(u0, v1));
                helper.AddVert(new Vector3(xMax, yMax), vertexColor, new Vector2(u1, v1));
                helper.AddVert(new Vector3(xMax, yMin), vertexColor, new Vector2(u1, v0));
                helper.AddTriangle(start, start + 1, start + 2);
                helper.AddTriangle(start, start + 2, start + 3);
                x += (glyph.width + letterSpacing) * pixelSize;
            }
        }

        private int Measure(string line)
        {
            int width = 0;
            foreach (char character in line)
                width += (font.TryGetGlyph(character, out PixelFont.Glyph glyph) ? glyph.width : font.SpaceWidth) + letterSpacing;
            return Mathf.Max(0, width - letterSpacing);
        }

        private List<string> BreakLines()
        {
            var lines = new List<string>();
            float limit = rectTransform.rect.width / pixelSize;
            foreach (string paragraph in text.Split('\n'))
            {
                if (!wrap)
                {
                    lines.Add(paragraph);
                    continue;
                }
                string current = "";
                foreach (string word in paragraph.Split(' '))
                {
                    string candidate = current.Length == 0 ? word : current + " " + word;
                    if (current.Length > 0 && Measure(candidate) > limit)
                    {
                        lines.Add(current);
                        current = word;
                    }
                    else current = candidate;
                }
                lines.Add(current);
            }
            return lines;
        }

        private float HorizontalStart(Rect rect, float width) => ((int)alignment % 3) switch
        {
            0 => rect.xMin,
            1 => Mathf.Round(rect.center.x - width * 0.5f),
            _ => rect.xMax - width
        };

        private float VerticalStart(Rect rect, float height) => ((int)alignment / 3) switch
        {
            0 => rect.yMax,
            1 => Mathf.Round(rect.center.y + height * 0.5f),
            _ => rect.yMin + height
        };
    }
}
