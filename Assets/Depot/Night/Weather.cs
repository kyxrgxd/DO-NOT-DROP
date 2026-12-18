using System.Collections.Generic;
using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class NightPlatform
    {
        // Encode billboard size and animation phase once. Wind and rain advance on the GPU.
        sealed class Weather
        {
            readonly List<Vector3> centers = new List<Vector3>(4096);
            readonly List<Color32> colors = new List<Color32>(4096);
            readonly List<Vector4> corners = new List<Vector4>(4096);
            readonly List<Vector2> effect = new List<Vector2>(4096);
            readonly List<int> indices = new List<int>(6144);

            internal void Add(Vector3 position, float w, float h, int kind, float phase, int tint)
            {
                int k = centers.Count;
                var color = new Paint(tint).pigment;
                for (int j = 0; j < 4; j++)
                {
                    centers.Add(position);
                    colors.Add(color);
                    corners.Add(new Vector4(j < 2 ? -1 : 1, j == 1 || j == 2 ? 1 : -1, w, h));
                    effect.Add(new Vector2(kind, phase));
                }
                indices.Add(k);
                indices.Add(k + 1);
                indices.Add(k + 2);
                indices.Add(k);
                indices.Add(k + 2);
                indices.Add(k + 3);
            }

            internal void Lamp(Vector3 position, float size, int color)
            {
                Add(position, size, size, 0, 0, color);
                Add(position, size * 1.41f, size * .044f, 5, 0, color);
            }

            internal Mesh Make()
            {
                Add(default, .82f, .82f, 6, 0, 0x82FFF7);
                var mesh = new Mesh { name = "Condensation" };
                mesh.SetVertices(centers);
                mesh.SetColors(colors);
                mesh.SetUVs(0, corners);
                mesh.SetUVs(1, effect);
                mesh.SetTriangles(indices, 0);
                mesh.bounds = new Bounds(default, new Vector3(86, 45, 91));
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
