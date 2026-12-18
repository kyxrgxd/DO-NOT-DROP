using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        sealed class LivingCase
        {
            public MeshRenderer jaw;
            public Transform throat, catches, iris, eye;
            public Light glow;
            public float breath, strain;
        }

        LivingCase living;

        MeshRenderer MakeLivingBag(Transform root)
        {
            var lid = Joint(root, "Lost property • 05 • Live cargo");
            var upper = new Sculpt();
            var lower = new Sculpt();
            var catches = new Sculpt();
            var throat = new Sculpt();
            var white = new Sculpt();
            var iris = new Sculpt();

            const int belt = 0xFA6926, lining = 0x711D27, dark = 0x190F1D;
            int shell = LuggageColors[ShiftState.LivingBag];
            upper.Box(shell, V(0, .373f, 0), V(.69f, .146f, .30f), .04f);
            lower.Box(shell, V(0, .127f, 0), V(.69f, .244f, .30f), .044f);
            upper.Box(belt, V(0, .376f, 0), V(.703f, .148f, .029f));
            lower.Box(belt, V(0, .127f, 0), V(.703f, .251f, .029f));
            upper.Box(lining, V(0, .307f, 0), V(.66f, .021f, .306f));
            lower.Box(lining, V(0, .242f, 0), V(.66f, .021f, .306f));
            for (int j = -3; j <= 3; j++)
                lower.Box(Ink, V(.051f * j, .132f, 0), V(.023f, .186f, .314f));

            // Accordion lining stretches from the lid to the moving lower jaw.
            throat.Box(dark, V(0, -.025f, 0), V(.62f, .058f, .215f), .014f);
            throat.Box(Signal, V(0, -.024f, 0), V(.633f, .009f, .222f), .004f);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .202f;
                upper.Box(belt, V(x, .376f, 0), V(.055f, .154f, .317f), .012f);
                lower.Box(belt, V(x, .126f, 0), V(.055f, .25f, .317f), .012f);
                upper.Box(Brass, V(x, .45f, 0), V(.082f, .023f, .085f));
                upper.Box(Coal, V(x, .463f, 0), V(.054f, .008f, .06f));
                upper.Rod(Signal, V(x, .468f, -.024f), V(x, .468f, .024f), .005f);
                for (int face = -1; face <= 1; face += 2)
                {
                    var corner = V(side * .305f, .053f, face * .118f);
                    lower.Box(Steel, corner, V(.093f, .092f, .084f), .028f);
                    upper.Box(Steel, corner + Vector3.up * .343f, V(.093f, .092f, .084f), .028f);
                    lower.Rod(Gold, V(x, .208f, .155f * face), V(x, .208f, .168f * face), .014f, -1, 8);
                    upper.Box(Brass, V(x, .362f, face * .162f), V(.076f, .084f, .024f));
                    upper.Rod(Gold, V(x - .042f, .349f, .18f * face), V(x + .042f, .349f, .18f * face), .011f);
                    catches.Box(Steel, V(x, -.047f, .177f * face), V(.058f, .092f, .015f));
                    catches.Box(Coal, V(x, -.06f, .185f * face), V(.032f, .024f, .008f));
                    catches.Box(Signal, V(x, -.06f, .19f * face), V(.018f, .009f, .004f));
                }

                // Offset the two rows so the long canines interlock as the case shuts.
                for (int i = -4; i <= 4; i++)
                {
                    float fang = Abs(i) == 3 ? .054f : i % 2 == 0 ? .032f : .039f;
                    upper.Rod(Bone, V(i * .037f, .304f, side * .142f),
                        V(i * .036f, .304f - fang, side * .149f), .015f, .0015f, 9);
                    if (i == 4) continue;
                    float tooth = (i + .5f) * .037f;
                    lower.Rod(Bone, V(tooth, .246f, side * .14f),
                        V(tooth, .267f + .008f * Abs(i % 2), side * .146f), .012f, .002f, 8);
                }
                for (int i = -2; i <= 2; ++i)
                    throat.Oval(lining, V(i * .072f, -.025f, side * .109f), V(.03f, .061f, .016f), default, 10);

                // A brass inspection window with a blinking eye on both broad faces.
                upper.Oval(Brass, V(0, .379f, side * .148f), V(.244f, .149f, .056f), default, 28);
                upper.Oval(dark, V(0, .379f, side * .159f), V(.221f, .132f, .054f), default, 28);
                white.Oval(Badge, V(0, 0, side * .171f), V(.195f, .111f, .052f), default, 28);
                iris.Oval(Signal, V(0, 0, side * .193f), V(.084f, .092f, .026f), default, 20);
                iris.Oval(dark, V(0, 0, side * .202f), V(.024f, .081f, .016f));
                iris.Oval(Badge, V(-.012f, .021f, side * .21f), V(.017f, .017f, .01f), default, 10);
            }
            AddHandle(upper, ShiftState.LivingBag, .192f);
            living = new LivingCase
            {
                jaw = lower.Bake(this, Joint(lid, "Lower jaw")),
                throat = Joint(lid, "Bellows", V(0, .3f, 0)),
                catches = Joint(lid, "Spring catches", V(0, .349f, 0)),
                eye = Joint(lid, "Inspection window", V(0, .379f, 0)),
                glow = Joint(lid, "Furnace").gameObject.AddComponent<Light>()
            };
            living.iris = Joint(living.eye, "Iris");
            throat.Bake(this, living.throat, false);
            catches.Bake(this, living.catches, false);
            white.Bake(this, living.eye, false);
            iris.Bake(this, living.iris, false);
            living.glow.type = LightType.Point;
            return upper.Bake(this, lid);
        }

        void AnimateLivingBag(float dt, ShiftState state, Transform lid, bool held, bool first)
        {
            float calm = SmoothStep(0, 1, state.calming);
            float burst = held ? 0 : InverseLerp(2.1f, 2.9f, state.alarm);
            float pressure = Max(state.temper * (1 - .75f * calm), burst);
            living.strain = Lerp(living.strain, pressure, 1 - Exp(-14 * dt));
            float stress = living.strain;
            living.breath += dt * (2.9f + 9 * stress);
            float inhale = .5f + .5f * Sin(living.breath);
            float snap = Pow(1 - inhale, 6);
            float gape = (.012f + .085f * stress) * inhale + .044f * burst;
            float shake = stress * stress * (Sin(time * 61) + .4f * Sin(time * 93));

            // Keep the handle pinned in a hand, or the feet on the floor when set down.
            if (held)
            {
                lid.localRotation = Quaternion.Euler(shake, 2 * shake, 3 * shake);
                lid.localPosition = lid.localRotation * (Vector3.down * (HandleHeight * lid.localScale.y));
            }
            else lid.localPosition += lid.localRotation * (Vector3.up * gape);
            living.jaw.transform.localPosition = V(.006f * shake, -gape, 0);
            living.throat.localScale = V(1, 1 + gape / .05f, 1);
            living.catches.localScale = V(1, 1, 1 + .68f * gape + .07f * snap);
            living.catches.localRotation = Quaternion.Euler(0, 0, shake * 1.6f - snap * 2);

            Vector3 gaze = lid.InverseTransformPoint(eye.transform.position) - living.eye.localPosition;
            gaze.Normalize();
            float blink = SmoothStep(0, 1, Abs(Repeat(time, 4.13f) - 2) * 9);
            living.eye.localScale = V(1, Lerp(.055f, 1, blink * (1 - .87f * calm)), 1);
            living.iris.localPosition = V(.038f * gaze.x + .007f * Sin(living.breath * .63f), .011f * gaze.y, 0);
            living.iris.localScale = V(1 - .42f * stress, 1, 1);
            living.glow.transform.localPosition = V(0, .276f - gape * .5f, 0);
            living.glow.range = first ? .19f : 1.2f;
            living.glow.color = new Color(1, .31f - .27f * stress, .027f);
            living.glow.intensity = (.46f + .24f * inhale + 1.5f * stress) * (first ? .18f : 1);
        }
    }
}
