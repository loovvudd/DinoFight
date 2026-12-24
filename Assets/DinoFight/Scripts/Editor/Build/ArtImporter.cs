using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DinoFight.Data;
using DinoFight.UI;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace DinoFight.EditorTools
{
    /// <summary>Configura texturas de pixel art, corta las hojas y crea animaciones y tipografía.</summary>
    internal static class ArtImporter
    {
        public const float PixelsPerUnit = 16f;

        [Serializable] private sealed class SheetInfo { public int cell; public int footRow; public ClipInfo[] clips; }
        [Serializable] private sealed class ClipInfo { public string name; public int row; public int frames; public float fps; public bool loop; }
        [Serializable] private sealed class FontInfo { public GlyphInfo[] glyphs; }
        [Serializable] private sealed class GlyphInfo { public string c; public int x, y, w, h, rise; }

        // Borde de 9 cortes (izquierda, abajo, derecha, arriba).
        private static readonly Dictionary<string, Vector4> Borders = new()
        {
            ["panel"] = Vector4.one * 12, ["panel_light"] = Vector4.one * 8, ["hud_plate"] = Vector4.one * 8, ["tag"] = Vector4.one * 4,
            ["button"] = new Vector4(8, 5, 8, 5), ["button_focus"] = new Vector4(8, 5, 8, 5),
            ["cursor"] = Vector4.one * 8, ["bar_frame"] = Vector4.one * 4, ["key"] = new Vector4(3, 6, 3, 4)
        };

        // Ancho de fotograma de cada tira de efectos.
        private static readonly Dictionary<string, int> StripWidths = new()
        {
            ["hit_light"] = 32, ["hit_heavy"] = 48, ["guard_hit"] = 32, ["parry"] = 48, ["ko"] = 96, ["dust"] = 24, ["explosion"] = 64,
            ["jump_ring"] = 32, ["sparkle"] = 40, ["poison"] = 40, ["ice_burst"] = 48, ["egg_shell"] = 40, ["shield"] = 36,
            ["water"] = 24, ["quake"] = 24, ["splash"] = 48, ["fangs"] = 48, ["rubble"] = 80, ["bolt"] = 64, ["boomerang"] = 24, ["roar"] = 80, ["frost_breath"] = 72, ["shadow"] = 48
        };

        public static void Run()
        {
            foreach (string file in Directory.GetFiles(ProjectPaths.Art + "/UI", "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                ImportSingle(file, Borders.TryGetValue(name, out Vector4 border) ? border : Vector4.zero, new Vector2(0.5f, 0.5f));
            }
            foreach (string file in Directory.GetFiles(ProjectPaths.Art + "/Items", "*.png"))
                ImportSingle(file, Vector4.zero, new Vector2(0.5f, 0.5f));
            foreach (string file in Directory.GetFiles(ProjectPaths.Art + "/Vfx", "*.png")) ImportStrip(file);
            foreach (string file in Directory.GetFiles(ProjectPaths.Characters, "*.png")) ImportCharacter(file);
            BuildFont();
        }

        public static void ImportSingle(string file, Vector4 border, Vector2 pivot)
        {
            TextureImporter importer = Prepare(file, SpriteImportMode.Single);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void ImportStrip(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            TextureImporter importer = Prepare(file, SpriteImportMode.Multiple);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            int cell = StripWidths[name];
            var pivot = name is "dust" or "rubble" ? new Vector2(0.5f, 0.2f) : new Vector2(0.5f, 0.5f);
            Slice(importer, Enumerable.Range(0, width / cell).Select(i => ($"{name}_{i:00}", new Rect(i * cell, 0, cell, height), pivot)));
        }

        private static void ImportCharacter(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file);
            var info = JsonUtility.FromJson<SheetInfo>(File.ReadAllText(Path.ChangeExtension(file, ".json")));
            TextureImporter importer = Prepare(file, SpriteImportMode.Multiple);
            importer.GetSourceTextureWidthAndHeight(out _, out int height);
            var pivot = new Vector2(0.5f, (info.cell - 1 - info.footRow) / (float)info.cell);
            var frames = new List<(string, Rect, Vector2)>();
            foreach (ClipInfo clip in info.clips)
                for (int i = 0; i < clip.frames; i++)
                    frames.Add(($"{clip.name}_{i:00}", new Rect(i * info.cell, height - (clip.row + 1) * info.cell, info.cell, info.cell), pivot));
            Slice(importer, frames);

            Dictionary<string, Sprite> sprites = AssetKit.LoadSprites(file.Replace('\\', '/')).ToDictionary(s => s.name);
            var clips = info.clips.Select(clip => new SpriteClip(
                Enum.Parse<FighterClip>(clip.name, true),
                Enumerable.Range(0, clip.frames).Select(i => sprites[$"{clip.name}_{i:00}"]).ToArray(), clip.fps, clip.loop)).ToArray();
            var set = AssetKit.LoadOrCreate<SpriteClipSet>($"{ProjectPaths.Data}/Fighters/{name}_clips.asset");
            set.SetClips(clips);
            EditorUtility.SetDirty(set);
        }

        private static TextureImporter Prepare(string file, SpriteImportMode mode)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            return importer;
        }

        private static void Slice(TextureImporter importer, IEnumerable<(string name, Rect rect, Vector2 pivot)> frames)
        {
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            Dictionary<string, GUID> known = provider.GetSpriteRects().GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);
            SpriteRect[] rects = frames.Select(frame => new SpriteRect
            {
                name = frame.name, rect = frame.rect, alignment = SpriteAlignment.Custom, pivot = frame.pivot,
                spriteID = known.TryGetValue(frame.name, out GUID id) ? id : GUID.Generate()
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
                .SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();
        }

        private static void BuildFont()
        {
            string path = ProjectPaths.Art + "/UI/font";
            var info = JsonUtility.FromJson<FontInfo>(File.ReadAllText(path + ".json"));
            var font = AssetKit.LoadOrCreate<PixelFont>(ProjectPaths.Art + "/UI/PixelFont.asset");
            font.SetData(AssetKit.Load<Texture2D>(path + ".png"), 7, 3, info.glyphs.Select(g => new PixelFont.Glyph
            {
                character = g.c[0], x = g.x, y = g.y, width = g.w, height = g.h, rise = g.rise
            }).ToArray());
            EditorUtility.SetDirty(font);
        }
    }
}
