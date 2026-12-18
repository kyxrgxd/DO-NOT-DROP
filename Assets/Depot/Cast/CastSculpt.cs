using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Depot
{
    // One sculpt per moving joint. Surface colour, metal and glow are vertex data,
    // so the whole cast shares one station material and a single pass per joint.
    public sealed partial class Cast
    {
        const int Brass = 0xDFA85D, Gold = 0xFFCE71, Steel = 0x8FA6A5, Bone = 0xFFEBBB;
        const int Coal = 0x151C23, Ink = 0x263645, Hide = 0x603231, Red = 0xBF392D;
        const int Rubber = 0x292329, Leather = 0xA4542D, Stitch = 0xD58245;
        const int Signal = 0xFF5126, Mint = 0x93FFF2, Badge = 0xFFDA66;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly Material enamel;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        readonly struct Section
        {
            public readonly Vector3 center;
            public readonly float width, depth;
            public readonly int dye;
            public Section(Vector3 center, float width, float depth, int dye)
            {
                this.center = center;
                this.width = width;
                this.depth = depth > 0 ? depth : width;
                this.dye = dye;
            }
        }

        static Section S(float x, float y, float z, float w, float d = 0, int dye = 0) =>
            new Section(V(x, y, z), w, d, dye);

        static Transform Joint(Transform parent, string name, Vector3 origin = default)
        {
            var tr = new GameObject(name).transform;
            tr.SetParent(parent, false);
            tr.localPosition = origin;
            return tr;
        }

        sealed class Sculpt
        {
            readonly List<Vector3> pos = new List<Vector3>();
            readonly List<Vector3> normal = new List<Vector3>();
            readonly List<int> triangles = new List<int>();
            readonly List<Color32> colors = new List<Color32>();
            readonly List<Vector2> surfaces = new List<Vector2>();

            void Add(int paint, Vector3 point, Vector3 n)
            {
                pos.Add(point);
                Shade(paint, n);
            }

            void Shade(int paint, Vector3 n)
            {
                normal.Add(n);
                float shade = .91f + .09f * n.y;
                colors.Add(new Color32((byte)((paint >> 16) * shade), (byte)((paint >> 8 & 255) * shade),
                    (byte)((paint & 255) * shade), 255));
                bool metal = paint == Brass || paint == Steel || paint == Gold || paint == Amber || paint == Honey;
                float glow = paint == Badge ? 1.65f : paint == Mint ? 1.1f : paint == Signal ? 2.45f :
                    paint == Amber ? .31f : paint == Honey ? .64f : 0;
                surfaces.Add(new Vector2(metal ? 1 : 0, glow));
            }

            void Tri(int a, int b, int c)
            {
                triangles.Add(a);
                triangles.Add(b);
                triangles.Add(c);
            }

            void Quad(int a, int b, int c, int d)
            {
                Tri(a, b, c);
                Tri(a, c, d);
            }

            // A sequence of closed cross-sections. Reuse the first vertex at the seam.
            // Derive normals after shaping so folds, dents and hollow interiors catch the light.
            public void Skin(int rows, int sides, System.Func<int, float, Vector3> point,
                System.Func<int, float, int> paint)
            {
                int start = pos.Count;
                for (int j = 0; j < rows; ++j)
                    for (int i = 0; i < sides; ++i)
                        pos.Add(point(j, i * (2 * Mathf.PI / sides)));
                for (int j = 0; j < rows; ++j)
                {
                    int row = start + j * sides;
                    for (int i = 0; i < sides; ++i)
                    {
                        int k = row + i, next = row + (i + 1) % sides;
                        Vector3 around = pos[next] - pos[row + (i + sides - 1) % sides];
                        Vector3 along = pos[j + 1 < rows ? k + sides : k] - pos[j > 0 ? k - sides : k];
                        Vector3 n = Vector3.Cross(along, around);
                        // Very small tips can be below Vector3.Normalize's epsilon.
                        Shade(paint(j, i * (2 * Mathf.PI / sides)), (10000 * n).normalized);
                        if (j > 0) Quad(k - sides, k, next, next - sides);
                    }
                }
            }

            // A fixed horizontal section for drapery, or a transported local frame
            // for crooked fingers, veins and joints. Ring colours bleed into the next row.
            public void Loft(int paint, int sides, float pleat, params Section[] rings)
            {
                bool curved = pleat < 0;
                Vector3 u = Vector3.right, v = Vector3.forward;
                Skin(rings.Length, sides, (j, a) =>
                {
                    Section r = rings[j];
                    float scale = 1;
                    if (curved && a == 0)
                    {
                        Vector3 axis = (rings[Mathf.Min(j + 1, rings.Length - 1)].center -
                            rings[Mathf.Max(j - 1, 0)].center).normalized;
                        if (j == 0 && Mathf.Abs(axis.x) > .85f) u = Vector3.up;
                        v = Vector3.Cross(u, axis).normalized;
                        u = Vector3.Cross(axis, v);
                    }
                    else if (!curved && pleat > 0)
                        scale += pleat * (Mathf.Sin(7 * a + j * .35f) + .55f * Mathf.Cos(4 * a - j * .78f));
                    return r.center + scale * (u * (Mathf.Cos(a) * r.width) + v * (Mathf.Sin(a) * r.depth));
                }, (j, a) => rings[j].dye == 0 ? paint : rings[j].dye);
            }

            public void Tendon(int paint, float width, Vector3 a, Vector3 b, Vector3 c, Vector3 tip,
                int endPaint = 0)
            {
                Loft(paint, 7, -1, new Section(a, width, 0, 0), new Section(b, width * .88f, 0, 0),
                    new Section(c, width * .63f, 0, endPaint), new Section(tip, .0007f, 0, endPaint));
            }

            // Rounded cuboid. Project a six-by-six face grid onto a smaller box
            // and offset outwards for smoothly shaded quarter-round edges.
            public void Box(int paint, Vector3 center, Vector3 size, float bevel = .008f, Vector3 tilt = default)
            {
                var rot = Quaternion.Euler(tilt);
                var half = size * .5f;
                bevel = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .96f);
                var core = half - Vector3.one * bevel;
                for (int face = 0; face < 6; face++)
                {
                    int axis = face / 2, u = (axis + 1) % 3, v = (axis + 2) % 3;
                    int sign = face % 2 == 0 ? 1 : -1;
                    int start = pos.Count;
                    for (int j = 0; j < 6; j++)
                        for (int i = 0; i < 6; i++)
                        {
                            Vector3 inner = default;
                            inner[axis] = core[axis] * sign;
                            inner[u] = core[u] * (i < 3 ? -1 : 1) * sign;
                            inner[v] = core[v] * (j < 3 ? -1 : 1);
                            Vector3 outwards = default;
                            outwards[axis] = sign;
                            outwards[u] = (i < 3 ? i - 2 : i - 3) * .5f * sign;
                            outwards[v] = (j < 3 ? j - 2 : j - 3) * .5f;
                            outwards.Normalize();
                            Add(paint, center + rot * (inner + outwards * bevel), rot * outwards);
                            if (i * j == 0) continue;
                            int k = start + j * 6 + i;
                            Quad(k - 7, k - 6, k, k - 1);
                        }
                }
            }

            public void Oval(int paint, Vector3 center, Vector3 size, Vector3 tilt = default, int sides = 16)
            {
                Quaternion rot = Quaternion.Euler(tilt);
                int start = pos.Count, rows = sides / 2;
                for (int j = 0; j <= rows; j++)
                {
                    float elevation = Mathf.PI * ((float)j / rows - .5f);
                    float radius = j == 0 || j == rows ? 0 : Mathf.Cos(elevation);
                    for (int i = 0; i < sides; i++)
                    {
                        float a = i * (2 * Mathf.PI / sides);
                        Vector3 n = V(radius * Mathf.Cos(a), Mathf.Sin(elevation), radius * Mathf.Sin(a));
                        Vector3 actual = V(n.x / size.x, n.y / size.y, n.z / size.z).normalized;
                        Add(paint, center + rot * Vector3.Scale(n, size * .5f), rot * actual);
                        if (j == 0) continue;
                        int l = start + (j - 1) * sides + i, r = start + (j - 1) * sides + (i + 1) % sides;
                        if (j < rows) Tri(l, l + sides, r + sides);
                        if (j > 1) Tri(l, r + sides, r);
                    }
                }
            }

            public void Rod(int paint, Vector3 a, Vector3 b, float radius, float end = -1, int sides = 16)
            {
                if (end < 0) end = radius;
                Vector3 axis = (b - a).normalized;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, axis);
                float slope = (radius - end) / (b - a).magnitude;
                int start = pos.Count;
                for (int i = 0; i < sides; ++i)
                {
                    float t = i * (2 * Mathf.PI / sides);
                    Vector3 rim = rot * V(Mathf.Cos(t), 0, Mathf.Sin(t));
                    var n = (rim + axis * slope).normalized;
                    Vector3 lo = a + rim * radius, hi = b + rim * end;
                    Add(paint, lo, n);
                    Add(paint, hi, n);
                    Add(paint, lo, -axis);
                    Add(paint, hi, axis);
                    int k = start + i * 4, next = start + (i + 1) % sides * 4;
                    Quad(k, k + 1, next + 1, next);
                    if (i == 0 || i == sides - 1) continue;
                    Tri(start + 2, k + 2, next + 2);
                    Tri(start + 3, next + 3, k + 3);
                }
            }

            public void Ring(int paint, Vector3 center, Vector3 axis, float radius, float wire,
                int sides = 24, int bands = 6)
            {
                int start = pos.Count;
                var frame = Quaternion.FromToRotation(Vector3.forward, axis.normalized);
                for (int i = 0; i < sides; i++)
                {
                    float a = i * (2 * Mathf.PI / sides);
                    Vector3 rim = frame * V(Mathf.Cos(a), Mathf.Sin(a), 0);
                    for (int j = 0; j < bands; j++)
                    {
                        float b = j * (2 * Mathf.PI / bands);
                        var n = rim * Mathf.Cos(b) + frame * Vector3.forward * Mathf.Sin(b);
                        Add(paint, center + rim * radius + n * wire, n);
                        int k = start + i * bands, next = start + (i + 1) % sides * bands;
                        int m = (j + 1) % bands;
                        Quad(k + j, next + j, next + m, k + m);
                    }
                }
            }

            public MeshRenderer Bake(Cast owner, Transform parent, bool casts = true)
            {
#if UNITY_EDITOR || DEPOT_TEST
                // Cast parts are authored in metres, relative to a joint. Catch accidental
                // colour-as-dimension arguments and non-finite vertices before upload.
                foreach (var vertex in pos)
                    if (!(vertex.sqrMagnitude < 16))
                        throw new System.InvalidOperationException($"Cast geometry out of range: {parent.name} / {vertex}");
#endif
                var mesh = new Mesh { name = parent.name };
                if (pos.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(pos);
                mesh.SetNormals(normal);
                mesh.SetColors(colors);
                mesh.SetUVs(0, surfaces);
                mesh.SetTriangles(triangles, 0);
                mesh.UploadMeshData(true);
                owner.meshes.Add(mesh);
                parent.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = parent.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial = owner.enamel;
                if (!casts) r.shadowCastingMode = ShadowCastingMode.Off;
                return r;
            }
        }
    }
}
