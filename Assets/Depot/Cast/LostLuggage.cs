using UnityEngine;

namespace Depot
{
    public sealed partial class Cast
    {
        const float HandleHeight = .551f;
        const int Amber = 0xD54E0B, Honey = 0xFFA127;
        static readonly int[] LuggageColors = { 0xFFB32B, 0xA72A38, 0x21A9A2, 0x8B6CA9, 0x32353B, 0xF5DCC1 };

        MeshRenderer MakeBag(Transform root, int id)
        {
            var tr = Joint(root, "Lost property • 0" + (id + 1));
            var m = new Sculpt();
            int color = LuggageColors[id];
            int band = id == 4 ? 0xFA6926 : id == 5 ? Red : id == 2 ? Bone : Hide;
            if (id == 3)
            {
                m.Rod(color, V(0, .01f, 0), V(0, .401f, 0), .309f, .324f, 32);
                m.Rod(0xB899C7, V(0, .361f, 0), V(0, .438f, 0), .339f, -1, 32);
                m.Rod(Brass, V(0, .355f, 0), V(0, .375f, 0), .341f, -1, 32);
                m.Rod(Brass, default, V(0, .032f, 0), .316f, -1, 32);
                m.Ring(Gold, V(0, .438f, 0), Vector3.up, .319f, .007f, 40);
                m.Ring(0x7B507E, V(0, .438f, 0), Vector3.up, .264f, .005f, 40);
                for (int j = 0; j < 16; j++)
                {
                    float a = j * 22.5f;
                    Vector3 pin = Quaternion.Euler(0, a, 0) * V(0, .232f, .316f);
                    m.Box(Gold, pin, V(.052f, .052f, .008f), .003f, V(0, a, 45));
                    var q = Quaternion.Euler(0, a, 0);
                    m.Oval(Brass, q * V(0, .398f, .338f), V(.019f, .019f, .019f), default, 8);
                    m.Rod(Bone, q * V(-.024f, .441f, .29f), q * V(.024f, .441f, .29f), .003f, -1, 6);
                }
            }
            else if (id == 1)
            {
                m.Box(color, V(0, .156f, 0), V(.682f, .303f, .344f), .095f);
                m.Oval(color, V(0, .24f, 0), V(.693f, .384f, .337f));
                for (int side = -1; side <= 1; side += 2)
                {
                    m.Box(Hide, V(0, .154f, side * .174f), V(.476f, .204f, .023f), .01f);
                    m.Box(Bone, V(0, .17f, side * .19f), V(.149f, .051f, .012f));
                    m.Box(Bone, V(0, .17f, side * .19f), V(.05f, .148f, .014f));
                    for (int j = -1; j <= 1; j += 2)
                    {
                        m.Box(Leather, V(j * .226f, .169f, side * .183f), V(.044f, .19f, .021f));
                        m.Box(Brass, V(j * .209f, .409f, side * .039f), V(.051f, .059f, .022f));
                        m.Oval(Gold, V(j * .226f, .224f, side * .198f), V(.021f, .021f, .012f));
                        m.Rod(Brass, V(j * .208f, .24f, side * .151f), V(j * .208f, .383f, side * .064f), .013f);
                    }
                    m.Rod(Gold, V(side * .302f, .2f, 0), V(side * .237f, .42f, 0), .017f);
                }
                m.Box(Brass, V(0, .417f, 0), V(.497f, .044f, .078f));
            }
            else
            {
                m.Box(color, V(0, .222f, 0), V(.69f, .434f, .3f), .062f);
                m.Box(band, V(0, .221f, 0), V(.704f, .451f, .028f), .012f);
                if (id == 4)
                    for (int j = -3; j <= 3; j++) m.Box(Ink, V(.051f * j, .219f, 0), V(.023f, .382f, .324f));
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    m.Box(band, V(sign * .202f, .223f, 0), V(.055f, .45f, .317f), .018f);
                    m.Box(Brass, V(sign * .203f, .448f, .005f), V(.081f, .024f, .085f), .008f);
                    m.Box(Ink, V(sign * .203f, .462f, .005f), V(.052f, .008f, .061f), .004f);
                    m.Rod(Gold, V(sign * .203f, .466f, -.027f), V(sign * .203f, .466f, .026f), .005f);
                    for (int j = 0; j < 7; j++)
                    {
                        float y = .107f + j * .029f;
                        for (int stitch = -1; stitch <= 1; stitch += 2)
                        {
                            float x = sign * .202f + stitch * .016f;
                            m.Rod(Stitch, V(x, y, -.158f), V(x, y + .017f, -.158f), .0025f, -1, 6);
                        }
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        m.Box(Brass, V(sign * .202f, .348f, .161f * side), V(.077f, .075f, .024f));
                        m.Box(Leather, V(sign * .202f, .352f, .175f * side), V(.047f, .035f, .008f));
                        for (int v = 0; v < 2; v++)
                        {
                            m.Box(id == 4 ? Steel : Brass, V(sign * .305f, .052f + .336f * v, .118f * side),
                                V(.093f, .092f, .084f), .028f);
                            m.Rod(Gold, V(sign * .296f, .052f + .336f * v, .157f * side),
                                V(sign * .296f, .052f + .336f * v, .165f * side), .012f, -1, 6);
                        }
                        m.Oval(Gold, V(sign * .299f, .436f, .108f * side), V(.027f, .009f, .027f), default, 8);
                    }
                }
                if (id == 5)
                {
                    m.Box(Red, V(0, .22f, 0), V(.699f, .051f, .331f));
                    for (int sign = -1; sign <= 1; sign += 2)
                        m.Oval(Red, V(sign * .08f, .245f, -.2f), V(.197f, .126f, .113f), V(0, 0, sign * 19));
                    m.Oval(0xF45740, V(0, .229f, -.229f), V(.11f, .11f, .106f));
                }
                if (id == 2)
                    for (int j = -2; j <= 2; j++)
                        m.Box(j % 2 == 0 ? Red : Ink, V(j * .06f, .221f, 0), V(.03f, .105f, .317f), .007f, V(0, 0, 26));
                if (id == 0)
                {
                    m.Box(Ink, V(-.041f, .177f, -.156f), V(.164f, .13f, .017f), .008f, V(0, 0, 13));
                    m.Oval(Bone, V(-.043f, .175f, -.17f), V(.094f, .094f, .021f));
                    m.Box(Red, V(-.043f, .175f, -.182f), V(.127f, .031f, .008f), .004f, V(0, 0, 13));
                    m.Box(Bone, V(-.039f, .442f, -.087f), V(.161f, .009f, .085f), .004f, V(0, -11, 0));
                    m.Ring(Red, V(-.084f, .448f, -.092f), Vector3.up, .025f, .004f, 16);
                    for (int i = 0; i < 3; i++)
                        m.Box(Ink, V(-.009f, .448f, -.104f + i * .014f), V(.072f, .005f, .006f), .002f, V(0, -11, 0));
                }
            }
            AddHandle(m, id);
            return m.Bake(this, tr);
        }

