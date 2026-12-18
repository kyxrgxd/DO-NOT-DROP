using UnityEngine;

namespace Depot
{
    public sealed partial class NightPlatform
    {
        readonly Visitor inspector = new Visitor();
        Cast titleCast;
        Transform foreground;
        Light signal, window;

        void PrepareVisitor()
        {
            foreground = new GameObject("Последний пассажир").transform;
            foreground.SetParent(root, false);
            titleCast = Cast.Exhibit(foreground, eye, Contract.Call, 1);
            signal = Lamp("Стоп-сигнал", new Color(1, .19f, .075f));
            window = Lamp("Иней", new Color(.78f, .88f, .89f));
        }

        Light Lamp(string name, Color tint)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(foreground, false);
            lamp.type = LightType.Point;
            lamp.range = 2.4f;
            lamp.color = tint;
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        // A portrait in the moving camera's frame. Never illuminate the arrival film.
        void FrameVisitor(float dt, bool visible)
        {
            if (foreground.gameObject.activeSelf != visible) foreground.gameObject.SetActive(visible);
            if (!visible) return;
            var lens = eye.transform;
            float depth = 1.84f + .038f * Mathf.Cos(age * .61f);
            float offset = .45f * depth * Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad * .5f) * eye.aspect;
            var face = lens.TransformPoint(V(offset, .019f, depth));
            inspector.pos = face - Vector3.up * 1.986f;
            inspector.yaw = lens.eulerAngles.y + 180 + Mathf.Atan2(offset, depth) * Mathf.Rad2Deg
                - 9 + 6 * Mathf.Sin(age * .52f);
            titleCast.Pose(dt, inspector);
            signal.transform.position = face + lens.rotation * V(.72f, .06f, .29f);
            signal.intensity = 4.8f + .48f * Mathf.Sin(2.4f * age);
            window.transform.position = face + lens.rotation * V(-.92f, .25f, -.57f);
            window.intensity = .84f + .12f * Mathf.Cos(age * 1.3f);
        }
    }
}
