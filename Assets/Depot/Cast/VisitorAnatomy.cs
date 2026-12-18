using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        // Keep the walk in phase with distance travelled. Breathing and reflexes
        // use their own clock and can be held by the beam of a player's torch.
        readonly struct Gait
        {
            public readonly float beat, breath, hunt, step, lift, snap;

            public Gait(Puppet puppet, float dt, bool chase)
            {
                puppet.pursuit = MoveTowards(puppet.pursuit, chase ? 1 : 0, (chase ? 5 : 2) * dt);
                hunt = puppet.pursuit;
                puppet.clock += dt * (1.84f + 2.26f * hunt);
                beat = puppet.clock;
                breath = Sin(beat + .18f * Sin(3 * beat));
                step = Sin(puppet.stride) * Clamp01(puppet.motion * 2.7f);
                lift = Abs(step);
                snap = SmoothStep(0, 1, (Sin(beat * 1.15f + .3f * Sin(beat * 3)) - .76f) * 7);
            }
        }

        // All three workers once had human hands. The middle two phalanges
        // remain distinct even after the fingertips lengthen or become metal.
        void MakeClutch(Transform wrist, int side, float reach, int skin, int nail, bool crooked)
        {
            var palm = new Sculpt();
            palm.Loft(skin, 18, .04f, S(0,-.17f,.025f,.051f,.023f,Bruise),
                S(.01f*side,-.136f,.026f,.084f,.044f), S(0,-.083f,.013f,.076f,.048f),
                S(0,-.019f,0,.048f,.042f), S(0,.05f,-.006f,.049f,.042f));
            for (int i = 0; i < 4; ++i)
            {
                float f = side * (i - 1.5f);
                float span = reach * (1 - .115f * Abs(i - 1));
                var baseJoint = V(.039f*f, -.136f, .036f);
                var bend = baseJoint + V(.029f*f, -.53f*span, .13f*span);
                var curl = bend + V(.023f*f, -.39f*span, (crooked ? .42f : .07f)*span);
                var tip = curl + V(-.024f*side, (crooked ? .037f : -.21f*span), .34f*span);
                palm.Tendon(Husk,.009f,V(.015f*f,.007f,.037f),V(.019f*f,-.063f,.059f),
                    baseJoint+V(0,.016f,.031f),bend,skin);
                palm.Loft(skin, 9,-1, new Section(baseJoint,.022f,.023f,skin),
                    new Section(Vector3.Lerp(baseJoint,bend,.71f),.014f,.017f,skin),
                    new Section(bend,.02f,.02f,Bruise), new Section(curl,.014f,.015f,skin),
                    new Section(Vector3.Lerp(curl,tip,.45f),.011f,.013f,nail), new Section(tip,.001f,.001f,nail));
            }
            palm.Tendon(skin,.028f,V(-side*.045f,-.064f,.017f),V(-side*.122f,-.114f,.085f),
                V(-side*.154f,-.227f,.164f),V(-side*.077f,-.269f,.196f),nail);
            palm.Bake(this,wrist);
        }

        // An elliptical sinewy lid wraps around a separate luminous iris.
        static void ExposedEye(Sculpt face, Vector3 at, float radius, int light)
        {
            face.Oval(Throat,at,radius*V(2.42f,2.01f,1.56f),default,24);
            face.Oval(Ivory,at+radius*V(0,0,.18f), radius*V(1.95f,1.64f,1.62f),default,24);
            for (int side = -1; side <= 1; side += 2)
            {
                face.Loft(Vein, 10, -1,
                    new Section(at+radius*V(-1.04f,0,.45f),.13f*radius,.11f*radius,Husk),
                    new Section(at+radius*V(-.56f,side*.6f,.71f),.17f*radius,.14f*radius,Vein),
                    new Section(at+radius*V(.04f,side*.77f,.66f),.17f*radius,.14f*radius,Bruise),
                    new Section(at+radius*V(.65f,side*.58f,.64f),.12f*radius,.13f*radius,Vein),
                    new Section(at+radius*V(1.09f,side*.07f,.45f),.04f*radius,.04f*radius,Husk));
                for (int i = 0; i < 3; i++)
                {
                    float y = .095f * i;
                    face.Tendon(Vein, .028f*radius, at+radius*V(.72f*side,y,.69f),
                        at+radius*V(.63f*side,y+.034f,.78f), at+radius*V(.57f*side,y-.06f,.84f),
                        at+radius*V(.32f*side,y+.08f,.96f));
                }
            }
            var pupil = at + radius * V(.021f,-.078f,.947f);
            face.Oval(light,pupil,radius*V(.91f,1.01f,.31f),default,20);
            face.Oval(Pitch,pupil+radius*V(0,0,.137f),radius*V(.27f,.849f,.16f),default,16);
            face.Oval(Bone,pupil+radius*V(.133f,.22f,.207f),radius*V(.19f,.19f,.09f),default,10);
        }

        // Both pointed shoes and the worn canvas slippers remain planted
        // when the shoulders are moving. Leg pivots sit under the hem.
        Transform MakeShin(Transform body, int side, float hip, int cloth, int shoe, float toe)
        {
            var pivot = Joint(body, "Shin", V(side*.136f, hip, 0));
            var leg = new Sculpt();
            leg.Loft(cloth,16,.061f,S(0,.073f-hip,-.023f,.047f,.05f),
                S(-.014f*side,.17f-hip,-.026f,.05f,.056f),
                S(.022f*side,.20f-hip,-.023f,.059f,.058f,Iron),
                S(.029f*side,.31f-hip,-.027f,.073f,.067f),
                S(.03f*side,-.45f*hip,.076f,.066f,.078f),
                S(.029f*side,-.401f*hip,.078f,.075f,.083f),
                S(0,0,0,.093f,.104f),S(0,.033f,0,.026f));
            leg.Loft(shoe,20,0,S(0,.009f-hip,toe*.35f,.078f,toe*.76f,Pitch),
                S(0,.028f-hip,toe*.35f,.091f,toe*.78f,Iron),
                S(-.006f*side,.078f-hip,toe*.34f,.086f,toe*.75f),
                S(-.011f*side,.106f-hip,.014f,.071f,.121f),
                S(-.014f*side,.165f-hip,-.018f,.06f,.078f),
                S(-.014f*side,.175f-hip,-.018f,.054f,.072f,Iron));
            leg.Bake(this,pivot);
            return pivot;
        }
    }
}
