using UnityEngine;

namespace Depot
{
    // Use the same articulated porter and cases in both scenes. The platform owns
    // the shared material, and the portrait needs neither a view rig nor any visitors.
    public sealed partial class Cast
    {
        internal Cast(Material paint, Transform platform)
        {
            enamel = paint;
            var p = workers[0] = MakePorter(platform, 0, false);
            p.legL.localRotation = Quaternion.Euler(-9, 0, -3);
            p.legR.localRotation = Quaternion.Euler(8, 0, 3);
            p.left.localRotation = Quaternion.Euler(-8, 0, -16);
            p.right.localRotation = Quaternion.Euler(-13, 0, 9);
            var held = MakeBag(p.pull, 0).transform;
            held.localScale = Vector3.one * .84f;
            held.localRotation = Quaternion.Inverse(p.left.localRotation);
            held.localPosition = held.localRotation * (Vector3.down * (HandleHeight * .84f));
            luggage[2] = MakeBag(platform, 2);
            var trunk = luggage[2].transform;
            trunk.localScale = Vector3.one * 1.27f;
            var hatbox = MakeBag(trunk, 3).transform;
            hatbox.localPosition = V(.082f, 0, .462f);
            hatbox.localScale = Vector3.one / 1.27f;
            var parcel = MakeBag(platform, 5).transform;
            parcel.localPosition = V(2.48f, 0, -.28f);
            parcel.localRotation = Quaternion.Euler(0, -28, 0);
        }

        internal Vector3 WatchTrain(float clock, float intro, NightDirection direction, out Vector3 beam)
        {
            Puppet p = workers[0];
            p.root.SetPositionAndRotation(direction.porter.position, direction.porter.rotation);
            luggage[2].transform.SetPositionAndRotation(direction.cases.position, direction.cases.rotation);
            float glance = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, .96f, intro));
            float idle = Mathf.Sin(2.1f * clock);
            p.body.localPosition = V(0, .006f * idle, 0);
            p.head.localRotation = Quaternion.Euler(-5 + idle * 2 + glance * 15, 4 + Mathf.Sin(clock * .84f) * 6 - 30 * glance, 4 + idle);
            p.lamp.rotation = p.root.rotation * Quaternion.Euler(20 + idle * 2, 16 + Mathf.Sin(clock) * 4, 8);
            beam = p.lamp.forward;
            return p.lamp.TransformPoint(0, 0, .276f);
        }
    }
}
