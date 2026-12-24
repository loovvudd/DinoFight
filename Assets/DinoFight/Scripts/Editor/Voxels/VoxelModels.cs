using System;
using UnityEngine;
using Random = System.Random;

namespace DinoFight.EditorTools.Voxels
{
    /// <summary>Colores de un mundo: suelo, tierra, roca y acentos.</summary>
    public sealed class BiomePalette
    {
        public Ramp Top, Soil, Rock, Leaf, Wood, Accent;

        public static readonly BiomePalette Jungle = new()
        {
            Top = new Ramp("#3c7a3a", "#4f9a3f", "#6fb845", "#97d14f"),
            Soil = new Ramp("#4a2f33", "#5f3d38", "#7a5040", "#8f634a"),
            Rock = new Ramp("#4a4658", "#605c6e", "#7d7986", "#9c98a0"),
            Leaf = new Ramp("#1f5a48", "#2f7a48", "#4a9a45", "#7cc04a"),
            Wood = new Ramp("#4a2f2c", "#6b4434", "#8a5c40", "#a87850"),
            Accent = new Ramp("#e8506a", "#ff8a5c", "#ffd05c", "#fff0b0")
        };

        public static readonly BiomePalette Volcano = new()
        {
            Top = new Ramp("#3a3040", "#4c3f4e", "#5f4f5c", "#7a6870"),
            Soil = new Ramp("#241c2c", "#302535", "#3e2f3e", "#4c3a46"),
            Rock = new Ramp("#2a2230", "#3a2e3c", "#4c3c48", "#645058"),
            Leaf = new Ramp("#3a2a30", "#4a343a", "#5c4044", "#6c4c4c"),
            Wood = new Ramp("#2c2024", "#3c2a2c", "#4c3634", "#5c423c"),
            Accent = new Ramp("#d93a1c", "#ff6a1f", "#ffa52c", "#ffe070")
        };

        public static readonly BiomePalette Glacier = new()
        {
            Top = new Ramp("#b8d8ec", "#d4eaf6", "#ecf7fc", "#ffffff"),
            Soil = new Ramp("#3a74ac", "#4f90c4", "#6cb0dc", "#94d0f0"),
            Rock = new Ramp("#4a5a7c", "#5f7296", "#7c90b0", "#a0b4cc"),
            Leaf = new Ramp("#1f4a5a", "#2c6468", "#3f7f78", "#5c9c88"),
            Wood = new Ramp("#3c3040", "#54424c", "#6c5658", "#846c66"),
            Accent = new Ramp("#6fe0f0", "#a0f0f8", "#d0fcff", "#ffffff")
        };
    }

    /// <summary>Esculturas procedurales del decorado. Cada función devuelve una rejilla lista para convertir en malla.</summary>
    public static class VoxelModels
    {
        /// <summary>Isla principal: cima plana (para combatir) y base colgante irregular.</summary>
        public static VoxelGrid Island(int width, int height, int depth, BiomePalette palette, int seed, bool glowingCracks, bool fossil)
        {
            var grid = new VoxelGrid(width, height, depth);
            for (int x = 0; x < width; x++)
            for (int z = 0; z < depth; z++)
            {
                float edgeX = Mathf.Abs(x - (width - 1) * 0.5f) / (width * 0.5f);
                float edgeZ = Mathf.Abs(z - (depth - 1) * 0.5f) / (depth * 0.5f);
                float profile = Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(edgeX, 3.2f))) * Mathf.Sqrt(Mathf.Clamp01(1f - Mathf.Pow(edgeZ, 5f) * 0.6f));
                float bumps = Mathf.PerlinNoise(x * 0.09f + seed, z * 0.13f) * 0.45f + VoxelGrid.Hash(x / 3, 0, z / 3, seed) * 0.16f;
                int thickness = Mathf.Max(6, Mathf.RoundToInt(height * Mathf.Clamp01(profile * (0.62f + bumps))));
                int turf = 3 + Mathf.RoundToInt(VoxelGrid.Hash(x / 2, 1, z / 2, seed) * 2.4f);