        // A pressed amber carboy in a leather cradle. Faceted ribs carry the highlights
        // even at floor level; the travelling tag leaves both faces of the glass visible.
        MeshRenderer MakeGlass(Transform root)
        {
            var flask = Joint(root, "Lost property • 02 • Fragile");
            var m = new Sculpt();
            var cracks = new Sculpt();
            m.Loft(Brass, 32, 0, S(0,.004f,0,.001f), S(0,.005f,0,.207f,.166f,Hide),
                S(0,.028f,0,.221f,.175f), S(0,.036f,0,.222f,.177f,Gold), S(0,.04f,0,.209f,.171f,Hide),
                S(0,.091f,0,.218f,.18f,Leather), S(0,.098f,0,.218f,.181f),
                S(0,.105f,0,.209f,.171f,Tarnish), S(0,.105f,0,.17f,.11f));
            // Thin bright flutes and an internal meniscus under the shoulder.
            float[] height = { .071f,.098f,.117f,.142f,.22f,.254f,.267f,.272f,.317f,.351f,.366f,.407f };
            float[] width = { .193f,.209f,.216f,.224f,.224f,.222f,.221f,.22f,.206f,.15f,.082f,.081f };
            int[] tint = { Amber,Amber,Honey,Amber,Amber,Honey,Honey,0x762E13,Amber,Honey,Amber,Tarnish };
            m.Skin(height.Length,64,(j,a) =>
            {
                float r = width[j] * (1 + Mathf.Cos(16*a)*.012f);
                return V(r*Mathf.Cos(a), height[j], .825f*r*Mathf.Sin(a));
            },(j,a) => Mathf.Cos(16*a) > .95f && j > 1 && j < 10 ? Honey : tint[j]);
            m.Loft(Brass,24,0,S(0,.361f,0,.087f),S(0,.38f,0,.094f),S(0,.386f,0,.081f,dye: Hide),
                S(0,.407f,0,.081f,dye: Leather),S(0,.412f,0,.098f),S(0,.432f,0,.097f),S(0,.435f,0,.001f));
            m.Box(Hide,V(0,.427f,0),V(.512f,.039f,.099f),.017f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Loft(Leather,12,0,S(.185f*s,.049f,0,.015f,.064f),S(.218f*s,.087f,0,.019f,.084f,Hide),
                    S(.243f*s,.177f,0,.016f,.081f),S(.246f*s,.306f,0,.015f,.073f),
                    S(.23f*s,.397f,0,.02f,.049f,Hide),S(.229f*s,.434f,0,.012f,.042f));
                for (int side = -1; side <= 1; side += 2)
                {
                    m.Rod(Brass,V(.194f*s,.063f,.09f*side),V(.217f*s,.31f,.077f*side),.008f,-1,8);
                    m.Rod(Gold,V(.217f*s,.31f,.077f*side),V(.155f*s,.432f,.041f*side),.008f,-1,8);
                    m.Oval(Gold,V(.217f*s,.31f,.077f*side),V(.03f,.03f,.03f),default,10);
                }
                // Long paired softbox reflections and a fractured star on both faces.
                Vector3 Glass(float x, float y) =>
                    V(x,y,s*(.19f*Mathf.Sqrt(1-x*x/.0502f) - .29f*Mathf.Max(0,y-.265f)));
                m.Tendon(Bone,.007f,Glass(-.126f,.287f),Glass(-.134f,.253f),
                    Glass(-.134f,.184f),Glass(-.129f,.156f),Honey);
                m.Tendon(Badge,.003f,Glass(-.109f,.267f),Glass(-.113f,.242f),
                    Glass(-.114f,.218f),Glass(-.111f,.204f));
                for (int i = 0; i < 8; ++i)
                {
                    float a = .24f + i*.7854f;
                    float dx = Mathf.Cos(a), dy = Mathf.Sin(a);
                    var hit = Glass(-.037f,.205f);
                    var kink = Glass(-.037f+.058f*dx,.205f+.042f*dy);
                    var split = Glass(-.019f+.083f*dx,.201f+.061f*dy);
                    var tip = Glass(-.033f+.122f*dx,.207f+.097f*dy);
                    cracks.Tendon(Pitch,.008f,hit,kink,split,tip);
                    var edge = V(.004f,.003f,s*.006f);
                    cracks.Tendon(Bone,.003f,hit+edge,kink+edge,split+edge,tip+edge);
                }
            }
            fractures = cracks.Bake(this,Joint(flask,"Cracked glass"),false);
            fractures.enabled = false;
            AddHandle(m, ShiftState.GlassBag,.065f);
            return m.Bake(this,flask);
        }

