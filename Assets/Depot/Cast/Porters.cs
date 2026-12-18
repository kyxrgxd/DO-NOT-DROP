using UnityEngine;

namespace Depot
{
    public sealed partial class Cast
    {
        Transform MakeTorch(Transform parent, bool view, out Transform dial)
        {
            var tr = Joint(parent, "Switchman's lantern");
            var s = new Sculpt();
            // The battery pack, ribbed leather handle and turned brass reflector.
            void Mill(int color, float a, float b, float r, float r2 = -1) =>
                s.Rod(color, V(0, 0, a), V(0, 0, b), r, r2, 32);
            Mill(Rubber, -.12f, .134f, .068f);
            Mill(Brass, -.128f, -.083f, .073f);
            Mill(Ink, -.131f, -.114f, .067f);
            Mill(Coal, -.134f, -.129f, .053f);
            Mill(0x285C5B, -.135f, -.132f, .048f);
            for (int j = 0; j < 12; j++)
            {
                float z = -.083f + .016f * j;
                Mill(j % 5 == 0 ? Brass : Ink, z, z + .010f, .07f);
            }
            Mill(Brass, .094f, .126f, .077f);
            Mill(0xF5A329, .121f, .185f, .074f, .112f);
            Mill(Brass, .163f, .177f, .106f, .112f);
            Mill(Coal, .178f, .238f, .117f);
            Mill(Brass, .194f, .211f, .121f);
            Mill(Gold, .231f, .242f, .116f);
            Mill(Ink, .241f, .25f, .107f);
            Mill(Bone, .25f, .251f, .094f);
            Mill(Steel, .251f, .252f, .069f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f;
                var dir = Quaternion.Euler(0, 0, a);
                s.Box(Ink, dir * V(0, .116f, .22f), V(.018f, .014f, .037f), .003f, V(0, 0, a));
                s.Box(i % 4 == 0 ? Gold : Steel, dir * V(0, .04f, -.136f),
                    V(.003f, i % 4 == 0 ? .012f : .005f, .002f), .0008f, V(0, 0, a));
            }
            s.Rod(Brass, V(0, 0, -.139f), V(0, 0, -.135f), .012f);
            s.Ring(Gold, V(0, 0, -.134f), Vector3.forward, .054f, .003f, 32);
            s.Ring(Coal, V(0, 0, -.138f), Vector3.forward, .019f, .0016f);
            s.Ring(Gold, V(0, 0, .24f), Vector3.forward, .112f, .006f, 32);
            for (int i = 0; i < 10; i++)
            {
                var r = Quaternion.Euler(0, 0, 45 + i * 29);
                s.Rod(i < 3 ? Red : i < 8 ? Bone : 0x76E2C2,
                    r * V(0, .026f, -.137f), r * V(0, .033f, -.137f), .0014f, -1, 6);
            }
            for (int i = 0; i < 8; i++)
            {
                var r = Quaternion.Euler(0, 0, 22.5f + i * 45);
                s.Rod(Brass, r * V(0, .061f, -.136f), r * V(0, .061f, -.129f), .0042f, -1, 6);
                s.Rod(Coal, r * V(.002f, .061f, -.1362f), r * V(-.002f, .061f, -.1362f), .0008f, -1, 5);
            }
            s.Box(Ink, V(0, .076f, .079f), V(.063f, .041f, .082f), .01f);
            s.Box(Red, V(0, .099f, .079f), V(.047f, .018f, .061f), .008f, V(9, 0, 0));
            for (int i = -1; i <= 1; i++)
                s.Box(Leather, V(0, .108f - i * .002f, .079f + i * .014f), V(.036f, .004f, .004f), .001f);
            if (view)
            {
                // Thumb, separate curled fingers and a cuff with a reflective welt.
                s.Rod(Ink, V(.067f, -.134f, .016f), V(.14f, -.26f, -.18f), .095f, .135f);
                s.Rod(Brass, V(.06f, -.125f, .028f), V(.069f, -.142f, .011f), .102f);
                s.Oval(Hide, V(.053f, -.074f, .005f), V(.194f, .168f, .17f));
                for (int i = 0; i < 4; i++)
                {
                    float z = .059f - .04f * i;
                    s.Oval(Hide, V(-.049f, -.056f, z), V(.103f, .085f, .046f), V(0, 0, 34));
                    s.Oval(Leather, V(-.075f, -.017f, z), V(.046f, .075f, .046f), V(0, 0, 12));
                }
                s.Oval(Leather, V(.095f, .012f, 0), V(.076f, .143f, .09f), V(-12, 0, 21));
                s.Oval(Leather, V(.055f, .062f, .034f), V(.127f, .061f, .081f), V(3, 18, -22));
                s.Oval(Stitch, V(.038f, .085f, .018f), V(.061f, .014f, .04f), V(3, 18, -20));
                for (int i = 0; i < 5; i++)
                {
                    float x = .031f + i * .014f;
                    s.Rod(Brass, V(x, .083f - .004f * i, -.002f), V(x + .006f, .081f - .004f * i, -.002f), .0018f, -1, 6);
                }
            }
            s.Bake(this, tr, !view);
            dial = Joint(tr, "Charge");
            var marks = new Sculpt();
            marks.Box(Mint, V(.009f, .009f, -.139f), V(.005f, .038f, .002f), .0005f, V(0, 0, -44));
            marks.Rod(Mint, V(0, 0, -.14f), V(0, 0, -.138f), .006f);
            marks.Rod(Mint, V(0, 0, .252f), V(0, 0, .253f), .093f);
            marks.Bake(this, dial, false);
            return tr;
        }

