using System.Collections.Generic;
using UnityEngine;

namespace QuantumRoom.EditorTools
{
    /// <summary>
    /// Zlewa prymitywy postaci (kapsuły, kule, wybrane pudełka) o tym samym materiale w jedną gładką siatkę:
    /// pole odległości z miękką sumą, a z niego powierzchnia metodą „surface nets”. Znika efekt manekina
    /// z osobnych kapsuł, a materiał dostaje fałdy.
    /// </summary>
    internal static class BodyMesher
    {
        internal sealed class Options
        {
            public float Voxel = 0.012f;
            /// <summary>Jak szeroko zlewają się sąsiednie bryły (m).</summary>
            public float Blend = 0.03f;
            /// <summary>Głębokość fałd / nierówności (m).</summary>
            public float Wrinkle;
            public float WrinkleFrequency = 16f;
        }

        private struct Shape
        {
            public Vector3 Center, Half;
            public Quaternion Inverse;
            public PrimitiveType Type;
            public float Reach;
        }

        internal static void Merge(Transform body, Material material, string name, Options o)
        {
            var shapes = new List<Shape>();
            var bounds = new Bounds();
            foreach (var filter in body.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.transform.parent != body || filter.GetComponent<Renderer>().sharedMaterial != material) continue;
                if (!TryShape(filter, out var shape)) continue;
                if (shapes.Count == 0) bounds = new Bounds(shape.Center, Vector3.zero);
                bounds.Encapsulate(new Bounds(shape.Center, Vector3.one * (2f * shape.Reach)));
                shapes.Add(shape);
                Object.DestroyImmediate(filter.gameObject);
            }
            if (shapes.Count == 0) return;

            bounds.Expand(o.Voxel * 4f + o.Wrinkle * 2f);
            var mesh = Polygonize(p => Distance(p, shapes, o), bounds, o.Voxel);
            mesh.name = name + "_Mesh";

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(body, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>Płaskie dodatki (krawat, guziki, naszywki, oczy) zostają osobno; z pudełek zlewamy tylko te części.</summary>
        private static bool IsSoftBox(string name) =>
            name.StartsWith("Shoe") || name.StartsWith("Coat") || name == "Nose";

        private static bool TryShape(MeshFilter filter, out Shape shape)
        {
            shape = default;
            string mesh = filter.sharedMesh.name;
            if (mesh.StartsWith("Capsule")) shape.Type = PrimitiveType.Capsule;
            else if (mesh.StartsWith("Sphere")) shape.Type = PrimitiveType.Sphere;
            else if (mesh.StartsWith("Cube") && IsSoftBox(filter.name)) shape.Type = PrimitiveType.Cube;
            else return false;
            if (filter.name.StartsWith("Button")) return false; // guziki zostają osobno

            var t = filter.transform;
            shape.Center = t.localPosition;
            shape.Inverse = Quaternion.Inverse(t.localRotation);
            Vector3 s = t.localScale;
            shape.Half = shape.Type == PrimitiveType.Capsule ? new Vector3(s.x / 2f, s.y, s.z / 2f) : s / 2f;
            shape.Reach = shape.Half.magnitude;
            return true;
        }

        private static float Distance(Vector3 p, List<Shape> shapes, Options o)
        {
            float d = 1f;
            for (int i = 0; i < shapes.Count; i++)
            {
                float far = Vector3.Distance(p, shapes[i].Center) - shapes[i].Reach;
                if (far > d + o.Blend) continue; // za daleko, żeby wpłynąć na wynik
                float e = ShapeDistance(p, shapes[i]);
                float h = Mathf.Max(o.Blend - Mathf.Abs(d - e), 0f) / o.Blend;
                d = Mathf.Min(d, e) - h * h * o.Blend * 0.25f;
            }
            if (o.Wrinkle > 0f && Mathf.Abs(d) < 0.05f)
            {
                // Fałdy: grzbiety szumu wyciągnięte w poprzek
                float f = o.WrinkleFrequency;
                float n = Mathf.PerlinNoise(p.x * f * 0.6f + p.z * f * 0.5f + 31f, p.y * f * 1.3f + p.z * f * 0.8f + 17f);
                float m = Mathf.PerlinNoise(p.x * f * 1.9f + 5f, (p.y + p.z) * f * 1.6f + 43f);
                d += o.Wrinkle * ((1f - Mathf.Abs(2f * n - 1f)) * 1.3f + 0.5f * m - 0.9f);
            }
            return d;
        }

        private static float ShapeDistance(Vector3 p, Shape s)
        {
            Vector3 q = s.Inverse * (p - s.Center);
            if (s.Type == PrimitiveType.Cube)
            {
                float round = Mathf.Min(0.03f, 0.8f * Mathf.Min(s.Half.x, Mathf.Min(s.Half.y, s.Half.z)));
                var a = new Vector3(Mathf.Abs(q.x) - s.Half.x + round, Mathf.Abs(q.y) - s.Half.y + round, Mathf.Abs(q.z) - s.Half.z + round);
                return Vector3.Max(a, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(a.x, Mathf.Max(a.y, a.z)), 0f) - round;
            }

            Vector3 r = s.Half;
            if (s.Type == PrimitiveType.Capsule)
            {
                float cap = Mathf.Max(r.x, r.z), straight = Mathf.Max(0f, r.y - cap);
                q.y -= Mathf.Clamp(q.y, -straight, straight);
                r.y = Mathf.Min(cap, r.y);
            }
            // Przybliżona odległość od elipsoidy
            var k = new Vector3(q.x / r.x, q.y / r.y, q.z / r.z);
            float k0 = k.magnitude, k1 = new Vector3(k.x / r.x, k.y / r.y, k.z / r.z).magnitude;
            return k1 < 1e-5f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1f) / k1;
        }

