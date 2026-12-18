using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        const int Iron = 0x383338, Husk = 0x44202B, Pitch = 0x100C16, Ivory = 0xDBC795;
        const int Ash = 0xA99179, Parchment = 0xCDB997, Bruise = 0x653A43, Vein = 0x89332D;
        const int Velvet = 0x71222C, Serge = 0x344653, Tarnish = 0x987044, Throat = 0x100710;

        // A tuner, bent double under the weight of his hearing. The two trumpets
        // grew through the blindfold. Their rims have buckled like old sheet brass.
        Puppet MakeListener(Transform root)
        {
            var p = new Puppet { root = Joint(root, "Слухач") };
            p.body = Joint(p.root, "Bellows");
            p.head = Joint(p.body, "Blindfold", V(0, 1.09f, .29f));
            var body = new Sculpt();
            body.Loft(Iron, 32, .052f, S(0,.41f,-.21f,.09f,.12f), S(0,.5f,-.21f,.23f,.32f),
                S(0,.66f,-.18f,.31f,.42f,Coal), S(0,.78f,-.14f,.34f,.45f),
                S(.03f,.91f,-.11f,.425f,.48f), S(.02f,1.05f,-.07f,.47f,.44f,0x514145),
                S(0,1.21f,-.08f,.386f,.35f), S(-.03f,1.36f,-.13f,.256f,.256f,Coal),
                S(0,1.405f,-.092f,.106f,.137f), S(0,1.42f,-.073f,.002f));
            for (int i = 0; i < 8; ++i)
            {
                float t = i / 7f;
                Vector3 a = V(.067f * Sin(5 * t), .603f + .72f * t, -.598f + .232f * t * t * t);
                float bend = .033f * Cos(i*3);
                body.Tendon(Bruise,.055f,a,a+V(bend,.029f,-.049f),
                    a+V(bend,.05f,-.106f),a+V(bend*2,.124f,-.184f-.069f*Sin(i*4)),Ash);
                for (int s = -1; s <= 1; s += 2)
                {
                    float span = s * (.288f + .135f*Sin(t*PI));
                    body.Loft(0x875648,12,-1,new Section(a,.032f,.037f,Husk),
                        new Section(a+V(.41f*span,.021f+bend*.5f,-.011f),.035f,.023f,0x966B59),
                        new Section(a+V(.81f*span,-.023f,.098f),.042f,.025f,0x86594F),
                        new Section(a+V(span,-.122f,.26f),.032f,.024f,Bruise),
                        new Section(a+V(.9f*span,-.194f,.369f),.004f,.003f,Husk));
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                body.Tendon(Iron,.064f,V(.062f*s,1.26f,-.424f),V(.213f*s,1.324f,-.361f),
                    V(.47f*s,1.201f,-.222f),V(.612f*s,.91f,-.115f),Bruise);
                body.Tendon(Husk,.024f,V(.148f*s,1.36f,-.281f),V(.365f*s,1.237f,-.311f),
                    V(.526f*s,1.026f,-.248f),V(.66f*s,.719f,-.307f),Ash);
            }
            body.Bake(this, p.body);
            var head = new Sculpt();
            head.Loft(Ash, 36, .024f, S(0,-.099f,.02f,.135f,.14f,Bruise),
                S(-.012f,-.036f,.013f,.275f,.195f,Bruise), S(0,.019f,.044f,.307f,.23f,0x94685B),
                S(0,.076f,.027f,.332f,.239f), S(.013f,.132f,.005f,.301f,.239f),
                S(.017f,.233f,-.02f,.28f,.22f), S(-.006f,.295f,-.035f,.199f,.169f),
                S(-.027f,.329f,-.055f,.104f,.081f), S(-.031f,.342f,-.06f,.002f));
            // Grimy cloth wraps dip into the eye sockets, with a split over one cheek.
            for (int i = 0; i < 4; ++i)
            {
                float y = .095f + i * .052f, slope = i % 2 == 0 ? .032f : -.035f;
                float width = .319f - i * .014f;
                head.Skin(5, 40, (j, a) =>
                {
                    float lift = j == 0 || j == 4 ? -.027f : .012f;
                    return V((width + lift) * Cos(a), y + slope * Cos(a) + .022f * j + .009f * Sin(5 * a + y*12),
                        -.021f * i + (.255f - i * .005f + lift) * Sin(a));
                }, (j, a) => j == 0 || j == 4 ? Bruise : i == 1 ? 0x977257 : i == 2 ? 0xB99B75 : Parchment);
            }
            // Waxed thread holding the blindfold shut. Stitch ends disappear under the cloth.
            for (int j = 0; j < 6; ++j)
            {
                float y = .126f + .029f*j, x = -.088f + .007f*j;
                float z = .241f - .012f*j;
                head.Tendon(Throat,.004f,V(x-.012f,y-.01f,z-.038f), V(x-.014f,y+.005f,z+.023f),
                    V(x+.028f,y+.004f,z+.023f), V(x+.034f,y+.01f,z-.032f),Tarnish);
            }
            head.Loft(Ash, 14, 0, S(.005f,-.016f,.254f,.041f,.029f,Bruise),
                S(.009f,.018f,.263f,.065f,.064f), S(.012f,.056f,.259f,.054f,.069f),
                S(.008f,.137f,.218f,.024f,.046f));
            p.jaw = Joint(p.head, "Throat", V(0,-.017f,.01f));
            var jaw = new Sculpt();
            jaw.Loft(Bruise, 32, .042f, S(-.018f,-.348f,.167f,.004f), S(-.026f,-.322f,.165f,.121f,.108f,Ash),
                S(-.013f,-.277f,.147f,.19f,.17f,Ash), S(.007f,-.238f,.108f,.25f,.204f,Vein),
                S(.002f,-.179f,.073f,.278f,.163f,Husk), S(0,-.103f,.085f,.25f,.123f,Throat),
                S(0,.014f,.064f,.239f,.113f,Throat));
            // The broad dark throat stays behind the teeth throughout the jaw's arc.
            jaw.Oval(Throat, V(0,-.093f,.158f), V(.55f,.342f,.152f));
            for (int i = -10; i <= 10; ++i)
            {
                float x = i * .024f, bend = x * x, z = .289f - 1.87f * bend;
                float length = .091f + .029f * Sin(3.55f * i) + (Abs(i) == 6 ? .068f : 0);
                Vector3 a = V(x,.022f + .27f * bend,z - .034f);
                head.Tendon(0x86513D, .019f, a, a + V(.003f,-.042f,.037f),
                    a + V(-.04f*x,-.069f,.059f), a + V(-.145f*x,-length-.048f,.046f), Ivory);
                float y = -.268f + 1.25f * bend;
                Vector3 b = V(x-.009f,y,z-.007f);
                jaw.Tendon(Vein, .016f, b, b + V(0,.04f,.036f), b + V(-x*.048f,.068f,.055f),
                    b + V(-.21f*x,.151f - .42f*length,.046f), Parchment);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                head.Oval(Throat, V(.009f + s*.031f,.019f,.318f), V(.028f,.018f,.015f), V(0,0,s*21), 10);
                for (int i = 0; i < 3; ++i)
                {
                    float x = s*(.218f + i*.027f);
                    head.Tendon(Bruise,.021f, V(x,.082f,.16f), V(x*1.14f,-.017f,.182f),
                        V(x*1.1f,-.16f,.158f), V(x*.73f,-.292f,.196f), 0xA26D59);
                }
                head.Tendon(Husk,.043f, V(s*.272f,.063f,.09f), V(s*.328f,-.092f,.165f),
                    V(s*.317f,-.254f,.261f), V(s*.189f,-.354f,.323f), Ash);
                var ear = Joint(p.head, "Tuning fork", V(s*.24f,.112f,-.028f));
                MakeTrumpet(ear, s);
                var arm = Joint(p.body, "Knuckle walk", V(s*.353f,1.025f,-.023f));
                var claw = new Sculpt();
                claw.Loft(0x654744, 18, -1, S(-s*.076f,.035f,.041f,.103f), S(s*.012f,.018f,0,.19f,.177f,Iron),
                    S(s*.118f,-.086f,-.037f,.15f), S(s*.245f,-.244f,-.134f,.091f,.105f,Bruise),
                    S(s*.307f,-.323f,-.132f,.117f,.128f), S(s*.31f,-.396f,-.058f,.113f,.13f),
                    S(s*.292f,-.517f,.081f,.117f,.093f,Ash), S(s*.247f,-.728f,.319f,.074f,.067f),
                    S(s*.224f,-.858f,.432f,.054f,.077f,Bruise), S(s*.189f,-.925f,.516f,.127f,.062f,Ash),
                    S(s*.182f,-.945f,.563f,.089f,.025f));
                for (int i = 0; i < 4; ++i)
                {
                    float f = i - 1.5f;
                    claw.Tendon(i % 2 == 0 ? 0x825747 : Husk,.016f,
                        V(s*.061f+f*.045f,.141f,-.053f),V(s*.161f+f*.046f,.008f,-.203f),
                        V(s*.295f+f*.036f,-.247f,-.246f),V(s*.319f+f*.028f,-.365f,-.245f),Ash);
                    claw.Tendon(Ash,.026f, V(s*.182f+f*.044f,-.939f,.529f),
                        V(s*.177f+f*.067f,-.895f,.627f), V(s*.18f+f*.094f,-.966f,.712f),
                        V(s*.128f+f*.118f,-1.017f,.813f-.037f*Abs(f)), Ivory);
                    claw.Tendon(Bruise,.014f, V(s*.298f+f*.042f,-.427f,.068f),
                        V(s*.271f+f*.044f,-.524f,.189f), V(s*.246f+f*.031f,-.72f,.408f),
                        V(s*.184f+f*.052f,-.914f,.574f), Ash);
                }
                claw.Tendon(Ash,.035f,V(s*.134f,-.924f,.495f),V(s*.012f,-.89f,.52f),
                    V(-s*.054f,-.968f,.645f),V(-s*.008f,-1.017f,.723f), Ivory);
                claw.Bake(this, arm);
                var leg = Joint(p.body, "Hock", V(s*.215f,.642f,-.324f));
                var hind = new Sculpt();
                hind.Loft(Iron, 16, -1, S(0,.088f,.063f,.125f), S(s*.079f,-.056f,.072f,.172f),
                    S(s*.14f,-.171f,.033f,.125f), S(s*.152f,-.241f,-.124f,.078f,.087f,Bruise),
                    S(s*.144f,-.319f,-.302f,.084f,.095f,Ash), S(s*.121f,-.411f,-.276f,.062f),
                    S(s*.066f,-.563f,-.083f,.057f), S(s*.075f,-.583f,.03f,.112f,.056f,Husk),
                    S(s*.066f,-.621f,.15f,.069f,.02f,Pitch));
                hind.Bake(this, leg);
                if (s < 0) { p.hornL = ear; p.left = arm; p.legL = leg; }
                else { p.hornR = ear; p.right = arm; p.legR = leg; }
            }
            jaw.Bake(this, p.jaw);
            head.Bake(this, p.head);
            return p;
        }

        void MakeTrumpet(Transform ear, int s)
        {
            var bell = new Sculpt();
            Vector3 axis = V(.57f*s, s < 0 ? .24f : .36f, .8f).normalized;
            Vector3 up = (Vector3.up - axis * axis.y).normalized;
            Vector3 across = Vector3.Cross(axis, up);
            // Outer shell rolls over into the throat. Light has to enter through the lip.
            float[] z = { -.06f,.02f,.071f,.134f,.231f,.298f,.351f,.378f,.405f,.421f,.404f,.354f,.296f,.225f,.214f };
            float[] r = { .081f,.096f,.104f,.092f,.127f,.167f,.221f,.248f,.268f,.259f,.237f,.176f,.114f,.049f,.002f };
            int[] paint = { Husk,Ash,Bruise,Iron,Tarnish,Brass,Tarnish,Brass,Gold,Brass,0xA46137,Husk,Velvet,Throat,Throat };
            Vector3 Shell(int j, float a)
            {
                float stretch = Clamp01((r[j]-.084f)*6), x = Cos(a), y = Sin(a);
                float ripple = stretch * (.075f * Sin(5*a) + .047f * Sin(3*a + s) + .103f*y);
                return axis * (z[j] + stretch * (.026f * Sin(3*a+s) - .042f*y)) +
                    r[j] * (1+ripple) * (across * (.79f*x - s*.29f*y) + up * (y*(1+.34f*stretch)));
            }
            bell.Skin(z.Length, 36, Shell, (j, a) => paint[j]);
            for (int i = 0; i < 9; ++i)
            {
                float a = i * (2*PI/9);
                bell.Tendon(Iron,.013f,Shell(3,a), Shell(5,a),Shell(6,a),Shell(8,a),Tarnish);
            }
            for (int i = 0; i < 3; ++i)
                bell.Ring(i == 1 ? Brass : Iron, axis * (.097f + .039f*i), axis, .1f + .008f*i,.012f,16);
            // Inner acoustic folds travel all the way to the small red membrane.
            for (int i = 0; i < 13; ++i)
            {
                float a = i * (2*PI/13);
                bell.Tendon(Vein, .006f, Shell(12,a), Shell(11,a)*.98f + axis*.016f,
                    Shell(10,a)*.96f + axis*.016f, Shell(9,a), Bruise);
            }
            bell.Oval(Signal, axis*.23f, V(.043f,.071f,.04f), default, 10);
            bell.Bake(this, ear);
        }


        // The revenant still wears a conductor's uniform; the paper of its ticket
        // has picked up an imprint of a face. No live material or mesh swaps.
        Puppet MakeStowaway(Transform root)
        {
            var p = new Puppet { root = Joint(root, "Безбилетник") };
            p.body = Joint(p.root, "Torn coat");
            p.head = Joint(p.body, "Punch", V(0, 1.982f, .156f));
            p.head.localRotation = Quaternion.Euler(7,-3,14);
            var coat = new Sculpt();
            // Front hem cut away over the boots. Long fluted tails end in ragged points.
            Vector3 Tail(int j, float a)
            {
                float t = j / 12f, drop = 1-t;
                float fold = Sin(11*a + 1.5f*t) + .6f*Sin(7*a - 1.4f*t);
                float r = .209f + drop * (.157f + .036f*fold) + .008f * Sin(4*a+11*t);
                float hem = .21f + .072f*Sin(9*a) + .087f*Sin(17*a) + .47f*Pow(Max(0,Sin(a)),8);
                return V(Cos(a)*r, Lerp(hem, 1.315f,t), -.048f - .117f*drop + .906f*r*Sin(a));
            }
            coat.Skin(13,64,Tail,(j,a) => j == 0 ? 0x775046 : j < 3 ? 0x302831 : j < 7 ? Coal : Ink);
            coat.Skin(7,64,(j,a) => Tail(12-2*j,a), (j,a) => j < 5 ? Pitch : 0x35212A);
            coat.Loft(Serge, 36, .035f, S(0,1.228f,-.044f,.225f,.177f,Coal),
                S(0,1.34f,-.046f,.223f,.189f,Ink), S(0,1.399f,-.046f,.246f,.205f),
                S(.015f,1.484f,-.043f,.257f,.201f), S(.009f,1.587f,-.029f,.295f,.225f),
                S(0,1.684f,-.017f,.424f,.247f), S(-.009f,1.762f,-.007f,.418f,.216f,Ink),
                S(0,1.813f,.016f,.196f,.159f), S(0,1.82f,.02f,.064f,.05f));
            coat.Loft(Bruise, 20, .04f, S(0,1.714f,.014f,.132f,.106f),
                S(.027f,1.876f,.067f,.077f,.094f), S(-.01f,2.079f,.153f,.103f,.125f));
            coat.Loft(Velvet, 32, .03f, S(0,1.701f,.046f,.169f,.13f),
                S(0,1.794f,.029f,.221f,.175f), S(0,1.868f,.005f,.239f,.152f,0xB44330),
                S(0,1.871f,.005f,.229f,.143f,Tarnish), S(0,1.756f,.034f,.101f,.116f,Pitch));
            coat.Loft(0x837565,18,.064f,S(0,1.485f,.176f,.022f,.019f),
                S(.001f,1.602f,.207f,.087f,.028f),S(0,1.706f,.216f,.103f,.03f),
                S(.005f,1.779f,.187f,.129f,.047f,Parchment),S(0,1.799f,.154f,.054f,.027f));
            coat.Loft(Pitch,14,.11f,S(-.021f,1.453f,.206f,.016f,.007f),
                S(.002f,1.563f,.238f,.039f,.013f),S(-.014f,1.687f,.246f,.027f,.021f),
                S(-.005f,1.719f,.232f,.046f,.038f,Iron), S(0,1.758f,.214f,.058f,.044f));
            coat.Loft(Hide, 28, 0, S(0,1.243f,-.044f,.234f,.191f), S(0,1.289f,-.044f,.234f,.2f),
                S(0,1.317f,-.044f,.23f,.199f,Leather));
            coat.Box(Brass, V(0,1.28f,.159f), V(.108f,.072f,.016f));
            coat.Box(Hide, V(0,1.28f,.171f), V(.079f,.049f,.016f));
            var watch = V(-.137f,1.415f,.171f);
            coat.Rod(Brass,watch,watch + V(0,0,.027f),.061f);
            coat.Rod(Parchment,watch+V(0,0,.027f),watch+V(0,0,.033f),.05f);
            coat.Rod(Pitch,watch+V(0,0,.036f),watch+V(0,.044f,.036f),.004f);
            for (int j = 0; j < 12; ++j)
            {
                float t = j / 11f;
                coat.Ring(Brass,V(-.137f + t * .18f,1.476f-.045f*Sin(t*PI),.195f+.035f*t),
                    j % 2 == 0 ? Vector3.forward : Vector3.up,.011f,.003f,8,4);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Silk revers, braid, worn epaulettes and hanging fringe.
                coat.Loft(Velvet, 14, 0, S(s*.012f,1.349f,.163f,.008f,.009f),
                    S(s*.059f,1.467f,.183f,.041f,.024f), S(s*.106f,1.567f,.203f,.064f,.028f),
                    S(s*.186f,1.688f,.178f,.104f,.044f,0xA72F2F),
                    S(s*.166f,1.701f,.179f,.048f,.028f,Husk), S(s*.19f,1.74f,.154f,.079f,.042f,0xA03331),
                    S(s*.136f,1.817f,.12f,.064f,.043f), S(s*.123f,1.843f,.067f,.023f,.015f));
                coat.Tendon(Tarnish,.008f,V(s*.011f,1.349f,.174f),V(s*.064f,1.47f,.217f),
                    V(s*.119f,1.569f,.237f),V(s*.246f,1.697f,.22f));
                for (int i = 0; i < 4; ++i)
                    coat.Oval(Tarnish,V(s*(.055f+.026f*i),1.36f+i*.091f,.161f+.024f*i),
                        V(.037f,.041f,.023f),default,10);
                coat.Loft(Tarnish, 16, 0, S(s*.371f,1.748f,0,.103f,.109f),
                    S(s*.36f,1.785f,.012f,.137f,.132f), S(s*.329f,1.815f,.013f,.113f,.105f,Brass),
                    S(s*.303f,1.834f,.007f,.009f));
                for (int i = -4; i <= 4; ++i)
                {
                    Vector3 a = V(s*(.487f-i*i*.004f),1.785f,.03f*i);
                    coat.Tendon(Brass,.011f,a,a+V(s*.019f,-.038f,.005f),a+V(s*.029f,-.108f,.008f),
                        a+V(s*.021f,-.154f+.032f*Sin(3*i+s),.014f),Tarnish);
                }
                var arm = Joint(p.body, "Cuff", V(s*.368f,1.714f,0));
                var sleeve = new Sculpt();
                sleeve.Loft(Ink, 20, -1, S(-s*.045f,.058f,.003f,.088f),
                    S(.014f*s,-.022f,0,.141f,.144f,Serge), S(.043f*s,-.137f,-.022f,.125f),
                    S(.097f*s,-.291f,-.083f,.097f), S(.134f*s,-.408f,-.11f,.087f,0,Serge),
                    S(.133f*s,-.449f,-.127f,.103f), S(.139f*s,-.473f,-.136f,.076f,0,Coal),
                    S(.145f*s,-.524f,-.149f,.104f), S(.148f*s,-.551f,-.156f,.088f),
                    S(.156f*s,-.642f,-.14f,.079f,0,Coal), S(.151f*s,-.691f,-.077f,.103f),
                    S(.124f*s,-.819f,.026f,.077f), S(.107f*s,-.923f,.111f,.092f,0,Velvet),
                    S(.103f*s,-.94f,.121f,.096f,0,Tarnish), S(.099f*s,-.969f,.14f,.097f,0,Brass),
                    S(.094f*s,-.98f,.15f,.101f,0,Velvet), S(.091f*s,-1.022f,.183f,.113f),
                    S(.091f*s,-1.021f,.177f,.047f,0,Pitch));
                sleeve.Bake(this,arm);
                var wrist = Joint(arm, "Clutch", V(.091f*s,-1.016f,.163f));
                arm.localRotation = Quaternion.Euler(s < 0 ? -23 : 4,0,9*s);
                wrist.localRotation = Quaternion.Euler(15,27*s,-18*s);
                var hand = new Sculpt();
                hand.Loft(Ash, 16, 0, S(0,-.157f,.036f,.065f,.031f,Bruise),
                    S(-s*.01f,-.129f,.029f,.091f,.048f), S(-s*.01f,-.061f,.011f,.063f,.043f),
                    S(0,.014f,0,.046f,.052f), S(0,.061f,-.031f,.049f,.04f,Bruise));
                for (int i = 0; i < 4; ++i)
                {
                    float f = s*(i-1.5f), length = .373f - .028f*Abs(i-1) - (s>0 ? .022f : 0);
                    hand.Tendon(Ash,.019f,V(.039f*f,-.122f,.045f),V(.059f*f,-.227f,.066f),
                        V(.078f*f,-length,.114f - .018f*i),V(.049f*f-s*.021f,-length-.019f,.241f-.023f*i),Bruise);
                    hand.Tendon(0x886762,.009f,V(.014f*f,-.021f,.049f), V(.026f*f,-.068f,.057f),
                        V(.041f*f,-.128f,.08f),V(.054f*f,-.195f,.076f));
                }
                hand.Tendon(Ash,.024f,V(-s*.037f,-.057f,.014f),V(-s*.121f,-.102f,.06f),
                    V(-s*.156f,-.186f,.145f),V(-s*.093f,-.208f,.211f),Bruise);
                hand.Bake(this,wrist);
                var leg = Joint(p.body,"Stilt",V(s*.134f,.958f,0));
                var boot = new Sculpt();
                boot.Loft(Coal,16,.049f,S(0,-.861f,0,.072f),S(-s*.026f,-.757f,-.016f,.073f),
                    S(-s*.017f,-.624f,.013f,.081f),S(s*.036f,-.453f,.098f,.064f),
                    S(s*.033f,-.411f,.11f,.083f),S(0,0,0,.087f));
                boot.Loft(Pitch, 20,0,S(0,-.955f,.081f,.082f,.184f),S(0,-.936f,.089f,.092f,.19f,Iron),
                    S(0,-.92f,.093f,.092f,.189f),S(0,-.867f,.065f,.082f,.154f),
                    S(0,-.817f,.007f,.074f,.104f),S(0,-.746f,-.014f,.082f,.081f,Iron));
                boot.Bake(this,leg);
                if (s < 0) { p.handL = wrist; p.left = arm; p.legL = leg; }
                else { p.handR = wrist; p.right = arm; p.legR = leg; }
            }
            coat.Bake(this,p.body);
            MakeMask(p.head);
            return p;
        }

        void MakeMask(Transform head)
        {
            var mask = new Sculpt();
            // Carve eye sockets and a long, crooked, hollow cheek into a single surface.
            void Face(int j, float a, out Vector3 point, out int colour)
            {
                float t = j / 46f, y = -.24f+.526f*t, side = Cos(a), front = Sin(a);
                float x = side * (.129f+.081f*t) * Pow(Max(.00001f,Sin(PI*t)),.29f);
                float z = .194f * front * Pow(Max(.00001f,Sin(PI*t)),.36f) + .031f;
                colour = front < -.12f ? Iron : front < .27f ? Ash : j < 8 ? 0x937156 : Parchment;
                if (front > 0)
                {
                    float dx = (Abs(x)-.071f) / .064f;
                    float dy = (y-.074f-x*.089f-.019f*dx) / (x < 0 ? .036f : .053f);
                    float orbit = dx*dx+dy*dy;
                    float hollow = SmoothStep(1,0,(orbit-.33f)*.81f);
                    float ridge = .018f*Exp(-2.2f*(orbit-1.6f)*(orbit-1.6f));
                    z += front * (.022f*Cos(y*28) - .098f*hollow + ridge + .047f*Exp(-2243*x*x-186*y*y));
                    z -= front * .03f * Exp(-788*(Abs(x)-.116f)*(Abs(x)-.116f)-324*(y+.047f)*(y+.047f));
                    if (orbit < 1.15f) colour = Throat;
                    else if (orbit < 1.43f) colour = Bruise;
                    else if (orbit < 2.47f) colour = Ash;
                    else if (Abs(x) > .097f && y < .047f) colour = 0x9D8269;
                }
                point = V(x-.032f*(1-t)*(1-t),y,z);
            }
            mask.Skin(47,84,(j,a) => { Face(j,a,out var point,out _); return point; },
                (j,a) => { Face(j,a,out _,out int colour); return colour; });
            mask.Loft(Throat, 28,0,S(-.04f,-.188f,.14f,.012f,.01f),S(-.039f,-.153f,.156f,.059f,.029f),
                S(-.022f,-.095f,.181f,.074f,.04f),S(-.016f,-.054f,.202f,.097f,.053f),
                S(-.009f,-.027f,.222f,.106f,.05f),S(-.004f,-.019f,.238f,.039f,.026f));
            for (int s = -1; s <= 1; s += 2)
            {
                var socket = V(s*.065f-.005f,.072f+s*.007f,.145f);
                mask.Ring(Husk,socket,Vector3.forward,.015f,.005f,20);
                mask.Oval(Signal,socket,V(.021f,s<0 ? .023f : .032f,.028f),default,20);
                mask.Oval(Pitch,socket+V(0,.001f,.013f),V(.006f,.018f,.006f),default,12);
                mask.Oval(Bone,socket+V(.004f,.006f,.014f),V(.004f,.004f,.004f),default,10);
                for (int j = 0; j < 4; ++j)
                {
                    float y = .129f - .041f*j;
                    float x = s*(.138f-.005f*j)-.009f;
                    float z = .154f-.006f*j;
                    mask.Tendon(Tarnish,.003f,V(x,y+.033f,z-.025f),V(x+s*.014f,y+.025f,z+.031f),
                        V(x+s*.014f,y+.003f,z+.032f),V(x,y-.009f,z-.02f),Iron);
                }
                mask.Tendon(Throat,.008f,V(s*.09f,.046f,.144f),V(s*.096f,.019f,.176f),
                    V(s*.108f,-.019f,.167f),V(s*.088f,-.104f,.114f));
                mask.Tendon(Bruise,.004f,V(s*.079f,.043f,.169f),V(s*.081f,.024f,.196f),
                    V(s*.091f,.004f,.2f),V(s*.11f,-.038f,.151f));
                mask.Tendon(0x664238,.003f,V(s*.101f,.116f,.156f),V(s*.11f,.142f,.141f),
                    V(s*.097f,.158f,.155f),V(s*.099f,.191f,.16f));
                for (int i = 0; i < 7; ++i)
                    mask.Oval(Pitch,V(s*(.148f-.005f*i)-.009f,.162f-.041f*i,.145f-.006f*i),
                        V(.025f,.019f,.054f),V(0,s*39,0),8);
            }
            for (int i = -4; i <= 4; ++i)
            {
                float x = i*.02f;
                var a = V(x-.012f,-.012f+.006f*Sin(i),.266f-x*x*5);
                mask.Tendon(Ash,.011f,a,a+V(0,-.012f,.006f),a+V(0,-.027f,.006f),
                    a+V(-.007f,-.059f-.016f*Sin(2*i),-.005f),Ivory);
                var b = V(.61f*x-.033f,-.156f+.004f*Abs(i),.191f-2*x*x);
                mask.Tendon(Ash,.007f,b,b+V(0,.008f,.009f),b+V(0,.022f,.019f),
                    b+V(.005f,.054f+.016f*Sin(2*i),.031f),Ivory);
            }
            // A drooping lacquered peak with a dented crown and railway cockade.
            mask.Loft(Pitch,36,0,S(.011f,.176f,.073f,.15f,.199f),S(.011f,.19f,.091f,.226f,.263f),
                S(.012f,.203f,.092f,.232f,.265f,Iron),S(.009f,.226f,.043f,.214f,.217f));
            mask.Loft(Ink,36,.024f,S(0,.198f,.019f,.216f,.212f),S(0,.226f,.019f,.224f,.219f,Velvet),
                S(0,.281f,.016f,.227f,.219f,0xA63830),S(0,.29f,.007f,.228f,.221f,Tarnish),
                S(-.021f,.316f,.008f,.261f,.234f,Coal),S(-.052f,.373f,.025f,.309f,.284f),
                S(-.044f,.399f,.042f,.292f,.269f,Serge),S(-.04f,.405f,.041f,.245f,.224f),
                S(-.017f,.368f,.006f,.124f,.118f,Coal),S(0,.361f,.003f,.002f));
            mask.Ring(Brass,V(-.016f,.303f,.264f),Vector3.forward,.046f,.009f);
            mask.Box(Tarnish,V(-.016f,.303f,.264f),V(.036f,.036f,.015f),.003f,V(0,0,45));
            mask.Bake(this,head);
        }

        static void AnimateVisitor(float dt, Puppet p, Visitor visitor, int id)
        {
            bool chase = visitor.hunting;
            // Keep the entire gesture locked in the torch cone, down to the wrists.
            if (id == 1 && !chase && p.motion < .09f) return;
            p.pursuit = MoveTowards(p.pursuit,chase ? 1 : 0,dt*(chase ? 5.2f : 2.4f));
            float hunt = p.pursuit;
            p.clock += dt * (1.72f + hunt * 2.44f);
            float inhale = Sin(p.clock + .25f*Sin(2*p.clock));
            float snap = SmoothStep(0,1,(Sin(.84f*p.clock+.55f*Sin(p.clock))-.67f)*12);
            float gait = Clamp01(p.motion*2.7f);
            float step = Sin(p.stride)*gait, lift = Abs(step);
            if (id == 0)
            {
                p.body.localPosition = V(.028f*step,.026f*lift+.014f*inhale,.038f*hunt);
                p.body.localScale = V(1+.026f*inhale,1+.012f*inhale,1);
                p.head.localRotation = Quaternion.Euler(-6-15*hunt+3*step, (18*inhale-22*snap)*(1-hunt),
                    6*step+17*snap-4);
                p.jaw.localRotation = Quaternion.Euler(3+5*inhale+17*hunt+8*snap+3*Sin(16*p.clock),0,3*inhale);
                float listen = -5 + 9*inhale+18*snap;
                p.hornL.localRotation = Quaternion.Euler(listen,8+14*hunt,-4*step);
                p.hornR.localRotation = Quaternion.Euler(-listen,-5-14*hunt,4*step);
                p.left.localRotation = Quaternion.Euler(11*step,0,-6*Max(0,step));
                p.right.localRotation = Quaternion.Euler(-11*step,0,6*Max(0,-step));
            }
            else
            {
                p.body.localPosition = V(.034f*step,.028f*lift+.013f*inhale,0);
                p.body.localRotation = Quaternion.Euler(4*hunt, -7*step, 2*step);
                p.head.localRotation = Quaternion.Euler(8-4*inhale+6*hunt,-7*step,11-36*snap+3*inhale);
                p.left.localRotation = Quaternion.Euler(-12-69*hunt+11*step,0,-11);
                p.right.localRotation = Quaternion.Euler(4-53*hunt-12*step,0,8);
                p.handL.localRotation = Quaternion.Euler(-16*inhale-26*hunt,-26,13+25*snap);
                p.handR.localRotation = Quaternion.Euler(13*inhale-24*hunt,19,-18-14*snap);
            }
            p.legL.localRotation = Quaternion.Euler(-18*step,0,0);
            p.legR.localRotation = Quaternion.Euler(18*step,0,0);
        }
    }
}