        Transform MakeHand(Transform parent)
        {
            var hand = Joint(parent, "Gloved grip");
            var glove = new Sculpt();
            glove.Rod(Ink, V(-.105f, 0, 0), V(-.36f, -.15f, -.32f), .089f, .128f);
            glove.Rod(Brass, V(-.116f, 0, -.01f), V(-.143f, -.018f, -.044f), .093f);
            glove.Oval(Hide, V(-.035f, .036f, -.012f), V(.215f, .141f, .152f));
            for (int i = 0; i < 4; i++)
            {
                float x = -.071f + i * .047f;
                glove.Oval(Leather, V(x, .035f, .029f), V(.055f, .106f, .099f));
                glove.Oval(Hide, V(x, -.011f, .027f), V(.049f, .059f, .081f));
                glove.Oval(Stitch, V(x, .084f, .032f), V(.033f, .015f, .046f), V(0, 0, 5));
                glove.Rod(Stitch, V(x, .104f, -.025f), V(x - .047f, .084f, -.067f), .0028f, -1, 7);
            }
            glove.Oval(Leather, V(-.016f, -.004f, -.054f), V(.167f, .068f, .067f), V(0, 0, 16));
            glove.Bake(this, hand, false);
            return hand;
        }

        Puppet MakePorter(Transform root, int id, bool live = true)
        {
            int coat = Livery[id];
            var p = new Puppet { root = Joint(root, "Porter " + (id + 1)) };
            p.body = Joint(p.root, "Uniform");
            p.head = Joint(p.body, "Pilot hood", V(0, 1.488f, .027f));
            var body = new Sculpt();
            var head = new Sculpt();
            body.Oval(Ink, V(0, .71f, 0), V(.54f, .41f, .4f));
            body.Oval(coat, V(0, 1.027f, 0), V(.598f, .744f, .476f));
            body.Oval(Coal, V(0, .844f, 0), V(.584f, .179f, .452f));
            body.Box(Brass, V(0, .845f, .225f), V(.129f, .082f, .024f));
            body.Oval(Rubber, V(0, 1.324f, 0), V(.57f, .231f, .487f));
            body.Oval(Brass, V(0, 1.344f, 0), V(.595f, .095f, .512f));
            body.Box(Hide, V(0, 1.042f, -.247f), V(.475f, .493f, .18f), .069f);
            body.Box(Leather, V(0, 1.208f, -.298f), V(.476f, .163f, .114f), .048f);
            body.Box(Brass, V(0, 1.213f, -.36f), V(.156f, .081f, .012f));
            body.Box(Coal, V(0, 1.213f, -.368f), V(.132f, .058f, .01f));
            for (int j = 0; j <= id; j++)
                body.Rod(Badge, V((j - .5f * id) * .026f, 1.195f, -.375f), V((j - .5f * id) * .026f, 1.23f, -.375f), .006f);
            for (int j = 0; j < 5; j++)
                body.Box(j == 2 ? Brass : Ink, V(0, .917f + j * .059f, -.34f), V(.337f, .036f, .036f));
            head.Oval(Coal, V(0, .06f, 0), V(.586f, .502f, .546f));
            head.Rod(coat, V(0, .207f, 0), V(0, .355f, 0), .259f, .3f, 24);
            head.Rod(Brass, V(0, .226f, 0), V(0, .25f, 0), .283f);
            head.Oval(coat, V(0, .358f, 0), V(.62f, .07f, .62f));
            head.Oval(Ink, V(0, .196f, .179f), V(.522f, .051f, .427f));
            head.Box(Brass, V(0, .283f, .286f), V(.082f, .082f, .018f), .007f, V(0, 0, 45));
            head.Oval(Badge, V(0, .284f, .3f), V(.049f, .049f, .023f));
            head.Ring(Brass, V(0, .344f, 0), Vector3.up, .298f, .009f, 32);
            head.Ring(0x30222A, V(0, .081f, 0), Vector3.up, .271f, .036f);
            head.Rod(Brass, V(-.084f, .083f, .262f), V(.084f, .083f, .262f), .023f);
            // Brass signal whistle and the round, slightly startled inspection goggles.
            head.Rod(Brass, V(0, -.067f, .183f), V(0, -.082f, .31f), .082f, .045f);
            head.Rod(Gold, V(0, -.082f, .304f), V(0, -.08f, .357f), .046f, .082f);
            head.Rod(Coal, V(0, -.08f, .357f), V(0, -.08f, .361f), .068f);
            head.Ring(Gold, V(0, -.08f, .358f), Vector3.forward, .077f, .009f);
            for (int j = -2; j <= 2; j++)
            {
                float half = Mathf.Sqrt(.066f * .066f - .023f * .023f * j * j);
                head.Rod(Brass, V(-half, -.08f + j * .023f, .362f), V(half, -.08f + j * .023f, .362f), .004f);
            }

            for (int sign = -1; sign <= 1; sign += 2)
            {
                body.Box(Ink, V(sign * .162f, 1.114f, .177f), V(.05f, .383f, .068f), .017f, V(-17, 0, sign * -12));
                body.Box(Brass, V(sign * .181f, 1.175f, .185f), V(.077f, .061f, .044f), .009f, V(-17, 0, sign * -12));
                body.Box(Ink, V(sign * .181f, 1.175f, .208f), V(.046f, .024f, .013f), .004f, V(-17, 0, sign * -12));
                body.Box(Leather, V(sign * .242f, .852f, .047f), V(.142f, .176f, .191f), .034f);
                body.Box(Hide, V(sign * .242f, .89f, .122f), V(.148f, .091f, .059f), .025f);
                body.Oval(Gold, V(sign * .242f, .871f, .154f), V(.03f, .031f, .019f));
                body.Box(Ink, V(sign * .177f, 1.057f, -.344f), V(.047f, .41f, .046f), .009f);
                body.Box(Brass, V(sign * .177f, .967f, -.373f), V(.071f, .058f, .019f));
                for (int j = 0; j < 3; j++)
                    head.Box(Gold, V(sign * (.065f + .009f * j), .264f + j * .013f, .283f),
                        V(.051f + .014f * j, .008f, .016f), .003f, V(0, sign * 14, sign * 9));
                for (int j = 0; j < 3; j++)
                    body.Oval(Gold, V(sign * .073f, .977f + .093f * j, j == 2 ? .211f : .23f), V(.039f, .039f, .032f));
                head.Oval(Brass, V(sign * .119f, .074f, .227f), V(.245f, .237f, .147f));
                head.Oval(0x173B46, V(sign * .119f, .074f, .248f), V(.207f, .201f, .132f));
                head.Ring(Gold, V(sign * .119f, .074f, .273f), Vector3.forward, .095f, .008f);
                head.Oval(Mint, V(sign * .104f, .072f, .313f), V(.036f, .101f, .017f));
                head.Oval(Bone, V(sign * .119f - .044f, .122f, .303f), V(.043f, .025f, .012f));
                head.Oval(coat, V(sign * .274f, .043f, -.021f), V(.139f, .25f, .202f));
                head.Rod(Brass, V(sign * .318f, .046f, -.017f), V(sign * .35f, .046f, -.017f), .081f);
                head.Rod(Ink, V(sign * .35f, .046f, -.017f), V(sign * .36f, .046f, -.017f), .068f);
                for (int j = -1; j <= 1; j++)
                    head.Rod(Steel, V(sign * .361f, .046f + j * .024f, -.057f), V(sign * .361f, .046f + j * .024f, .023f), .005f);
                var leg = Joint(p.body, "Boot", V(sign * .146f, .641f, 0));
                var shoe = new Sculpt();
                shoe.Rod(Ink, default, V(0, -.434f, 0), .133f, .102f);
                shoe.Rod(coat, V(0, -.3f, 0), V(0, -.369f, 0), .115f);
                shoe.Oval(Coal, V(0, -.49f, .029f), V(.242f, .279f, .329f));
                shoe.Box(Rubber, V(0, -.578f, .064f), V(.238f, .127f, .383f), .056f);
                shoe.Box(Leather, V(0, -.591f, .065f), V(.242f, .042f, .388f), .019f);
                shoe.Rod(Brass, V(0, -.392f, 0), V(0, -.415f, 0), .119f);
                for (int j = 0; j < 3; j++)
                    shoe.Rod(Steel, V(-.054f, -.418f - j * .022f, .143f + j * .013f), V(.054f, -.418f - j * .022f, .143f + j * .013f), .007f);
                shoe.Bake(this, leg);
                if (sign < 0) p.legL = leg; else p.legR = leg;
                var arm = Joint(p.body, "Sleeve", V(sign * .307f, 1.241f, 0));
                var sleeve = new Sculpt();
                var elbow = V(sign * .054f, -.314f, .042f);
                var palm = sign < 0 ? V(-.032f, -.515f, .099f) : V(.02f, -.254f, .356f);
                sleeve.Oval(coat, default, V(.256f, .248f, .289f));
                sleeve.Rod(coat, default, elbow, .122f, .097f);
                sleeve.Rod(Ink, elbow * .41f, elbow * .61f, .119f, .116f);
                sleeve.Rod(Bone, elbow * .48f, elbow * .54f, .121f);
                sleeve.Rod(Brass, V(sign * .117f, 0, 0), V(sign * .134f, 0, 0), .066f);
                sleeve.Rod(Ink, V(sign * .134f, 0, 0), V(sign * .139f, 0, 0), .056f);
                sleeve.Box(Badge, V(sign * .143f, 0, 0), V(.01f, .049f, .049f), .003f, V(45, 0, 0));
                sleeve.Rod(Ink, elbow, palm, .105f, .084f);
                sleeve.Rod(Gold, Vector3.Lerp(elbow, palm, .42f), Vector3.Lerp(elbow, palm, .55f), .101f);
                sleeve.Oval(Hide, palm, V(.21f, .206f, .21f));
                for (int j = -1; j <= 1; j++)
                    sleeve.Oval(Leather, palm + V(.034f * sign, j * .041f, .058f), V(.113f, .048f, .088f));
                sleeve.Bake(this, arm);
                if (sign < 0)
                {
                    p.left = arm;
                    p.pull = Joint(arm, "Handle", palm);
                }
                else
                {
                    p.right = arm;
                    p.lamp = MakeTorch(arm, false, out p.lampFace);
                    p.lamp.localPosition = palm + V(0, .065f, 0);
                    if (live)
                    {
                        p.spot = Spotlight(p.lampFace, false);
                        p.spot.transform.localPosition = V(0, 0, .266f);
                    }
                }
            }
            body.Bake(this, p.body);
            head.Bake(this, p.head);
            return p;
        }
    }
}
