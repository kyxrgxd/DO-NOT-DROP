using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        const int Oilskin = 0x7F491C, Sulphur = 0xD29139, Char = 0x302730;

        // A storm lantern is growing out of a double row of teeth. The handle,
        // hood and fuel lines hold still while the lower tank falls open.
        Puppet MakeLamplighter(Transform root)
        {
            var p = new Puppet { root = Joint(root, "Фонарщик") };
            p.body = Joint(p.root, "Масляный плащ");
            p.head = Joint(p.body, "Фонарь", V(0,2.025f,.158f));
            var suit = new Sculpt();
            // The back is hunched over the tank. The front stops short of the regulator.
            suit.Loft(Char,36,.053f,S(0,.84f,-.062f,.16f,.12f),S(0,1.008f,-.07f,.231f,.138f),
                S(.012f,1.113f,-.072f,.203f,.143f,Hide),S(.026f,1.286f,-.095f,.198f,.171f),
                S(.035f,1.467f,-.136f,.249f,.181f),S(.026f,1.58f,-.149f,.361f,.2f,Iron),
                S(.012f,1.709f,-.117f,.414f,.206f),S(0,1.783f,-.125f,.304f,.158f),
                S(0,1.906f,-.121f,.139f,.102f,Husk),S(0,2.04f,.035f,.101f,.116f,Vein));
            Vector3 Hem(int j, float a)
            {
                float t = j/9f, free = 1-t, fold = Cos(12*a + .83f*Sin(7*a+t));
                float r = .209f+free*(.135f+.034f*fold);
                float y = .483f+.098f*Sin(11*a)+.14f*Sin(6*a)+.349f*Pow(Max(0,Sin(a)),3);
                return V(Cos(a)*r,Lerp(y,1.159f,t),-.063f-free*.183f+.81f*r*Sin(a));
            }
            suit.Skin(10,64,Hem,(j,a) => j == 0 ? 0x653422 : j < 3 ? Char : j == 4 ? Sulphur : Oilskin);
            suit.Skin(4,64,(j,a) => Hem(9-3*j,a),(j,a) => Pitch);
            suit.Loft(Hide,30,0,S(0,1.044f,-.07f,.241f,.172f),S(0,1.068f,-.07f,.243f,.172f,Tarnish),
                S(.01f,1.149f,-.072f,.223f,.157f),S(.01f,1.157f,-.072f,.218f,.155f,Coal));
            suit.Box(Tarnish,V(.017f,1.099f,.104f),V(.143f,.09f,.022f));
            suit.Box(Pitch,V(.017f,1.099f,.119f),V(.104f,.058f,.012f));
            suit.Rod(Brass,V(-.05f,1.099f,.13f),V(.03f,1.099f,.13f),.009f);

            // Copper fuel reservoir, a broken sight glass and two breathing tubes.
            suit.Loft(Tarnish,28,0,S(.026f,1.054f,-.346f,.016f),S(.032f,1.112f,-.352f,.177f,.142f),
                S(.034f,1.169f,-.357f,.195f,.168f,Iron),S(.034f,1.497f,-.365f,.208f,.173f,Coal),
                S(.022f,1.737f,-.333f,.206f,.168f,Iron),S(.019f,1.824f,-.317f,.164f,.143f),
                S(0,1.86f,-.316f,.081f),S(0,1.927f,-.316f,.065f,dye: Brass),S(0,1.94f,-.316f,.001f));
            suit.Box(Amber,V(.034f,1.465f,-.534f),V(.04f,.325f,.022f));
            for (int j=0;j<7;j++)
                suit.Box(Tarnish,V(.034f,1.307f+j*.049f,-.548f),V(.079f,.012f,.02f));
            for (int s=-1;s<=1;s+=2)
            {
                suit.Loft(Oilskin,22,.046f,S(.105f*s,1.123f,.004f,.055f,.079f,Char),
                    S(.147f*s,1.261f,.005f,.079f,.115f),S(.205f*s,1.486f,-.012f,.133f,.145f),
                    S(.311f*s,1.628f,-.089f,.217f,.222f,Sulphur),S(.374f*s,1.731f,-.101f,.197f,.24f),
                    S(.342f*s,1.84f,-.127f,.174f,.211f),S(.278f*s,1.895f,-.165f,.108f,.136f,Char),
                    S(.252f*s,1.914f,-.173f,.017f));
                suit.Tendon(Sulphur,.021f,V(.077f*s,1.155f,.07f),V(.147f*s,1.371f,.126f),
                    V(.204f*s,1.638f,.143f),V(.397f*s,1.789f,.151f));
                suit.Loft(Char,16,-1,S(.101f*s,1.754f,-.329f,.045f),
                    S(.207f*s,1.986f,-.382f,.058f),S(.346f*s,2.084f,-.328f,.05f,dye: Hide),
                    S(.435f*s,2.041f,-.18f,.035f),S(.443f*s,1.91f,-.136f,.039f),
                    S(.352f*s,1.757f,-.017f,.046f,dye: Tarnish));
                for (int j=0;j<4;j++)
                {
                    float y = 1.21f+.09f*j;
                    suit.Tendon(Ash,.019f,V(.181f*s,y,-.021f),V(.123f*s,y+.044f,.122f),
                        V(.022f*s,y+.073f,.147f),V(-.054f*s,y+.053f,.111f),Husk);
                }
                MakeWickArm(p,s);
                var leg = MakeShin(p.body,s,1.008f,Iron,Char,.236f);
                if (s<0) p.legL = leg;
                else p.legR = leg;
            }
            suit.Bake(this,p.body);
            MakeLantern(p);
            return p;
        }

        // Two naked filaments have grown through the burned rubber sleeves.
        void MakeWickArm(Puppet p, int s)
        {
            var arm = Joint(p.body,"Рукав",V(s*.409f,1.684f,-.086f));
            var sleeve = new Sculpt();
            sleeve.Loft(Oilskin,20,-1,S(-.04f*s,.071f,-.009f,.102f),
                S(.044f*s,-.038f,.005f,.143f,.157f,Sulphur),S(.116f*s,-.187f,.032f,.13f,.152f),
                S(.146f*s,-.251f,.025f,.107f,.132f,Char),S(.164f*s,-.298f,.023f,.108f,.131f,Ivory),
                S(.182f*s,-.341f,.009f,.102f,.119f,Char),S(.201f*s,-.459f,-.045f,.084f,.097f),
                S(.195f*s,-.543f,-.062f,.112f,.115f,Hide),S(.184f*s,-.613f,-.061f,.081f,.078f,Coal),
                S(.163f*s,-.635f,-.028f,.073f,.074f,Brass),S(.149f*s,-.665f,.023f,.082f,.085f,Char),
                S(.118f*s,-.748f,.084f,.084f,.099f),S(.08f*s,-.902f,.183f,.045f,.056f,Pitch),
                S(.061f*s,-1.03f,.266f,.052f,.041f,Bruise),S(.055f*s,-1.064f,.289f,.069f,.057f,Tarnish));
            for (int i=0;i<4;i++)
            {
                float x = s*(i-1.5f)*.037f;
                sleeve.Tendon(i==0 ? Amber : Tarnish,.011f,V(.18f*s+x,-.521f,.03f),
                    V(.146f*s+x,-.639f,.16f),V(.096f*s+x,-.86f,.215f),
                    V(.058f*s+x*.5f,-1.056f,.298f),Iron);
            }
            sleeve.Bake(this,arm);
            var grip = Joint(arm,"Фитили",V(.055f*s,-1.062f,.286f));
            MakeClutch(grip,s,s<0 ? .352f : .394f,Char,Honey,true);
            if (s<0) { p.left = arm; p.handL = grip; }
            else { p.right = arm; p.handR = grip; }
        }

        void MakeLantern(Puppet p)
        {
            var crown = new Sculpt();
            // Peaked rain hood and a high forged loop read at the end of the hall.
            crown.Loft(Char,40,.016f,S(0,.141f,.011f,.159f,.17f,Pitch),
                S(0,.157f,.025f,.248f,.268f,Husk),S(0,.174f,.037f,.298f,.309f,Tarnish),
                S(0,.193f,.037f,.309f,.324f,Brass),S(0,.21f,.028f,.321f,.321f),
                S(0,.222f,.024f,.294f,.301f,Iron),S(0,.258f,.006f,.173f,.18f,Coal),
                S(0,.276f,0,.12f,.135f),S(0,.298f,0,.118f,.123f,Tarnish),
                S(0,.346f,0,.101f,.116f,Iron),S(0,.36f,0,.143f,.136f),
                S(0,.387f,0,.137f,.131f,Tarnish),S(0,.401f,0,.077f,.079f),
                S(0,.405f,0,.002f));
            crown.Ring(Tarnish,V(0,.366f,-.062f),Vector3.forward,.21f,.019f,28,8);
            for (int i=0;i<16;i++)
            {
                var rot = Quaternion.Euler(0,22.5f*i,0);
                crown.Oval(Amber,rot*V(0,.323f,.113f),V(.019f,.035f,.023f),default,8);
                crown.Oval(Gold,rot*V(0,.202f,.306f)+V(0,0,.032f),V(.023f,.022f,.033f),default,8);
            }
            // Scorched throat is swept forward between the two side braces.
            crown.Loft(Throat,32,.045f,S(0,-.183f,-.016f,.153f,.131f,Husk),
                S(0,-.134f,-.017f,.199f,.197f),S(0,-.054f,-.031f,.197f,.166f),
                S(0,.058f,-.026f,.212f,.176f),S(0,.169f,.019f,.219f,.202f));
            for (int s=-1;s<=1;s+=2)
            {
                crown.Loft(Tarnish,14,-1,S(.183f*s,-.165f,.001f,.036f),
                    S(.256f*s,-.102f,.004f,.041f,.042f,Char),S(.282f*s,.008f,.009f,.041f),
                    S(.261f*s,.168f,.006f,.054f,.053f,Iron),S(.196f*s,.243f,-.001f,.041f),
                    S(.15f*s,.292f,-.003f,.019f));
                crown.Rod(Brass,V(.268f*s,.014f,.004f),V(.324f*s,.014f,.004f),.062f,.052f,12);
                crown.Rod(Pitch,V(.324f*s,.014f,.004f),V(.337f*s,.014f,.004f),.039f);
                crown.Tendon(Husk,.047f,V(.143f*s,.17f,.183f),V(.23f*s,.065f,.185f),
                    V(.207f*s,-.043f,.131f),V(.168f*s,-.16f,.097f),Vein);
                for (int j=0;j<3;j++)
                {
                    float y = .018f + .053f*j;
                    crown.Tendon(Bruise,.01f,V(.234f*s,y,.13f),V(.214f*s,y-.12f,.161f),
                        V(.199f*s,y-.178f,.151f),V(.14f*s,y-.226f,.137f),Vein);
                }
            }

            // The ring is the rail lamp's old Fresnel lens. The new pupil turns
            // against it, retracts to a slit and remains lit with the torch off.
            Vector3 eyeAt = V(0,.024f,.143f);
            crown.Ring(Husk,eyeAt,Vector3.forward,.178f,.036f,36,9);
            crown.Ring(Tarnish,eyeAt+Vector3.forward*.039f,Vector3.forward,.177f,.014f,36);
            crown.Oval(Ivory,eyeAt,V(.359f,.31f,.303f),default,36);
            crown.Oval(Honey,eyeAt+Vector3.forward*.031f,V(.281f,.267f,.272f),default,36);
            for (int j=0;j<24;j++)
            {
                float a = j*PI/12;
                Vector3 ray = V(Cos(a),Sin(a),0);
                crown.Tendon(j%3==0 ? Amber : Badge,.009f,
                    eyeAt+.137f*ray+Vector3.forward*.064f,
                    eyeAt+.107f*ray+Vector3.forward*.125f,
                    eyeAt+.08f*ray+Vector3.forward*.147f,
                    eyeAt+.045f*ray+Vector3.forward*.162f);
            }
            p.iris = Joint(p.head,"Зрачок",eyeAt);
            var pupil = new Sculpt();
            pupil.Oval(Throat,V(0,0,.164f),V(.082f,.182f,.039f),default,28);
            pupil.Oval(Badge,V(-.014f,.046f,.183f),V(.023f,.036f,.009f));
            pupil.Oval(Bone,V(.005f,.068f,.18f),V(.009f,.01f,.009f));
            pupil.Bake(this,p.iris);

            p.jaw = Joint(p.head,"Бак",V(0,-.121f,-.07f));
            var tank = new Sculpt();
            tank.Loft(Char,36,0,S(0,-.197f,.072f,.016f),
                S(0,-.19f,.072f,.184f,.163f),S(0,-.167f,.072f,.218f,.21f,Tarnish),
                S(0,-.111f,.072f,.197f,.203f),S(0,-.061f,.09f,.224f,.243f),
                S(0,-.042f,.094f,.25f,.244f,Brass),S(0,-.026f,.094f,.251f,.247f,Tarnish),
                S(0,-.014f,.094f,.234f,.231f,Husk),S(0,0,.104f,.218f,.218f,Vein),
                S(0,.004f,.103f,.162f,.164f,Throat),S(0,-.034f,.101f,.004f));
            tank.Rod(Iron,V(0,-.109f,.241f),V(0,-.109f,.319f),.041f,.039f,10);
            tank.Ring(Tarnish,V(0,-.109f,.33f),Vector3.forward,.055f,.012f,20);
            // Stagger the upper and lower teeth around the lit pupil.
            for (int i=-7;i<=7;i++)
            {
                float x = i*.027f;
                var top = V(x,.169f-.033f*Abs(i/7f),.322f-2.61f*x*x);
                var lower = V(x+.011f,-.009f,.324f-2.63f*x*x);
                float length = .055f+.026f*Sin(7*i)+.083f*Pow(Abs(i/7f),4);
                crown.Tendon(Ash,.019f,top,top+V(.005f,-.019f,.013f),
                    top+V(.002f,-length*.77f,.017f),top+V(-x*.097f,-length,.004f),Ivory);
                tank.Tendon(Husk,.017f,lower,lower+V(-.005f,.025f,.012f),
                    lower+V(.003f,.056f,.008f),lower+V(-x*.098f,.088f+.033f*Sin(4*i),-.012f),Bone);
            }
            crown.Bake(this,p.head);
            tank.Bake(this,p.jaw);
        }

        static void AnimateLamplighter(float dt, Puppet p, bool chase)
        {
            var g = new Gait(p,dt,chase);
            float scan = (1-g.hunt)*(Sin(.77f*g.beat)-.56f*g.snap);
            p.body.localPosition = V(.039f*g.step,.032f*g.lift+.012f*g.breath,.026f*g.hunt);
            p.body.localRotation = Quaternion.Euler(4*g.hunt,-4*g.step,2*g.step);
            p.head.localRotation = Quaternion.Euler(6+3*g.breath+4*g.hunt,17*scan,8+5*g.step-19*g.snap);
            p.iris.localRotation = Quaternion.Euler(4*g.breath,15*scan+4*Sin(2*g.beat),0);
            p.iris.localScale = V(1-.65f*g.hunt,1-.09f*g.breath,1);
            p.jaw.localRotation = Quaternion.Euler(4+22*g.hunt+5*g.snap+2*Sin(g.beat*11),0,0);
            p.left.localRotation = Quaternion.Euler(-22-46*g.hunt+13*g.step,0,-8+3*g.breath);
            p.right.localRotation = Quaternion.Euler(-7-57*g.hunt-12*g.step,0,6);
            p.handL.localRotation = Quaternion.Euler(-12*g.breath-27*g.hunt,26,10+12*g.snap);
            p.handR.localRotation = Quaternion.Euler(9*g.breath-34*g.hunt,-24,-12-9*g.snap);
            p.legL.localRotation = Quaternion.Euler(-22*g.step,0,0);
            p.legR.localRotation = Quaternion.Euler(22*g.step,0,0);
        }
    }
}
