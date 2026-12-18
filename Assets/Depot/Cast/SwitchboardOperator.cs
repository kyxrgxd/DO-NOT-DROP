using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        const int Claret = 0x662337, Damask = 0x934352, Cord = 0x21161D, Ebonite = 0x351B23;

        // A collapsed posture and a trailing hem contrast with the upright
        // conductor in this house. The receiver has grown into her headset.
        Puppet MakeOperator(Transform root)
        {
            var p = new Puppet { root = Joint(root, "Телефонистка") };
            p.body = Joint(p.root,"Switchboard");
            p.head = Joint(p.body,"Receiver",V(0,1.501f,.275f));
            var dress = new Sculpt();
            Vector3 Skirt(int row, float a)
            {
                float t = row/13f;
                float down = 1-t;
                float pleat = .033f*Sin(17*a+2*t) + .019f*Cos(9*a-2*t);
                float r = .181f + down * (.326f+pleat) + .013f*Cos(7*a-3*t);
                float split = Max(0,Sin(a+.37f));
                float hem = .104f+.024f*Sin(a*25)+.032f*Sin(a*9)+.25f*Pow(split,9);
                return V(Cos(a)*r+.032f*Sin(t*PI),Lerp(hem,1.07f,t),
                    -.064f-.176f*down+Sin(a)*r*.84f);
            }
            dress.Skin(14,72,Skirt,(j,a) => j==0 ? Tarnish : j==1 ? Velvet : j<4 ? Husk :
                Sin(17*a+2*j/13f)<-.66f ? 0x431E2B : Claret);
            dress.Skin(6,72,(j,a) => Skirt(5-j,a), (j,a) => j>3 ? Husk : Pitch);
            dress.Loft(Damask,36,.052f,S(0,.841f,-.062f,.241f,.202f,Husk),
                S(0,.96f,-.074f,.195f,.143f,Claret),S(.022f,1.041f,-.078f,.167f,.151f),
                S(.046f,1.16f,-.082f,.197f,.18f,Claret),
                S(.021f,1.306f,-.02f,.259f,.225f),S(-.014f,1.392f,.009f,.346f,.246f),
                S(-.037f,1.484f,.04f,.324f,.241f,Claret),
                S(-.049f,1.551f,.053f,.262f,.184f),S(-.031f,1.589f,.123f,.193f,.158f,Husk),
                S(.006f,1.608f,.198f,.051f,.054f));
            dress.Loft(Cord,32,.02f,S(0,.918f,-.069f,.221f,.175f,Tarnish),
                S(0,.936f,-.072f,.219f,.176f),S(.012f,1.034f,-.076f,.178f,.165f),
                S(.035f,1.054f,-.075f,.18f,.161f,Tarnish));
            dress.Oval(Tarnish,V(-.032f,.979f,.089f),V(.143f,.123f,.042f));
            dress.Oval(Velvet,V(-.032f,.979f,.113f),V(.117f,.097f,.026f));
            dress.Ring(Brass,V(-.032f,.979f,.123f),Vector3.forward,.032f,.007f,18);
            for (int j=0;j<4;j++)
                dress.Oval(Brass,V(.019f,1.109f+.067f*j,.106f+.039f*j),V(.025f,.026f,.021f),default,10);
            for (int s=-1;s<=1;s+=2)
            {
                dress.Loft(Parchment,16,.061f,S(s*.017f,1.126f,.107f,.01f),
                    S(s*.063f,1.247f,.163f,.052f,.036f), S(s*.16f,1.392f,.191f,.106f,.048f,Ash),
                    S(s*.246f,1.498f,.152f,.111f,.069f), S(s*.199f,1.562f,.048f,.072f,.071f),
                    S(s*.139f,1.579f,-.052f,.043f));
                dress.Tendon(Tarnish,.011f,V(.014f*s,1.148f,.13f),V(s*.19f,1.287f,.194f),
                    V(s*.297f,1.481f,.176f),V(s*.329f,1.56f,.038f));
                // Arcs of slack patch cord, draped from the shoulder to the belt.
                for (int i=0;i<4;i++)
                {
                    float d = .027f*i;
                    int tint = i==1 ? 0x743338 : Cord;
                    dress.Loft(tint,8,-1,S(.183f*s,1.527f,-.103f,.016f),
                        S(.299f*s,1.287f,-.244f-d,.014f),S(s*(.408f+d),.866f+d*2,-.25f-d,.012f),
                        S(s*(.461f+d),.58f+d*3,-.069f-d,.013f),
                        S(s*(.341f+d),.496f+d*3,.091f,.012f), S(.284f*s,.592f+2*d,.158f,.012f),
                        S(s*(.109f+d),.978f,.071f-d,.014f));
                    dress.Rod(Tarnish,V(s*(.109f+d),.966f,.071f-d),V(s*(.122f+d),.892f,.085f-d),.019f,-1,8);
                }
                var arm = Joint(p.body,"Puffed sleeve",V(.306f*s,1.429f,.029f));
                var sleeve = new Sculpt();
                sleeve.Loft(Claret,32,.096f,S(s*.07f,-.261f,-.011f,.069f,.075f,Husk),
                    S(s*.079f,-.229f,-.025f,.099f,.102f,Damask),
                    S(s*.078f,-.175f,-.046f,.144f,.137f),S(s*.048f,-.042f,-.024f,.164f,.179f),
                    S(.022f*s,.076f,0,.139f,.139f,Damask), S(.004f*s,.126f,0,.085f,.096f),
                    S(-s*.024f,.14f,0,.013f));
                sleeve.Loft(Husk,16,-1,S(.068f*s,-.199f,-.031f,.086f),S(.087f*s,-.286f,-.013f,.064f),
                    S(.117f*s,-.367f,-.02f,.059f,.062f,Tarnish),S(.123f*s,-.398f,-.022f,.071f,.066f),
                    S(.134f*s,-.442f,.015f,.075f,.071f,Claret),S(.133f*s,-.486f,.073f,.067f),
                    S(.097f*s,-.598f,.175f,.048f),S(.049f*s,-.704f,.242f,.052f,.056f,Ash),
                    S(.04f*s,-.734f,.264f,.076f,.079f,Parchment),
                    S(.024f*s,-.756f,.28f,.066f,.067f,Bruise));
                sleeve.Bake(this,arm);
                var wrist = Joint(arm,"Dialling fingers",V(.029f*s,-.749f,.27f));
                MakeClutch(wrist,s,.213f,0xB38975,Pitch,true);
                var leg = MakeShin(p.body,s,.805f,Cord,Pitch,.19f);
                if (s<0) { p.left=arm; p.handL=wrist; p.legL=leg; }
                else { p.right=arm; p.handR=wrist; p.legR=leg; }
            }
            dress.Bake(this,p.body);
            MakeReceiver(p);
            return p;
        }

        void MakeReceiver(Puppet p)
        {
            var head = new Sculpt();
            var z = Vector3.forward;
            head.Loft(Husk,36,.026f,S(0,-.139f,.084f,.091f,.114f),
                S(.012f,-.058f,.037f,.188f,.173f,Bruise),S(0,.045f,.021f,.23f,.222f,Ash),
                S(-.021f,.222f,.012f,.211f,.202f,Cord),S(-.025f,.294f,-.033f,.159f,.147f),
                S(-.016f,.331f,-.033f,.04f,.033f));
            // A sculpted wiry bun with flyaways forming the headset silhouette.
            head.Oval(Pitch,V(-.024f,.213f,-.136f),V(.481f,.339f,.398f),V(-12,0,9),28);
            for (int s=-1;s<=1;s+=2)
            {
                for (int i=0;i<8;i++)
                {
                    float h = .033f*i;
                    head.Tendon(i%3==0 ? 0x62403C : Cord,.022f,V(.066f*s,.302f,-.101f),
                        V((.195f+.069f*Sin(i))*s,.408f-h*.6f,-.169f+h),
                        V(s*(.314f+.019f*Sin(i*3)),.092f,-.126f+h),
                        V(s*(.193f+.042f*Cos(i)),-.226f-h,.034f+h),Ebonite);
                }
                head.Loft(Cord,10,-1,S(s*.274f,.043f,0,.028f),
                    S(s*.344f,.193f,-.039f,.021f),S(s*.272f,.391f,-.096f,.019f),
                    S(s*.095f,.427f,-.06f,.018f),S(0,.371f,.076f,.017f));
                var ear = V(s*.195f,.072f,.042f);
                head.Rod(Ebonite,ear,ear+Vector3.right*s*.087f,.118f,.13f,24);
                head.Rod(Tarnish,ear+Vector3.right*s*.087f,ear+Vector3.right*s*.102f,.132f,.131f,24);
                head.Rod(Cord,ear+Vector3.right*s*.102f,ear+Vector3.right*s*.151f,.116f,.081f,24);
                head.Loft(Bruise,10,-1,S(s*.131f,-.035f,.184f,.038f),S(s*.162f,-.164f,.198f,.024f),
                    S(s*.129f,-.291f,.235f,.016f),S(s*.069f,-.334f,.243f,.004f));
            }

            // Rotary finger plate. Two of the holes are looking back.
            Vector3 center = V(0,.061f,.169f);
            head.Rod(Ebonite,center,center+z*.073f,.248f,.227f,48);
            head.Rod(0xB97641,center+z*.071f,center+z*.084f,.222f,.228f,48);
            head.Ring(Brass,center+z*.082f,z,.221f,.011f,44);
            head.Ring(Hide,center+z*.088f,z,.117f,.009f,36);
            head.Rod(Cord,center+z*.086f,center+z*.116f,.109f,.104f,36);
            head.Ring(Tarnish,center+z*.117f,z,.094f,.008f,30);
            for (int i=0;i<10;i++)
            {
                float a = (i-4.5f)*.563f;
                var point = center + V(.169f*Sin(a),.169f*Cos(a),.086f);
                head.Ring(Tarnish,point,z,.042f,.006f,16);
                head.Rod(Throat,point,point+z*.004f,.041f,-1,18);
                if (i==3 || i==6) ExposedEye(head,point+z*.005f,.023f,Signal);
            }
            for (int i=0;i<7;i++)
            {
                float t = i*PI*2/7;
                head.Oval(Pitch,center+V(.057f*Cos(t),.057f*Sin(t),.117f),V(.028f,.028f,.015f),default,8);
            }
            head.Oval(Throat,V(0,-.186f,.158f),V(.225f,.253f,.156f));
            p.jaw = Joint(p.head,"Answer",V(.006f,-.124f,.043f));
            var jaw = new Sculpt();
            jaw.Loft(Ash,24,.04f,S(-.031f,-.267f,.191f,.006f),S(-.023f,-.239f,.188f,.073f,.079f),
                S(-.012f,-.197f,.143f,.112f,.118f,Vein),S(.004f,-.161f,.115f,.135f,.101f,Bruise),
                S(0,-.109f,.119f,.104f,.072f,Throat),S(0,0,.086f,.11f,.039f,Throat));
            for (int i=-5;i<=5;i++)
            {
                float x=i*.018f;
                var a = V(x,-.151f+2.55f*x*x,.241f-2*x*x);
                head.Tendon(Ash,.012f,a,a+V(.003f,-.019f,.019f),a+V(-.003f,-.056f,.025f),
                    a+V(-.15f*x,-.086f-.023f*Sin(i*2),.013f),Ivory);
                var b = V(x-.009f,-.201f+.8f*x*x,.231f-2*x*x);
                jaw.Tendon(Vein,.01f,b,b+V(.005f,.021f,.017f),b+V(-.002f,.041f,.029f),
                    b+V(.017f,.073f-.019f*Cos(i*3),.007f),Ivory);
            }
            jaw.Bake(this,p.jaw);
            head.Bake(this,p.head);
            // One free, coiled wire follows the rocking head with a delay.
            p.pendulum = Joint(p.head,"Handset cord",V(-.319f,.029f,0));
            var phone = new Sculpt();
            phone.Skin(159,6,(j,a) =>
            {
                float t = j/158f, theta = t*34*PI;
                var radial = V(Cos(theta),0,Sin(theta));
                return V(-.149f*Sin(PI*t),-.756f*t,.268f*t) + radial*(.027f+.007f*Cos(a))
                    + Vector3.up*(.008f*Sin(a));
            },(j,a) => j%10<2 ? 0x724436 : Cord);
            phone.Rod(Hide,V(0,-.75f,.263f),V(.019f,-.84f,.297f),.038f,.032f,12);
            phone.Rod(Brass,V(.019f,-.84f,.297f),V(.04f,-.952f,.338f),.011f,.017f,12);
            phone.Bake(this,p.pendulum);
        }

        static void AnimateOperator(float dt, Puppet p, bool chase)
        {
            var g = new Gait(p,dt,chase);
            float hiss = Sin(g.beat*17 + .53f*Sin(g.beat*33));
            p.body.localPosition = V(.055f*g.step,.023f*g.lift+.016f*g.breath,.04f*g.hunt);
            p.body.localRotation = Quaternion.Euler(3*g.hunt,4*g.step,2*g.step);
            p.head.localRotation = Quaternion.Euler(-6+4*g.breath+4*g.hunt,
                11*g.breath-17*g.snap, -16+22*g.snap+3*g.step+g.hunt*9);
            p.jaw.localRotation = Quaternion.Euler(5+11*g.snap+16*g.hunt+hiss*(4+7*g.hunt),0,5*g.breath);
            p.pendulum.localRotation = Quaternion.Euler(-9*g.step+5*Sin(g.beat-.37f),0,5*g.breath+6*g.snap);
            p.left.localRotation = Quaternion.Euler(-17+14*g.step-49*g.hunt,-8,-13);
            p.right.localRotation = Quaternion.Euler(-52-13*g.step-16*g.hunt,3,7);
            p.handL.localRotation = Quaternion.Euler(-6-21*g.snap,19,-12-15*g.breath);
            p.handR.localRotation = Quaternion.Euler(21-11*hiss,-24,24+17*g.snap);
            p.legL.localRotation = Quaternion.Euler(-15*g.step,0,0);
            p.legR.localRotation = Quaternion.Euler(15*g.step,0,0);
        }
    }
}