        // ───────────── Surface nets ─────────────

        private static Mesh Polygonize(System.Func<Vector3, float> field, Bounds bounds, float voxel)
        {
            int nx = Mathf.CeilToInt(bounds.size.x / voxel) + 1, ny = Mathf.CeilToInt(bounds.size.y / voxel) + 1, nz = Mathf.CeilToInt(bounds.size.z / voxel) + 1;
            Vector3 min = bounds.min;
            var values = new float[nx * ny * nz];
            int At(int x, int y, int z) => x + nx * (y + ny * z);
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        values[At(x, y, z)] = field(min + new Vector3(x, y, z) * voxel);

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var cell = new int[values.Length];
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int id = At(x, y, z);
                        cell[id] = -1;
                        Vector3 sum = Vector3.zero;
                        int crossings = 0;
                        for (int c = 0; c < 8; c++)
                            for (int axis = 0; axis < 3; axis++)
                            {
                                if ((c & (1 << axis)) != 0) continue;
                                int e = c | (1 << axis);
                                float a = values[At(x + (c & 1), y + ((c >> 1) & 1), z + (c >> 2))];
                                float b = values[At(x + (e & 1), y + ((e >> 1) & 1), z + (e >> 2))];
                                if (a < 0f == b < 0f) continue;
                                var p = new Vector3(c & 1, (c >> 1) & 1, c >> 2);
                                p[axis] += a / (a - b);
                                sum += p;
                                crossings++;
                            }
                        if (crossings == 0) continue;
                        Vector3 v = min + (new Vector3(x, y, z) + sum / crossings) * voxel;
                        cell[id] = vertices.Count;
                        vertices.Add(v);
                        float h = voxel * 0.5f;
                        normals.Add(new Vector3(
                            field(v + Vector3.right * h) - field(v - Vector3.right * h),
                            field(v + Vector3.up * h) - field(v - Vector3.up * h),
                            field(v + Vector3.forward * h) - field(v - Vector3.forward * h)).normalized);
                    }

            var triangles = new List<int>();
            void Tri(int a, int b, int c)
            {
                bool front = Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]), normals[a] + normals[b] + normals[c]) >= 0f;
                triangles.Add(a);
                triangles.Add(front ? b : c);
                triangles.Add(front ? c : b);
            }
            int[] step = { 1, nx, nx * ny };
            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        int id = At(x, y, z);
                        for (int axis = 0; axis < 3; axis++)
                        {
                            if (values[id] < 0f == values[id + step[axis]] < 0f) continue;
                            int u = step[(axis + 1) % 3], w = step[(axis + 2) % 3];
                            int a = cell[id], b = cell[id - u], c = cell[id - u - w], d = cell[id - w];
                            if (a < 0 || b < 0 || c < 0 || d < 0) continue;
                            Tri(a, b, c);
                            Tri(a, c, d);
                        }
                    }

            var mesh = new Mesh();
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
