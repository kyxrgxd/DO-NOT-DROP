using UnityEngine;

namespace Depot
{
    // A serialized handle for one existing slot. The mesh remains part of its
    // hall at runtime, so authoring adds no renderers or physics components.
    [DisallowMultipleComponent, AddComponentMenu("")]
    public sealed class FurnitureAnchor : MonoBehaviour
    {
        [SerializeField, HideInInspector] internal int room;
        [SerializeField, HideInInspector] internal int slot;

        internal bool Valid => (uint)room < StationMap.Halls.Length &&
            (uint)slot < StationMap.Halls[room].defaults.Length &&
            StationMap.Halls[room].defaults[slot].kind != FurnitureKind.Counter;

        internal StationMap.Fixture Read()
        {
            var p = transform.localPosition;
            int side = Mathf.RoundToInt(transform.localEulerAngles.y / 90f) & 3;
            return new StationMap.Fixture(StationMap.Halls[room].defaults[slot].kind, p.x, p.z, side);
        }

#if UNITY_EDITOR
        internal void Align(StationMap.Fixture item)
        {
            var p = new Vector3(item.x,0,item.z);
            var rotation = Quaternion.AngleAxis(90*item.side,Vector3.up);
            if (transform.localPosition!=p) transform.localPosition = p;
            if (transform.localRotation!=rotation) transform.localRotation = rotation;
            if (transform.localScale!=Vector3.one) transform.localScale = Vector3.one;
            transform.hasChanged = false;
        }

        void OnDrawGizmosSelected()
        {
            if (!Valid || !transform.parent) return;
            var item = Read();
            var oldMatrix = Gizmos.matrix;
            var oldColor = Gizmos.color;
            Gizmos.matrix = transform.parent.localToWorldMatrix;
            Gizmos.color = new Color(.26f,1,.75f);
            var p = new Vector3(item.x,.035f,item.z);
            Gizmos.DrawWireCube(p,new Vector3(item.halfX*2,.07f,item.halfZ*2));
            Gizmos.DrawLine(p,p+Quaternion.AngleAxis(90*item.side,Vector3.up)*Vector3.back*.55f);
            Gizmos.matrix = oldMatrix;
            Gizmos.color = oldColor;
        }
#endif
    }
}
