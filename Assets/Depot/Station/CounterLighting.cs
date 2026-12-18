using UnityEngine;

namespace Depot
{
    // Baked into the four meshes of the permanent, stationary desk in hall 00.
    [DisallowMultipleComponent]
    public sealed class CounterLighting : MonoBehaviour
    {
        public Color tint = new Color32(106, 255, 180, 255);
        [Range(0, 5)] public float intensity = 1.8f;
        [Min(.05f)] public float radius = 3.83f;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = tint;
            Gizmos.DrawWireSphere(transform.position, .09f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