        // All luggage shares the same pickup origin and numbered route tag.
        static void AddHandle(Sculpt m, int id, float tagOffset = 0)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(Gold, V(side * .116f, .445f, 0), V(.069f, .044f, .073f));
                m.Rod(Brass, V(side * .116f, .448f, 0), V(side * .107f, HandleHeight, 0), .014f);
                m.Oval(Gold, V(side * .107f, HandleHeight, 0), V(.041f, .041f, .041f));
                float z = side * (id == 3 ? .344f : .195f);
                Vector3 tag = V(tagOffset, 0, z);
                m.Rod(Hide, V(.116f, HandleHeight, 0), tag + V(.104f, .423f, 0), .008f);
                m.Box(Ink, tag + V(.095f, .349f, 0), V(.124f, .185f, .022f), .01f, V(0, 0, -12));
                m.Box(Badge, tag + V(.095f, .349f, side * .014f), V(.108f, .17f, .011f), .005f, V(0, 0, -12));
                m.Oval(Hide, tag + V(.108f, .405f, side * .021f), V(.028f, .028f, .013f));
                m.Ring(Brass, tag + V(.108f, .405f, side * .027f), Vector3.forward, .016f, .004f, 12);
                m.Rod(Red, tag + V(.06f, .381f, side * .022f), tag + V(.146f, .363f, side * .022f), .004f, -1, 6);
                for (int k = 0; k <= id; k++)
                {
                    float x = (k - id * .5f) * .015f;
                    m.Box(Coal, tag + V(.089f + x, .323f - .21f * x, side * .022f), V(.008f, .061f, .009f), .002f, V(0, 0, -12));
                }
            }
            m.Rod(Hide, V(-.102f, HandleHeight, 0), V(.102f, HandleHeight, 0), .019f);
            for (int j = -4; j <= 4; j++)
                m.Ring(Leather, V(.021f * j, HandleHeight, 0), Vector3.right, .019f, .002f, 12, 4);
        }
    }
}
