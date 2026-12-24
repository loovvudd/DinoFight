using System.Collections.Generic;
using UnityEngine;

namespace DinoFight.EditorTools.Voxels
{
    /// <summary>Rampa de colores del mismo material, de oscuro a claro.</summary>
    public readonly struct Ramp
    {
        private readonly Color32[] _colors;

        public Ramp(params string[] hex)
        {
            _colors = new Color32[hex.Length];
            for (int i = 0; i < hex.Length; i++)
            {
                ColorUtility.TryParseHtmlString(hex[i], out Color color);
                _colors[i] = color;
            }
        }

        public Color32 At(float value) =>
            _colors[Mathf.Clamp(Mathf.FloorToInt(value * _colors.Length), 0, _colors.Length - 1)];

        /// <summary>Alfa 0 = el sombreador lo trata como material que brilla.</summary>
        public Color32 Glow(float value)
        {
            Color32 color = At(value);
            color.a = 0;
            return color;
        }
    }

    /// <summary>Rejilla de cubos de color con primitivas para esculpir.</summary>
    public sealed class VoxelGrid
    {
        private readonly Color32[] _colors;
        private readonly bool[] _solid;

        public int Width { get; }
        public int Height { get; }
        public int Depth { get; }

        public VoxelGrid(int width, int height, int depth)
        {
            Width = width;
            Height = height;
            Depth = depth;
            _colors = new Color32[width * height * depth];
            _solid = new bool[_colors.Length];
        }

        public bool IsSolid(int x, int y, int z) => Inside(x, y, z) && _solid[Index(x, y, z)];
        public Color32 ColorAt(int x, int y, int z) => _colors[Index(x, y, z)];

        public void Set(int x, int y, int z, Color32 color)
        {
            if (!Inside(x, y, z)) return;
            int index = Index(x, y, z);
            _solid[index] = true;
            _colors[index] = color;
        }

        public void Paint(int x, int y, int z, Color32 color)
        {
            if (IsSolid(x, y, z)) _colors[Index(x, y, z)] = color;
        }

        public void Clear(int x, int y, int z)
        {
            if (Inside(x, y, z)) _solid[Index(x, y, z)] = false;
        }

        /// <summary>Elipsoide irregular; la rampa se aclara hacia arriba.</summary>
        public void Blob(Vector3 center, Vector3 radius, Ramp ramp, float roughness, int seed)
        {
            for (int y = Mathf.FloorToInt(center.y - radius.y - 1); y <= center.y + radius.y + 1; y++)
            for (int z = Mathf.FloorToInt(center.z - radius.z - 1); z <= center.z + radius.z + 1; z++)
            for (int x = Mathf.FloorToInt(center.x - radius.x - 1); x <= center.x + radius.x + 1; x++)
            {
                var p = new Vector3((x - center.x) / radius.x, (y - center.y) / radius.y, (z - center.z) / radius.z);
                float noise = Hash(x / 2, y / 2, z / 2, seed) * roughness;
                if (p.magnitude + noise > 1f) continue;
                float tone = 0.45f + p.y * 0.4f + (Hash(x, y, z, seed + 9) - 0.5f) * 0.45f;
                Set(x, y, z, ramp.At(tone));
            }
        }

        public void Line(Vector3 from, Vector3 to, float radius, Ramp ramp, int seed)
        {
            int steps = Mathf.CeilToInt((to - from).magnitude * 1.5f) + 1;
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = Vector3.Lerp(from, to, i / (float)steps);
                int r = Mathf.CeilToInt(radius);
                for (int y = -r; y <= r; y++)
                for (int z = -r; z <= r; z++)
                for (int x = -r; x <= r; x++)
                {
                    if (new Vector3(x, y, z).magnitude > radius) continue;
                    int px = Mathf.RoundToInt(p.x) + x, py = Mathf.RoundToInt(p.y) + y, pz = Mathf.RoundToInt(p.z) + z;
                    Set(px, py, pz, ramp.At(0.3f + 0.5f * Hash(px, py, pz, seed) - x * 0.06f));
                }
            }
        }

