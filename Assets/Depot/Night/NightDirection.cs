using UnityEngine;

namespace Depot
{
    /// <summary>Scene handles for the arrival. Their local +Z is the viewing direction.</summary>
    [DisallowMultipleComponent]
    public sealed class NightDirection : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Shot
        {
            public Transform start, end;
            [Range(20, 90)] public float startFov = 40, endFov = 40;
        }

        [Header("Menu camera")]
        public Transform menuCamera;
        [Range(22, 85)] public float fieldOfView = 40;
        [Range(0, 3)] public float cameraDrift = 1;

        [Header("Arrival shots")]
        public Shot midnight, arrival, porterCloseup;

        [Header("Blocking")]
        public Transform porter, cases;

        [Header("Lighting")]
        public Color lampTint = new Color(1, .735f, .428f);
        [Range(.2f, 3)] public float fogDensity = 1;

        static Transform Mark(Transform parent, string label, Vector3 position, Quaternion rotation)
        {
            var anchor = new GameObject(label).transform;
            anchor.SetParent(parent, false);
            anchor.SetLocalPositionAndRotation(position, rotation);
            return anchor;
        }

        static Shot Track(Transform parent, string name, Vector3 a, Vector3 b, Vector3 from, Vector3 to, float fovA, float fovB)
        {
            var group = Mark(parent, name, Vector3.zero, Quaternion.identity);
            return new Shot
            {
                start = Mark(group, "A   /   In", a, Quaternion.LookRotation(from - a)),
                end = Mark(group, "B   /   Out", b, Quaternion.LookRotation(to - b)),
                startFov = fovA,
                endFov = fovB
            };
        }

        public static NightDirection CreateDefault(Transform parent)
        {
            var root = Mark(parent, "Night platform   /   Camera and staging", Vector3.zero, Quaternion.identity);
            var d = root.gameObject.AddComponent<NightDirection>();
            d.menuCamera = Mark(root, "00   /   Title", new Vector3(3.48f, 1.16f, -7.55f), Quaternion.Euler(-4, -31, .32f));
            var clock = NightPlatform.ClockCenter;
            d.midnight = Track(root, "01   /   Midnight", new Vector3(2.4f, 2.57f, -3.86f), new Vector3(3.27f, 2.99f, -3.57f),
                clock - new Vector3(.15f, .03f, 0), clock + new Vector3(.03f, 0, 0), 35, 31);
            d.arrival = Track(root, "02   /   Train", new Vector3(.42f, .49f, -6.8f), new Vector3(2.44f, .98f, -7.65f),
                new Vector3(0, 1.85f, 0), new Vector3(.65f, 1.7f, 0), 45, 43);
            d.porterCloseup = Track(root, "03   /   Porter", new Vector3(1.48f, .51f, -5.95f), new Vector3(2.32f, 1.29f, -4.41f),
                new Vector3(2.42f, 1.02f, -2.46f), new Vector3(2.48f, 1.41f, -2.46f), 42, 36);
            d.porter = Mark(root, "Porter   /   Hero", new Vector3(2.57f, 0, -2.46f), Quaternion.Euler(0, -153, 0));
            d.cases = Mark(root, "Luggage   /   Trunk and hatbox", new Vector3(3.43f, .005f, -1.92f), Quaternion.Euler(0, 16, 0));
            return d;
        }

        static bool Complete(Shot shot) => shot != null && shot.start && shot.end;

        internal bool HasMarks => menuCamera && porter && cases && Complete(midnight) && Complete(arrival) && Complete(porterCloseup);
    }
}
