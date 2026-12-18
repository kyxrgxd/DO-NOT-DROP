using UnityEngine;

namespace Depot
{
    internal sealed class FirstPersonView
    {
        Vector3 feet;
        float stride, sway, previousHit;

        public void Reset(Vector3 position)
        {
            feet = position;
            stride = sway = previousHit = 0;
        }

        // A hit edge is consumed by the audio system once, even between network snapshots.
        public bool Tick(Camera eye, ClientOptions options, Worker p, float yaw, float pitch, float dt, bool smoothNetwork)
        {
            float smooth = 1 - Mathf.Exp(-18 * dt);
            bool moving = p.noise > 0 && p.honk <= 0 && p.down <= 0;
            stride += dt * (p.noise > .6f ? 13.5f : 9f);
            sway = Mathf.Lerp(sway, moving ? options.headBob : 0, smooth);
            feet = smoothNetwork && (feet - p.pos).sqrMagnitude < 4
                ? Vector3.Lerp(feet, p.pos, 1 - Mathf.Exp(-27 * dt)) : p.pos;

            bool hit = p.hurt > previousHit && p.hp < 3;
            previousHit = p.hurt;
            float kick = Mathf.Clamp01((p.hurt - 1.92f) / .48f);
            float height = p.down > 0 ? .51f : 1.62f;
            float roll = .38f * sway * Mathf.Cos(stride * .5f) + kick * 3 + (p.down > 0 ? 14 : 0);
            var position = feet + Vector3.up * (height + Mathf.Sin(stride) * sway * .029f);
            eye.transform.SetPositionAndRotation(position, Quaternion.Euler(pitch - 4 * kick, yaw, roll));
            float zoom = p.noise > .7f && moving ? 4 : 0;
            eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, options.fieldOfView + zoom, smooth);
            return hit;
        }
    }
}