                for (int i = 0; i < thickness; i++)
                {
                    int y = height - 1 - i;
                    float grain = VoxelGrid.Hash(x, y, z, seed);
                    if (i < turf) grid.Set(x, y, z, palette.Top.At(i == 0 ? 0.45f + Mathf.PerlinNoise(x * 0.12f, z * 0.2f + seed) * 0.5f + (grain - 0.5f) * 0.2f : 0.5f - i * 0.12f + grain * 0.15f));
                    else
                    {
                        // Estratos horizontales con piedras incrustadas.
                        float strata = Mathf.PerlinNoise(x * 0.03f + seed, y * 0.32f);
                        bool stone = Mathf.PerlinNoise(x * 0.16f + seed * 3, y * 0.2f + z * 0.16f) > 0.7f;
                        grid.Set(x, y, z, stone ? palette.Rock.At(0.35f + grain * 0.5f) : palette.Soil.At(strata * 0.75f + grain * 0.22f));
                    }
                }
            }
            if (glowingCracks) CarveCracks(grid, palette, seed);
            if (fossil) StampFossil(grid, width / 2 - 14, height - 21);
            return grid;
        }

        private static void CarveCracks(VoxelGrid grid, BiomePalette palette, int seed)
        {
            for (int x = 0; x < grid.Width; x++)
            for (int y = 0; y < grid.Height; y++)
            for (int z = 0; z < grid.Depth; z++)
            {
                if (y > grid.Height - 6 && y < grid.Height - 1) continue;
                float vein = Mathf.Abs(Mathf.PerlinNoise(x * 0.075f + seed, y * 0.1f + z * 0.075f + seed * 2) - 0.5f);
                float limit = y == grid.Height - 1 ? 0.012f : 0.032f;
                if (vein < limit) grid.Paint(x, y, z, palette.Accent.Glow(1f - vein / limit * 0.9f));
            }
        }

        /// <summary>Esqueleto de dinosaurio asomando en la cara frontal.</summary>
        private static void StampFossil(VoxelGrid grid, int left, int bottom)
        {
            string[] rows =
            {
                "....######..................",
                "...##.#####.................",
                "...###########..............",
                "...####.#.#.##..............",
                "....#####...................",
                ".....########.#.#.#.#.......",
                ".......##.#.#.#.#.#.#.##....",
                ".......#..#.#.#.#.#....###..",
                "..........#.#.#.#........##.",
                ".........##....##.........#.",
                ".........#......#..........."
            };
            var bone = new Ramp("#c8a880", "#e6cda0", "#fff0d0");
            for (int row = 0; row < rows.Length; row++)
            for (int column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] != '#') continue;
                int x = left + column, y = bottom + rows.Length - row;
                for (int z = 0; z < grid.Depth; z++)
                {
                    if (!grid.IsSolid(x, y, z)) continue;
                    grid.Set(x, y, z, bone.At(0.4f + VoxelGrid.Hash(x, y, 0, 4) * 0.6f));
                    grid.Set(x, y, z - 1, bone.At(0.5f + VoxelGrid.Hash(x, y, 1, 4) * 0.5f));
                    break;
                }
            }
        }

        public static VoxelGrid LogPlatform(int length, BiomePalette palette, int seed)
        {
            const int radius = 3;
            var grid = new VoxelGrid(length, radius * 2, 12);
            var ring = new Ramp("#a87850", "#c89a68", "#e0bc88");
            for (int x = 0; x < length; x++)
            for (int y = 0; y < radius * 2; y++)
            for (int z = 0; z < 12; z++)
            {
                float local = (z % 6) - 2.5f;
                float distance = new Vector2(local, y - 2.5f).magnitude;
                if (distance > 3.1f) continue;
                bool end = x == 0 || x == length - 1;
                bool rope = x % 26 is 8 or 9;
                bool moss = y == radius * 2 - 1 && Mathf.PerlinNoise(x * 0.14f + seed, z * 0.3f) > 0.45f;
                Color32 color = end ? ring.At(1f - distance / 3.2f)
                    : rope ? new Ramp("#c8a468", "#e6c890").At(VoxelGrid.Hash(x, y, z, 2))
                    : moss ? palette.Top.At(0.4f + VoxelGrid.Hash(x, y, z, seed) * 0.6f)
                    : palette.Wood.At(y * 0.13f + VoxelGrid.Hash(x / 4, y, z, seed) * 0.35f);
                grid.Set(x, y, z, color);
            }
            return grid;
        }

        public static VoxelGrid SlabPlatform(int length, BiomePalette palette, int seed, bool glow, bool icicles)
        {
            const int height = 12, depth = 14, body = 5;
            var grid = new VoxelGrid(length, height, depth);
            for (int x = 0; x < length; x++)
            for (int z = 0; z < depth; z++)
            {
                int hang = icicles && z % 4 == 1 && VoxelGrid.Hash(x / 2, 0, z, seed) > 0.72f ? 2 + (int)(VoxelGrid.Hash(x / 2, 1, z, seed) * 5f) : 0;
                int thickness = body + hang + (VoxelGrid.Hash(x / 3, 2, z / 3, seed) > 0.6f ? 1 : 0);
                if (x == 0 || x == length - 1 || z == 0 || z == depth - 1) thickness = Mathf.Min(thickness, body - 1 + hang);
                for (int i = 0; i < thickness && i < height; i++)
                {
                    int y = height - 1 - i;
                    float grain = VoxelGrid.Hash(x, y, z, seed);
                    Color32 color = i < 2 ? palette.Top.At(0.85f - i * 0.4f + (grain - 0.5f) * 0.35f)
                        : icicles ? palette.Soil.At(0.45f + grain * 0.5f) : palette.Rock.At(0.6f - i * 0.08f + grain * 0.3f);
                    if (glow && i == 2 && Mathf.PerlinNoise(x * 0.2f + seed, z * 0.2f) > 0.42f) color = palette.Accent.Glow(grain);
                    grid.Set(x, y, z, color);
                }
            }
            return grid;
        }

        public static VoxelGrid BroadleafTree(BiomePalette palette, int seed)
        {
            var random = new Random(seed);
            var grid = new VoxelGrid(44, 58, 44);
            var foot = new Vector3(22, 0, 22);
            var crown = new Vector3(22 + random.Next(-4, 5), 36, 22 + random.Next(-3, 4));
            grid.Line(foot, crown, 2.4f, palette.Wood, seed);
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 1.57f + (float)random.NextDouble();
                grid.Line(foot + Vector3.up * 2, foot + new Vector3(Mathf.Cos(angle) * 6, 0, Mathf.Sin(angle) * 6), 1.4f, palette.Wood, seed + i);
            }
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.05f + (float)random.NextDouble() * 0.6f;
                float reach = i == 0 ? 0 : 8f + random.Next(4);
                var center = crown + new Vector3(Mathf.Cos(angle) * reach, random.Next(-5, 8), Mathf.Sin(angle) * reach);
                float size = 7.5f + random.Next(4);
                grid.Blob(center, new Vector3(size, size * 0.72f, size), palette.Leaf, 0.32f, seed + i);
            }
            return grid;
        }

        public static VoxelGrid Palm(BiomePalette palette, int seed)
        {
            var random = new Random(seed);
            var grid = new VoxelGrid(48, 60, 48);
            float lean = random.Next(-9, 10);
            Vector3 previous = new Vector3(24, 0, 24);
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                var next = new Vector3(24 + lean * t * t, 44 * t, 24);
                grid.Line(previous, next, 1.9f - t * 0.6f, palette.Wood, seed + i);
                previous = next;
            }
            for (int leaf = 0; leaf < 9; leaf++)
            {
                float angle = leaf * 0.698f + 0.2f;
                for (int s = 0; s < 17; s++)
                {
                    float t = s / 16f;
                    var spine = previous + new Vector3(Mathf.Cos(angle) * t * 18, 5 * Mathf.Sin(t * 2.4f) - 9 * t * t, Mathf.Sin(angle) * t * 18);
                    int half = Mathf.RoundToInt(2.4f * Mathf.Sin(t * 2.7f + 0.3f));
                    for (int w = -half; w <= half; w++)
                    {
                        var p = spine + new Vector3(-Mathf.Sin(angle) * w, -Mathf.Abs(w) * 0.6f, Mathf.Cos(angle) * w);
                        grid.Set(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Mathf.RoundToInt(p.z), palette.Leaf.At(0.85f - Mathf.Abs(w) * 0.2f - (1 - t) * 0.3f));
                    }
                }
            }
            for (int i = 0; i < 3; i++)
                grid.Blob(previous + new Vector3(Mathf.Cos(i * 2.1f) * 2.5f, -2.5f, Mathf.Sin(i * 2.1f) * 2.5f), Vector3.one * 1.9f, new Ramp("#5c3a30", "#7a5040", "#986848"), 0f, seed);
            return grid;
        }

        public static VoxelGrid Pine(BiomePalette palette, int seed)
        {
            var grid = new VoxelGrid(30, 54, 30);
            grid.Line(new Vector3(15, 0, 15), new Vector3(15, 12, 15), 1.9f, palette.Wood, seed);
            for (int y = 8; y < 53; y++)
            {
                float tier = 1f - (y - 8) % 11 / 11f;
                float radius = (1f - (y - 8) / 46f) * 9.5f * (0.62f + 0.5f * tier) + 0.8f;
                for (int x = 0; x < 30; x++)
                for (int z = 0; z < 30; z++)
                {
                    float distance = new Vector2(x - 15, z - 15).magnitude + VoxelGrid.Hash(x, y / 2, z, seed) * 1.5f;
                    if (distance > radius) continue;
                    bool snow = tier < 0.42f || y > 48;
                    grid.Set(x, y, z, snow ? palette.Top.At(0.4f + VoxelGrid.Hash(x, y, z, seed) * 0.6f) : palette.Leaf.At(tier * 0.35f + VoxelGrid.Hash(x, y, z, seed) * 0.5f));
                }
            }
            return grid;
        }

        public static VoxelGrid DeadTree(BiomePalette palette, int seed)
        {
            var random = new Random(seed);
            var grid = new VoxelGrid(36, 44, 24);
            var top = new Vector3(18 + random.Next(-3, 4), 30, 12);
            grid.Line(new Vector3(18, 0, 12), top, 2f, palette.Wood, seed);
            for (int i = 0; i < 6; i++)
            {
                float height = 12 + i * 3.5f, sign = i % 2 == 0 ? 1 : -1;
                var from = Vector3.Lerp(new Vector3(18, 0, 12), top, height / 30f);
                var elbow = from + new Vector3(sign * (5 + random.Next(4)), 4, random.Next(-4, 5));
                grid.Line(from, elbow, 1.1f, palette.Wood, seed + i);
                grid.Line(elbow, elbow + new Vector3(sign * 2, 6, 0), 0.8f, palette.Wood, seed + i);
            }
            return grid;
        }

        public static VoxelGrid Rock(BiomePalette palette, int seed, bool mossy)
        {
            var random = new Random(seed);
            var grid = new VoxelGrid(26, 18, 22);
            grid.Blob(new Vector3(12, 5, 11), new Vector3(9, 8 + random.Next(4), 8), palette.Rock, 0.3f, seed);
            grid.Blob(new Vector3(18, 3, 9), new Vector3(6, 5, 6), palette.Rock, 0.3f, seed + 1);
            if (!mossy) return grid;
            for (int x = 0; x < 26; x++)
            for (int z = 0; z < 22; z++)
            for (int y = 17; y >= 0; y--)
            {
                if (!grid.IsSolid(x, y, z)) continue;
                if (VoxelGrid.Hash(x / 3, 0, z / 3, seed) > 0.35f) grid.Paint(x, y, z, palette.Top.At(0.4f + VoxelGrid.Hash(x, y, z, seed) * 0.6f));
                break;
            }
            return grid;
        }

        public static VoxelGrid Fern(BiomePalette palette, int seed)
        {
            var grid = new VoxelGrid(28, 16, 28);
            for (int leaf = 0; leaf < 8; leaf++)
            {
                float angle = leaf * 0.785f + seed;
                for (int s = 0; s < 14; s++)
                {
                    float t = s / 13f;
                    float x = 14 + Mathf.Cos(angle) * t * 12, z = 14 + Mathf.Sin(angle) * t * 12, y = 13 * Mathf.Sin(t * 2.5f) * 0.85f;
                    int half = s % 2 == 0 ? Mathf.RoundToInt(2.6f * (1 - t)) : 0;
                    for (int w = -half; w <= half; w++)
                        grid.Set(Mathf.RoundToInt(x - Mathf.Sin(angle) * w), Mathf.RoundToInt(y), Mathf.RoundToInt(z + Mathf.Cos(angle) * w), palette.Leaf.At(0.35f + t * 0.6f));
                }
            }
            return grid;
        }

        public static VoxelGrid Flowers(BiomePalette palette, int seed)
        {
            var grid = new VoxelGrid(16, 10, 10);
            for (int i = 0; i < 9; i++)
            {
                int x = 1 + (int)(VoxelGrid.Hash(i, 0, 0, seed) * 13), z = 1 + (int)(VoxelGrid.Hash(i, 1, 0, seed) * 7), h = 2 + (int)(VoxelGrid.Hash(i, 2, 0, seed) * 5);
                for (int y = 0; y < h; y++) grid.Set(x, y, z, palette.Leaf.At(0.5f + y * 0.08f));
                if (i % 3 == 0) continue;
                Color32 petal = palette.Accent.At(VoxelGrid.Hash(i, 3, 0, seed) * 0.7f);
                foreach (Vector3Int o in new[] { Vector3Int.left, Vector3Int.right, Vector3Int.forward, Vector3Int.back }) grid.Set(x + o.x, h, z + o.z, petal);
                grid.Set(x, h, z, palette.Accent.At(0.99f));
            }
            return grid;
        }

        /// <summary>Columnas hexagonales de basalto, con vetas de lava opcionales.</summary>
        public static VoxelGrid BasaltColumns(BiomePalette palette, int seed, bool glow)
        {
            var grid = new VoxelGrid(36, 52, 24);
            for (int x = 0; x < 36; x++)
            for (int z = 0; z < 24; z++)
            {
                int column = x / 6, row = (z + column % 2 * 3) / 6;
                float centered = 1f - Mathf.Abs(column - 2.5f) / 4f;
                int height = (int)(52 * centered * (0.45f + VoxelGrid.Hash(column, row, 0, seed) * 0.55f));
                bool seam = x % 6 == 0 || (z + column % 2 * 3) % 6 == 0;
                for (int y = 0; y < height; y++)
                {
                    float grain = VoxelGrid.Hash(x, y / 4, z, seed);
                    if (seam && y == height - 1) continue;
                    Color32 color = y >= height - 2 ? palette.Top.At(0.6f + grain * 0.4f) : palette.Rock.At(seam ? 0.05f : 0.3f + grain * 0.45f);
                    if (glow && seam && y < height * 0.4f && VoxelGrid.Hash(column, row, y / 6, seed) > 0.55f) color = palette.Accent.Glow(1f - y / (height * 0.4f));
                    grid.Set(x, y, z, color);
                }
            }
            return grid;
        }

        public static VoxelGrid Crystal(BiomePalette palette, int seed)
        {
            var grid = new VoxelGrid(28, 38, 20);
            for (int i = 0; i < 6; i++)
            {
                float lean = (i - 2.5f) * 0.32f;
                int height = 34 - Mathf.Abs(i * 2 - 5) * 5 - (int)(VoxelGrid.Hash(i, 0, 0, seed) * 6);
                for (int y = 0; y < height; y++)
                {
                    float radius = y > height - 7 ? (height - y) * 0.38f : 2.6f;
                    float cx = 14 + (i - 2.5f) * 2.2f + lean * y * 0.6f, cz = 10 + (i % 3 - 1) * 3;
                    for (int x = -3; x <= 3; x++)
                    for (int z = -3; z <= 3; z++)
                        if (Mathf.Abs(x) + Mathf.Abs(z) <= radius + 0.4f)
                            grid.Set(Mathf.RoundToInt(cx) + x, y, Mathf.RoundToInt(cz) + z, x + z > 0 ? palette.Soil.At(0.5f + y * 0.014f) : palette.Accent.At(0.2f + y * 0.02f));
                }
            }
            return grid;
        }

        /// <summary>Cordillera lejana: relieve de cumbres con nieve o vetas según el bioma.</summary>
        public static VoxelGrid Mountains(int width, int height, int depth, Ramp body, Ramp cap, float capStart, int seed)
        {
            var grid = new VoxelGrid(width, height, depth);
            for (int x = 0; x < width; x++)
            for (int z = 0; z < depth; z++)
            {
                float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.045f + seed, z * 0.05f + seed) * 2f - 1f);
                float detail = Mathf.PerlinNoise(x * 0.16f + seed, z * 0.16f) * 0.3f;
                float falloff = 1f - Mathf.Pow(Mathf.Abs(z / (float)depth - 0.6f) * 1.6f, 2f);
                int top = Mathf.RoundToInt(height * Mathf.Clamp01((ridge * ridge * 0.78f + detail) * falloff));
                for (int y = Mathf.Max(0, top - 14); y < top; y++)
                {
                    float level = y / (float)height + (VoxelGrid.Hash(x / 2, 0, z, seed) - 0.5f) * 0.14f;
                    float grain = VoxelGrid.Hash(x, y, z, seed);
                    grid.Set(x, y, z, level > capStart ? cap.At(0.3f + grain * 0.7f) : body.At(level * 0.9f + grain * 0.25f));
                }
            }
            return grid;
        }

        /// <summary>Volcán con cráter encendido y ríos de lava por la cara visible.</summary>
        public static VoxelGrid VolcanoCone(BiomePalette palette, int seed, bool active)
        {
            const int size = 96, height = 62;
            var grid = new VoxelGrid(size, height, size / 2);
            for (int x = 0; x < size; x++)
            for (int z = 0; z < size / 2; z++)
            {
                float dx = x - size / 2f, dz = z - size / 4f - 8;
                float distance = Mathf.Sqrt(dx * dx + dz * dz * 1.7f) + (Mathf.PerlinNoise(x * 0.14f, z * 0.14f + seed) - 0.5f) * 7f;
                int top = Mathf.RoundToInt(height * Mathf.Pow(Mathf.Clamp01(1f - (distance - 8f) / 40f), 1.45f));
                bool crater = distance < 7f;
                if (crater) top = height - 7;
                float angle = Mathf.Atan2(dz, dx);
                float stream = Mathf.Abs(Mathf.Sin(angle * 2.5f + Mathf.PerlinNoise(distance * 0.09f, seed) * 3.4f));
                bool lava = active && (crater || dz < 2f && stream < 0.13f && distance < 40f);
                for (int y = Mathf.Max(0, top - 16); y < top; y++)
                {
                    float grain = VoxelGrid.Hash(x, y / 2, z, seed);
                    bool surface = y >= top - 3;
                    grid.Set(x, y, z, lava && surface ? palette.Accent.Glow(0.25f + grain * 0.6f + (crater ? 0.3f : 0f)) : palette.Rock.At(y / (float)height * 0.7f + grain * 0.35f));
                }
            }
            return grid;
        }

        public static VoxelGrid Cloud(Ramp ramp, int seed)
        {
            var grid = new VoxelGrid(44, 14, 18);
            var random = new Random(seed);
            for (int i = 0; i < 6; i++)
                grid.Blob(new Vector3(8 + i * 5.5f, 5 + random.Next(4), 9), new Vector3(7, 4 + random.Next(3), 6), ramp, 0.12f, seed + i);
            for (int x = 0; x < 44; x++)
            for (int z = 0; z < 18; z++)
            for (int y = 0; y < 3; y++) grid.Clear(x, y, z);
            return grid;
        }

        public static VoxelGrid Ribcage(int seed)
        {
            var bone = new Ramp("#b89878", "#dcc09a", "#f6e6c4", "#fff6de");
            var grid = new VoxelGrid(52, 28, 26);
            grid.Line(new Vector3(2, 14, 13), new Vector3(26, 24, 13), 1.8f, bone, seed);
            grid.Line(new Vector3(26, 24, 13), new Vector3(50, 15, 13), 1.8f, bone, seed);
            for (int rib = 0; rib < 6; rib++)
            {
                float x = 9 + rib * 6.4f, crest = 20 + 4 * Mathf.Sin(rib / 5f * Mathf.PI);
                for (int s = 0; s <= 20; s++)
                {
                    float angle = s / 20f * 2.5f;
                    float spread = 10.5f * Mathf.Sin(angle), y = crest * (0.5f + 0.5f * Mathf.Cos(angle * 1.22f));
                    foreach (int sign in new[] { -1, 1 })
                        for (int w = 0; w < 2; w++)
                            grid.Set((int)x + w, Mathf.RoundToInt(y), 13 + sign * Mathf.RoundToInt(spread), bone.At(0.4f + VoxelGrid.Hash(s, rib, w, seed) * 0.5f));
                }
            }
            return grid;
        }

        /// <summary>Nido con huevos, guiño a cómo reaparecen los luchadores.</summary>
        public static VoxelGrid Nest(int seed)
        {
            var grid = new VoxelGrid(24, 13, 22);
            var straw = new Ramp("#7a5430", "#a87c40", "#cfa458", "#e8c878");
            for (int x = 0; x < 24; x++)
            for (int z = 0; z < 22; z++)
            {
                float distance = new Vector2(x - 11.5f, z - 10.5f).magnitude;
                int height = distance is < 11 and > 7 ? 5 : distance <= 7 ? 2 : 0;
                for (int y = 0; y < height; y++) grid.Set(x, y, z, straw.At(VoxelGrid.Hash(x, y, z / 2, seed)));
            }
            string[][] eggs = { new[] { "#d8b080", "#fff1d0", "#ffffff" }, new[] { "#4d92bc", "#e8f6ff", "#ffffff" }, new[] { "#b84c4c", "#ffeae0", "#ffffff" } };
            for (int i = 0; i < 3; i++)
                grid.Blob(new Vector3(7.5f + i * 4, 6 + i % 2, 10 + (i % 2) * 3), new Vector3(2.9f, 4f, 2.9f), new Ramp(eggs[i]), 0f, seed + i);
            return grid;
        }

        public static VoxelGrid Igloo(BiomePalette palette, int seed)
        {
            var grid = new VoxelGrid(34, 18, 30);
            for (int x = 0; x < 34; x++)
            for (int y = 0; y < 18; y++)
            for (int z = 0; z < 30; z++)
            {
                float distance = new Vector3((x - 17) / 14f, y / 14.5f, (z - 17) / 12f).magnitude;
                bool tunnel = Mathf.Abs(x - 17) < 5 && z < 10 && new Vector2(x - 17, y).magnitude < 6.2f;
                if (distance > 1f && !tunnel) continue;
                bool hollow = Mathf.Abs(x - 17) < 4 && z < 9 && new Vector2(x - 17, y).magnitude < 4.2f;
                if (hollow) continue;
                bool joint = y % 4 == 0 || (x + z + y / 4 * 3) % 7 == 0;
                grid.Set(x, y, z, z == 9 && tunnel ? new Color32(44, 62, 104, 255) : joint ? palette.Soil.At(0.9f) : palette.Top.At(0.35f + VoxelGrid.Hash(x / 3, y / 4, z / 3, seed) * 0.6f));
            }
            return grid;
        }

        public static VoxelGrid Meteor(int seed)
        {
            var grid = new VoxelGrid(16, 16, 16);
            grid.Blob(Vector3.one * 7.5f, Vector3.one * 7f, BiomePalette.Volcano.Rock, 0.22f, seed);
            for (int x = 0; x < 16; x++)
            for (int y = 0; y < 16; y++)
            for (int z = 0; z < 16; z++)
                if (Mathf.PerlinNoise(x * 0.3f + z * 0.21f, y * 0.3f + seed) > 0.56f) grid.Paint(x, y, z, BiomePalette.Volcano.Accent.Glow(VoxelGrid.Hash(x, y, z, seed)));
            return grid;
        }

        public static VoxelGrid Icicle(int seed)
        {
            var grid = new VoxelGrid(12, 26, 12);
            for (int y = 0; y < 26; y++)
            for (int x = 0; x < 12; x++)
            for (int z = 0; z < 12; z++)
            {
                float radius = y / 25f * 4.6f + 0.5f;
                if (Mathf.Abs(x - 5.5f) + Mathf.Abs(z - 5.5f) * 0.9f > radius + VoxelGrid.Hash(x, y / 3, z, seed) * 0.8f) continue;
                grid.Set(x, y, z, x < 5 ? BiomePalette.Glacier.Accent.At(0.3f + y * 0.02f) : BiomePalette.Glacier.Soil.At(0.4f + y * 0.02f));
            }
            return grid;
        }
    }
}
