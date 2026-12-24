using System;
using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.UI
{
    /// <summary>Tipografía de píxeles propia: una textura y la posición de cada letra.</summary>
    [CreateAssetMenu(menuName = "DinoFight/Pixel Font")]
    public sealed class PixelFont : ScriptableObject
    {
        [Serializable]
        public struct Glyph
        {
            public char character;
            public int x, y, width, height;
            /// <summary>Píxeles por encima de la línea base superior (tildes).</summary>
            public int rise;
        }

        [SerializeField] private Texture2D texture;
        [SerializeField] private int lineHeight = 7;
        [SerializeField] private int spaceWidth = 3;
        [SerializeField] private Glyph[] glyphs = Array.Empty<Glyph>();

        [NonSerialized] private Dictionary<char, Glyph> _lookup;

        public Texture2D Texture => texture;
        public int LineHeight => lineHeight;
        public int SpaceWidth => spaceWidth;

        public bool TryGetGlyph(char character, out Glyph glyph)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<char, Glyph>();
                foreach (Glyph item in glyphs) _lookup[item.character] = item;
            }
            return _lookup.TryGetValue(char.ToUpperInvariant(character), out glyph);
        }

        public void SetData(Texture2D source, int height, int space, Glyph[] data)
        {
            texture = source;
            lineHeight = height;
            spaceWidth = space;
            glyphs = data;
            _lookup = null;
        }
    }
}