        public static float Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        private bool Inside(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < Width && y < Height && z < Depth;
        private int Index(int x, int y, int z) => x + Width * (y + Height * z);
    }

    /// <summary>Convierte una rejilla en malla, uniendo caras contiguas del mismo color.</summary>
    public static class VoxelMesher
    {
        /// <param name="pivot">Punto de la rejilla (0-1) que queda en el origen.</param>
        public static Mesh Build(VoxelGrid grid, float voxelSize, Vector3 pivot, bool skipBack = false)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            int[] size = { grid.Width, grid.Height, grid.Depth };
            var origin = new Vector3(size[0] * pivot.x, size[1] * pivot.y, size[2] * pivot.z);

            for (int axis = 0; axis < 3; axis++)
            for (int side = -1; side <= 1; side += 2)
            {
                if (skipBack && axis == 2 && side == 1) continue;
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                var mask = new Color32?[size[u] * size[v]];
                var cell = new int[3];
                for (int slice = 0; slice < size[axis]; slice++)
                {
                    FillMask(grid, mask, cell, axis, side, slice, u, v, size);
                    EmitQuads(mask, axis, side, slice, u, v, size, origin, voxelSize, vertices, normals, colors, triangles);
                }
            }

            var mesh = new Mesh { indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void FillMask(VoxelGrid grid, Color32?[] mask, int[] cell, int axis, int side, int slice, int u, int v, int[] size)
        {
            for (int b = 0; b < size[v]; b++)
            for (int a = 0; a < size[u]; a++)
            {
                cell[axis] = slice;
                cell[u] = a;
                cell[v] = b;
                bool solid = grid.IsSolid(cell[0], cell[1], cell[2]);
                Color32 color = solid ? grid.ColorAt(cell[0], cell[1], cell[2]) : default;
                cell[axis] += side;
                mask[a + b * size[u]] = solid && !grid.IsSolid(cell[0], cell[1], cell[2]) ? color : null;
            }
        }

        private static void EmitQuads(Color32?[] mask, int axis, int side, int slice, int u, int v, int[] size, Vector3 origin,
            float voxelSize, List<Vector3> vertices, List<Vector3> normals, List<Color32> colors, List<int> triangles)
        {
            int columns = size[u], rows = size[v];
            for (int b = 0; b < rows; b++)
            for (int a = 0; a < columns; a++)
            {
                Color32? color = mask[a + b * columns];
                if (color == null) continue;

                int width = 1;
                while (a + width < columns && Same(mask[a + width + b * columns], color)) width++;
                int height = 1;
                while (b + height < rows && RowMatches(mask, a, b + height, width, columns, color)) height++;
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++) mask[a + x + (b + y) * columns] = null;

                Vector3 corner = Vector3.zero, du = Vector3.zero, dv = Vector3.zero, normal = Vector3.zero;
                corner[axis] = slice + (side > 0 ? 1 : 0);
                corner[u] = a;
                corner[v] = b;
                du[u] = width;
                dv[v] = height;
                normal[axis] = side;

                int start = vertices.Count;
                vertices.Add((corner - origin) * voxelSize);
                vertices.Add((corner + du - origin) * voxelSize);
                vertices.Add((corner + du + dv - origin) * voxelSize);
                vertices.Add((corner + dv - origin) * voxelSize);
                for (int i = 0; i < 4; i++)
                {
                    normals.Add(normal);
                    colors.Add(color.Value);
                }
                if (side > 0) triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                else triangles.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            }
        }

        private static bool RowMatches(Color32?[] mask, int a, int b, int width, int columns, Color32? color)
        {
            for (int x = 0; x < width; x++)
                if (!Same(mask[a + x + b * columns], color)) return false;
            return true;
        }

        private static bool Same(Color32? a, Color32? b) =>
            a.HasValue && b.HasValue && a.Value.r == b.Value.r && a.Value.g == b.Value.g && a.Value.b == b.Value.b && a.Value.a == b.Value.a;
    }
}
