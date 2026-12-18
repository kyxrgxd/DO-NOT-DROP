using System;
using UnityEngine;

namespace Depot
{
    [CreateAssetMenu(menuName = "DO NOT DROP/Station style", fileName = "StationStyle")]
    public sealed class StationStyle : ScriptableObject
    {
        [Header("Lighting")]
        [Range(0, 2)] public float pendants = 1;
        [Range(0, 2)] public float ambient = 1;
        [Range(0, 1)] public float bloom = .22f;
        [Range(0, .15f)] public float fogDensity = .063f;
        public Color fog = new Color(.074f, .129f, .16f);

        [Header("Wall enamel")]
        public Color terminal = new Color32(21, 105, 88, 255);
        public Color platform = new Color32(35, 102, 118, 255);
        public Color transfer = new Color32(128, 59, 56, 255);
        public Color service = new Color32(66, 84, 109, 255);
        public Color wood = new Color32(114, 87, 66, 255);

        [Serializable]
        public struct Replacement
        {
            [Range(0, 15)] public int hall;
            public FurnitureKind kind;
            [Tooltip("Static MeshFilters and their materials. The front faces local -Z. The counter is part of the train sequence.")]
            public GameObject prefab;
        }

        [Header("Static furniture replacements")]
        [Tooltip("Each entry replaces all matching furnishings in one hall, fitting the original collision footprint.")]
        public Replacement[] replacements = Array.Empty<Replacement>();

#if UNITY_EDITOR
        [NonSerialized] internal int revision;
        void OnValidate() => revision++;
#endif

        internal int Livery(int index)
        {
            Color32 c = index switch { 0 => terminal, 1 => platform, 2 => transfer, 3 => service, _ => wood };
            return (c.r << 16) | (c.g << 8) | c.b;
        }

        public void ApplyLighting(Material material)
        {
            var linear = fog.linear;
            material.SetVector("_StationFog", new Vector4(linear.r, linear.g, linear.b, fogDensity * fogDensity * 1.442695f));
            material.SetFloat("_StationAmbient", ambient);
        }

        internal bool TryPlace(Transform hall, int index, StationMap.Fixture item)
        {
            if (item.kind == FurnitureKind.Counter || replacements == null) return false;
            foreach (var entry in replacements)
            {
                if (entry.hall != index || entry.kind != item.kind || !entry.prefab) continue;
                // Share only render data. Never execute scripts or copy colliders from
                // a decoration into either the preview or the network simulation.
                var filters = entry.prefab.GetComponentsInChildren<MeshFilter>();
                var root = entry.prefab.transform;
                Bounds bounds = default;
                Transform mount = null;
                foreach (var filter in filters)
                {
                    if (!filter.sharedMesh || !filter.TryGetComponent<MeshRenderer>(out var source) || !source.enabled) continue;
                    if (!mount)
                    {
                        mount = Station.Child(hall, entry.prefab.name, new Vector3(item.x, 0, item.z));
                        mount.localRotation = Quaternion.AngleAxis(90 * item.side, Vector3.up);
                    }
                    var part = Station.Child(mount, filter.name, root.InverseTransformPoint(filter.transform.position));
                    part.localRotation = Quaternion.Inverse(root.rotation) * filter.transform.rotation;
                    part.localScale = (root.worldToLocalMatrix * filter.transform.localToWorldMatrix).lossyScale;
                    part.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    part.gameObject.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
                    var b = filter.sharedMesh.bounds;
                    for (int j = 0; j < 8; j++)
                    {
                        var corner = b.center + new Vector3((j & 1) == 0 ? b.extents.x : -b.extents.x,
                            (j & 2) == 0 ? b.extents.y : -b.extents.y, (j & 4) == 0 ? b.extents.z : -b.extents.z);
                        var p = part.localPosition + part.localRotation * Vector3.Scale(part.localScale, corner);
                        if (mount.childCount == 1 && j == 0) bounds = new Bounds(p, Vector3.zero);
                        else bounds.Encapsulate(p);
                    }
                }
                if (!mount) return false;
                var pivot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                for (int j = 0; j < mount.childCount; j++) mount.GetChild(j).localPosition -= pivot;
                float height = item.kind switch
                {
                    FurnitureKind.Lockers => 2.43f,
                    FurnitureKind.Radio => 1.27f,
                    FurnitureKind.Cart => 1.10f,
                    FurnitureKind.Table => .79f,
                    FurnitureKind.Bench => 1.07f,
                    _ => .92f
                };
                bool across = (item.side & 1) != 0;
                mount.localScale = new Vector3((across ? item.halfZ : item.halfX) * 2 / Mathf.Max(.001f, bounds.size.x),
                    height / Mathf.Max(.001f, bounds.size.y), (across ? item.halfX : item.halfZ) * 2 / Mathf.Max(.001f, bounds.size.z));
                return true;
            }
            return false;
        }
    }
}
