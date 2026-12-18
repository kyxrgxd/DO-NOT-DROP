using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Depot
{
    // One static mesh for each hall. All distances in metres. Local +Z points into a wall.
    internal sealed class StationMesh
    {
        public readonly struct Paint
        {
            public readonly Color32 pigment;
            public readonly Vector2 finish;

            public Paint(int rgb, int finish = 0, float glow = 0)
            {
                pigment = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
                this.finish = new Vector2(finish, glow);
            }

            public static implicit operator Paint(int rgb) => new Paint(rgb);
            public static Paint Neon(int rgb, float glow = 1.8f) => new Paint(rgb, 0, glow);
        }

        public Quaternion frame = Quaternion.identity;
        public Vector3 origin;
        readonly List<Vector3> vertices = new List<Vector3>(32768);
        readonly List<Vector3> normals = new List<Vector3>(32768);
        readonly List<Color32> colours = new List<Color32>(32768);
        readonly List<Vector2> finish = new List<Vector2>(32768);
        readonly List<int> indices = new List<int>(49152);

        public Mesh Make(string name, bool editable = false)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetUVs(0, finish);
            mesh.SetTriangles(indices, 0);
            if (!editable) mesh.UploadMeshData(true);
            vertices.Clear();
            colours.Clear();
            normals.Clear();
            finish.Clear();
            indices.Clear();
            return mesh;
        }

        void Vertex(Vector3 point, Vector3 normal, Paint coat)
        {
            vertices.Add(origin + frame * point);
            normals.Add(normal);
            colours.Add(coat.pigment);
            finish.Add(coat.finish);
        }

        void Triangle(int a, int b, int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        public void Face(Paint coat, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int k = vertices.Count;
            Vector3 n = frame * Vector3.Cross(b - a, c - a).normalized;
            Vertex(a, n, coat);
            Vertex(b, n, coat);
            Vertex(c, n, coat);
            Vertex(d, n, coat);
            Triangle(k, k + 1, k + 2);
            Triangle(k + 2, k + 3, k);
        }

        public void Panel(Paint coat, float x, float y, float z, float w, float h, float angle = 0)
        {
            var p = new Vector3(x, y, z);
            var rot = Quaternion.AngleAxis(angle, Vector3.forward);
            var u = rot * Vector3.right * (w * .5f);
            var v = rot * Vector3.up * (h * .5f);
            Face(coat, p - u - v, p - u + v, p + u + v, p + u - v);
        }

        public void Box(Paint coat, float x, float y, float z, float w, float h, float d, float roll = 0, float pitch = 0)
        {
            Vector3 p = new Vector3(x, y, z);
            Quaternion rot = Quaternion.Euler(pitch, 0, roll);
            var u = rot * Vector3.right * (w * .5f);
            var v = rot * Vector3.up * (h * .5f);
            var t = rot * Vector3.forward * (d * .5f);
            Face(coat, p - u - v - t, p - u + v - t, p + u + v - t, p + u - v - t);
            Face(coat, p - u - v + t, p + u - v + t, p + u + v + t, p - u + v + t);
            Face(coat, p - u + v - t, p - u + v + t, p + u + v + t, p + u + v - t);
            Face(coat, p - u - v - t, p + u - v - t, p + u - v + t, p - u - v + t);
            Face(coat, p - u - v - t, p - u - v + t, p - u + v + t, p - u + v - t);
            Face(coat, p + u - v - t, p + u + v - t, p + u + v + t, p + u - v + t);
        }

        public void Disc(Paint coat, float x, float y, float z, float r, float d, int steps = 20)
        {
            Cylinder(coat, new Vector3(x, y, z - d * .5f), new Vector3(x, y, z + d * .5f), r, r, steps);
        }

        public void Oval(Paint coat, float x, float y, float z, float rx, float ry, int steps = 32)
        {
            int centre = vertices.Count;
            var normal = frame * Vector3.back;
            Vertex(new Vector3(x, y, z), normal, coat);
            for (int i = 0; i < steps; ++i)
            {
                float t = Mathf.PI * 2 * i / steps;
                Vertex(new Vector3(x + rx * Mathf.Cos(t), y + ry * Mathf.Sin(t), z), normal, coat);
                Triangle(centre, centre + 1 + (i + 1) % steps, centre + 1 + i);
            }
        }

        public void Cylinder(Paint coat, Vector3 a, Vector3 b, float ra, float rb, int steps = 12)
        {
            var axis = (b - a).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < .96f ? Vector3.up : Vector3.right).normalized;
            var v = Vector3.Cross(axis, u);
            Vector3 prev = u;
            for (int i = 1; i <= steps; ++i)
            {
                float t = Mathf.PI * 2 * i / steps;
                var cur = Mathf.Cos(t) * u + Mathf.Sin(t) * v;
                Face(coat, a + prev * ra, a + cur * ra, b + cur * rb, b + prev * rb);
                prev = cur;
            }

            int k = vertices.Count;
            for (int i = 0; i < steps; ++i)
            {
                float t = Mathf.PI * 2 * i / steps;
                var cur = Mathf.Cos(t) * u + Mathf.Sin(t) * v;
                Vertex(a + cur * ra, frame * -axis, coat);
                Vertex(b + cur * rb, frame * axis, coat);
                if (i < 2) continue;
                Triangle(k, k + 2 * i, k + 2 * i - 2);
                Triangle(k + 1, k + 2 * i - 1, k + 2 * i + 1);
            }
        }

        // Rail along a semicircular portal. The stone spandrel can fill to the ceiling.
        public void Arch(Paint coat, float spring, float r, float width, float z, float d,
            bool fill = false, float height = 4.6f, bool rear = false)
        {
            const int count = 24;
            var centre = new Vector3(0, spring, z);
            var back = new Vector3(0, 0, d);
            Vector3 prev = Vector3.right;
            for (int i = 1; i <= count; i++)
            {
                float t = i * Mathf.PI / count;
                var cur = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0);
                var a = centre + prev * r;
                var b = centre + cur * r;
                var c = fill ? new Vector3(b.x, height, z) : centre + cur * (r + width);
                var e = fill ? new Vector3(a.x, height, z) : centre + prev * (r + width);
                Face(coat, a, b, c, e);
                if (rear) Face(coat, e + back, c + back, b + back, a + back);
                Face(coat, a, a + back, b + back, b);
                if (!fill) Face(coat, e, c, c + back, e + back);
                prev = cur;
            }
        }

        // Condensed enamel lettering. Rows share geometry so signs do not use separate text renderers.
        static readonly Dictionary<char, string> Glyphs = new Dictionary<char, string>
        {
            ['0'] = "6999996",
            ['1'] = "2622227",
            ['2'] = "691248f",
            ['3'] = "e11611e",
            ['4'] = "13599f1",
            ['5'] = "f88e11e",
            ['6'] = "688e996",
            ['7'] = "f112244",
            ['8'] = "6996996",
            ['9'] = "6997116",
            ['А'] = "699f999",
            ['Б'] = "f88e99e",
            ['В'] = "e99e99e",
            ['Г'] = "f888888",
            ['Д'] = "755559f",
            ['Е'] = "f88e88f",
            ['Ё'] = "90f8e8f",
            ['Ж'] = "9996999",
            ['З'] = "e11611e",
            ['И'] = "99bbdd9",
            ['Й'] = "609bbd9",
            ['К'] = "99ae999",
            ['Л'] = "7555559",
            ['М'] = "9ff9999",
            ['Н'] = "999f999",
            ['О'] = "6999996",
            ['П'] = "f999999",
            ['Р'] = "e99e888",
            ['С'] = "6988896",
            ['Т'] = "f222222",
            ['У'] = "9997116",
            ['Ф'] = "2f999f2",
            ['Х'] = "9952599",
            ['Ц'] = "999999f",
            ['Ч'] = "9997111",
            ['Ш'] = "9999fff",
            ['Ы'] = "999dffd",
            ['Ь'] = "888e99e",
            ['Э'] = "6917116",
            ['Ю'] = "bbbfbba",
            ['Я'] = "7997359",
            ['-'] = "000f000",
            ['.'] = "0000022",
            [':'] = "0200020"
        };

        public void Label(Paint coat, string text, float x, float y, float z, float height)
        {
            float step = height / 7f;
            for (int i = 0; i < text.Length; i++)
            {
                if (!Glyphs.TryGetValue(text[i], out string glyph)) continue;
                float left = x + (5.25f * (i - (text.Length - 1) * .5f) - 2) * step;
                for (int row = 0; row < 7; row++)
                {
                    int bits = "0123456789abcdef".IndexOf(glyph[row]);
                    int start = -1;
                    for (int col = 0; col <= 4; col++)
                    {
                        if (col < 4 && (bits & (8 >> col)) != 0)
                        {
                            if (start < 0) start = col;
                            continue;
                        }
                        if (start < 0) continue;
                        Panel(coat, left + (col + start) * step * .5f, y + (3 - row) * step, z, step * (col - start), step);
                        start = -1;
                    }
                }
            }
        }
    }
}
