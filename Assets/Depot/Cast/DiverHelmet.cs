using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        static void Barnacle(Sculpt shell, Vector3 at, Vector3 axis, float radius)
        {
            var top=at+axis*(radius*1.25f);
            shell.Rod(Verdigris,at,top,radius,radius*.61f,9);
            shell.Rod(Throat,top,top+axis*.002f,radius*.52f,-1,9);
            shell.Ring(Pewter,top,axis,radius*.56f,radius*.134f,9,5);
        }

        void MakeDiverHelmet(Puppet p)
        {
            var pot=new Sculpt();
            var front=Vector3.forward;
            // Hammered copper with a heavy detachable neck ring.
            pot.Loft(Copper,48,.009f,S(0,-.413f,-.076f,.141f,.177f,dye: Tar),
                S(0,-.354f,-.062f,.358f,.326f,dye: Verdigris),
                S(0,-.299f,-.049f,.387f,.332f,dye: Tarnish),
                S(0,-.277f,-.047f,.384f,.327f,dye: Brass),
                S(0,-.258f,-.046f,.307f,.262f,dye: Iron),
                S(0,-.229f,-.029f,.309f,.284f,dye: Verdigris),
                S(0,-.204f,-.01f,.332f,.308f,dye: Tarnish),
                S(0,-.139f,-.013f,.367f,.355f),S(0,-.02f,-.014f,.398f,.362f),
                S(0,.132f,-.018f,.382f,.339f),S(0,.209f,-.011f,.34f,.286f),
                S(.012f,.312f,-.013f,.253f,.201f,dye: Tarnish),
                S(.017f,.357f,-.022f,.163f,.142f,dye: Verdigris),
                S(.01f,.379f,-.028f,.055f,.079f),S(.011f,.379f,-.027f,.001f));
            for (int j=0;j<20;j++)
            {
                float a=j*PI*.1f;
                var lug=V(.375f*Cos(a),-.314f,.328f*Sin(a)-.039f);
                pot.Rod(Brass,lug,lug+V(Cos(a),0,Sin(a))*.025f,.022f,.019f,6);
            }
            // Air valve and a bent carrying handle, with sharp open shells.
            pot.Ring(Tarnish,V(-.04f,.357f,-.06f),front,.109f,.019f,28);
            var stem=V(-.151f,.289f,-.029f);
            var knob=V(-.216f,.425f,-.029f);
            var axis=(knob-stem).normalized;
            pot.Rod(Verdigris,stem,knob,.055f,.031f);
            pot.Ring(Red,knob,axis,.084f,.014f,24);
            pot.Rod(Tarnish,knob-.08f*front,knob+.08f*front,.009f);
            var cross=Vector3.Cross(axis,front);
            pot.Rod(Tarnish,knob-.08f*cross,knob+.08f*cross,.009f);
            for (int j=0;j<7;j++)
            {
                float a=.67f+j*.212f;
                var dir=V(Cos(a),Sin(a),.31f).normalized;
                Barnacle(pot,.354f*dir,dir,.039f+.016f*Sin(2*j));
            }
            for (int s=-1;s<=1;s+=2)
            {
                var outwards=Vector3.right*s;
                var side=V(.385f*s,.035f,-.037f);
                pot.Rod(Tarnish,side-.072f*outwards,side+.052f*outwards,.169f,.141f,24);
                pot.Ring(Brass,side+.052f*outwards,outwards,.131f,.014f);
                pot.Rod(Coal,side+.052f*outwards,side+.059f*outwards,.115f,-1,24);
                for (int j=-2;j<=2;j++)
                {
                    float chord=Sqrt(.0144f-.0016f*j*j);
                    var bar=side+.065f*outwards+.04f*j*Vector3.up;
                    pot.Rod(Verdigris,bar-chord*front,bar+chord*front,.008f,-1,8);
                }
                // Tags dangling from a corroded bolt and a line of shells along the cheek.
                for (int j=0;j<4;j++)
                {
                    float a=.146f+.21f*j;
                    var dir=V(s*Cos(a),-Sin(a),.44f).normalized;
                    Barnacle(pot,dir*.362f,dir,.028f+.014f*Abs(Sin(2*j+s)));
                }
                pot.Ring(Verdigris,V(.343f*s,-.202f,.119f),front,.055f,.011f,16);
                for (int j=0;j<3;j++)
                {
                    float x=s*(.308f+j*.023f);
                    pot.Tendon(Kelp,.023f,V(x,-.203f,.123f),V(x+s*.011f,-.29f,.19f),
                        V(x-s*.012f,-.374f,.167f+.047f*j),
                        V(x+s*.027f,-.467f-.035f*Sin(j+s),.211f),Verdigris);
                }
            }

            // Deep black porthole under the broken glass. Oxidised screw heads
            // alternate with empty sockets around the brass compression ring.
            pot.Rod(Verdigris,front*.133f,front*.291f,.332f,.336f,48);
            pot.Rod(Brass,front*.291f,front*.316f,.341f,.34f,48);
            pot.Rod(Copper,front*.316f,front*.359f,.334f,.329f,48);
            pot.Rod(Throat,front*.359f,front*.366f,.281f,-1,48);
            pot.Ring(Brass,front*.368f,front,.284f,.018f,48);
            pot.Ring(Tar,front*.366f,front,.261f,.011f,48);
            for (int j=0;j<16;j++)
            {
                float a=PI*j/8;
                var at=V(.312f*Cos(a),.312f*Sin(a),.357f);
                bool missing=j==4 || j==11 || j==14;
                pot.Rod(missing ? Pitch : Verdigris,at,at+front*(missing ? .005f : .024f),.018f,.016f,6);
                if (!missing)
                    pot.Rod(Steel,at+front*.024f,at+front*.029f,.009f,-1,6);
            }
            DrownedFace(p,pot);
            pot.Bake(this,p.head);
            p.hornL=BrokenBars(p.head,-1);
            p.hornR=BrokenBars(p.head,1);
        }

        Transform BrokenBars(Transform head, int s)
        {
            var pivot=Joint(head,"Вывернутая решётка",V(s*.277f,0,.382f));
            var bars=new Sculpt();
            bars.Rod(Tarnish,V(0,-.125f,0),V(0,.125f,0),.017f,-1,10);
            for (int j=-2;j<=2;j++)
            {
                float y=j*.095f;
                float inward=s*(.276f-Sqrt(.277f*.277f-y*y));
                float curl=.063f+.032f*Abs(j)+.026f*Sin(s+j*3);
                bars.Loft(Verdigris,10,-1,
                    S(-inward,y,-.021f,.017f),S(-inward-.04f*s,y,.023f,.015f,dye: Tarnish),
                    S(-inward-.066f*s,y*.98f,.062f,.014f),
                    S(-inward-.056f*s,y*.92f,curl,.013f,dye: Brass),
                    S(-inward-.035f*s,y*.94f+.008f*Sin(j),curl+.027f,.009f,dye: Steel));
            }
            bars.Bake(this,pivot);
            return pivot;
        }

        void DrownedFace(Puppet p, Sculpt mask)
        {
            // His face is pressed into the inside of the viewport. The cheeks
            // flatten against the rim, but the mouth and teeth have come through.
            mask.Loft(Brine,34,.047f,S(0,-.157f,.368f,.081f,.024f,dye: Husk),
                S(.016f,-.076f,.382f,.14f,.042f,dye: Kelp),
                S(.006f,-.024f,.389f,.173f,.065f,dye: Verdigris),
                S(.012f,.026f,.391f,.209f,.077f,dye: Pewter),
                S(.006f,.079f,.387f,.195f,.056f,dye: Tar),
                S(0,.122f,.386f,.184f,.067f,dye: Kelp),
                S(-.008f,.174f,.377f,.152f,.071f),
                S(-.023f,.197f,.37f,.101f,.064f,dye: Verdigris),
                S(-.029f,.221f,.371f,.023f,.015f,dye: Kelp));
            mask.Loft(Pewter,14,.034f,S(0,-.015f,.453f,.031f,.02f,dye: Kelp),
                S(-.011f,.006f,.47f,.042f,.044f),S(-.014f,.043f,.454f,.024f,.048f),
                S(-.012f,.116f,.439f,.024f,.023f,dye: Brine),S(0,.144f,.433f,.01f));
            var eyes=new Sculpt();
            p.iris=Joint(p.head,"Под водой",V(0,.069f,.468f));
            for (int s=-1;s<=1;s+=2)
            {
                float x=.091f*s-.007f, y=.068f+.009f*s;
                mask.Oval(Pitch,V(x,y,.431f),V(.158f,.114f,.073f),V(0,0,s*12),24);
                mask.Loft(Pewter,12,-1,S(.005f*s,.083f,.446f,.012f),
                    S(.051f*s,.13f,.453f,.032f),S(.117f*s,.157f,.442f,.037f,.031f,dye: Brine),
                    S(.162f*s,.142f,.413f,.026f),S(.18f*s,.088f,.389f,.006f,dye: Kelp));
                var socket=V(x,y-.069f,.003f);
                eyes.Oval(Mint,socket,V(.052f,s<0 ? .045f : .07f,.028f),default,20);
                eyes.Oval(Pitch,socket+Vector3.forward*.013f,V(.023f,.043f,.014f),default,12);
                eyes.Oval(Bone,socket+V(-.01f,.018f,.018f),V(.012f,.012f,.009f),default,8);
                mask.Tendon(Verdigris,.016f,V(.02f*s,y-.031f,.449f),
                    V(x,y-.067f,.465f),V(.16f*s,y-.041f,.444f),V(.176f*s,y+.013f,.412f),Pewter);
                mask.Tendon(Husk,.009f,V(x,y-.037f,.459f),
                    V(x+.011f*s,-.013f,.474f),V(x+.01f*s,-.041f,.46f),V(x-.012f*s,-.091f,.42f));
                for (int i=0;i<3;i++)
                    mask.Tendon(Kelp,.005f,V(.14f*s,.04f+.013f*i,.441f),
                        V(.177f*s,.037f+.016f*i,.437f),V(.184f*s,.054f+.016f*i,.421f),
                        V(.206f*s,.051f+.021f*i,.39f));
            }
            eyes.Bake(this,p.iris,false);

            mask.Oval(Throat,V(0,-.099f,.443f),V(.267f,.201f,.112f),default,26);
            mask.Loft(Husk,14,-1,S(-.144f,-.089f,.428f,.008f),
                S(-.119f,-.045f,.458f,.021f),S(-.057f,-.032f,.486f,.019f,dye: Vein),
                S(.037f,-.024f,.489f,.026f,dye: Vein),S(.119f,-.051f,.458f,.018f),
                S(.135f,-.093f,.426f,.012f));
            p.jaw=Joint(p.head,"Челюсть",V(0,-.102f,.362f));
            var jaw=new Sculpt();
            jaw.Loft(Brine,16,-1,S(-.139f,.037f,.035f,.023f),
                S(-.11f,-.036f,.085f,.033f,.027f,dye: Kelp),
                S(-.043f,-.069f,.128f,.031f,.028f,dye: Pewter),
                S(.025f,-.076f,.127f,.042f,.031f),S(.093f,-.059f,.104f,.031f),
                S(.132f,.009f,.041f,.018f,dye: Kelp));
            for (int i=-6;i<=6;i++)
            {
                float x=i*.018f;
                float y=-.034f-2*x*x;
                var top=V(x,y,.492f-2.57f*x*x);
                mask.Tendon(Ash,.01f,top,top+V(.002f,-.023f,.011f),
                    top+V(.005f,-.039f,.013f),top+V(-x*.15f,-.077f+.019f*Cos(3*i),.003f),Bone);
                if (i==6) continue;
                var gum=V(x+.009f,-.066f+2*x*x,.143f-2*x*x);
                jaw.Tendon(Vein,.01f,gum,gum+V(.001f,.032f,.012f),
                    gum+V(-.004f,.055f,.013f),gum+V(x*.07f,.074f+.014f*Sin(2*i),-.01f),Pewter);
            }
            jaw.Bake(this,p.jaw);
        }
    }
}
