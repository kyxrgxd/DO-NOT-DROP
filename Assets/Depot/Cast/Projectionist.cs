using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        const int Garnet=0x8B1934, Brocade=0xBC3A42, Mourning=0x291C30, Cream=0xF5DFBB;

        // The tails of his dress coat and the two loose reels turn his silhouette
        // into a broken projector. The narrow perforated strips feed into his face.
        Puppet MakeProjectionist(Transform root)
        {
            var p=new Puppet { root=Joint(root,"Киномеханик") };
            p.body=Joint(p.root,"Фрак");
            p.head=Joint(p.body,"Автомат",V(0,2.067f,.131f));
            var coat=new Sculpt();
            Vector3 Tails(int row, float a)
            {
                float t=row/11f;
                float r=.174f+(1-t)*(.199f+.026f*Sin(9*a+3*t)+.024f*Sin(15*a));
                float slit=Pow(Abs(Cos(a)),3)+Max(0,Sin(a));
                float edge=.13f+.887f*Min(1,slit)+.068f*Sin(a*13);
                return V(Cos(a)*r,Lerp(edge,1.256f,t),-.077f-(1-t)*.156f+.87f*r*Sin(a));
            }
            coat.Skin(12,64,Tails,(i,a) => i==0 ? Tarnish : i<=2 ? Garnet : Mourning);
            coat.Skin(6,64,(j,a) => Tails(10-j*2,a),(j,a) => j>3 ? Velvet : Pitch);
            coat.Loft(Mourning,32,.041f,S(0,.957f,-.033f,.157f,.123f),
                S(.002f,1.125f,-.038f,.201f,.142f),S(-.014f,1.279f,-.059f,.179f,.146f),
                S(-.008f,1.355f,-.068f,.152f,.111f,dye: Pitch),S(.017f,1.515f,-.071f,.207f,.134f),
                S(.01f,1.62f,-.047f,.25f,.141f),S(0,1.73f,-.038f,.391f,.202f),
                S(0,1.81f,-.031f,.427f,.187f,dye: Velvet),S(0,1.846f,-.017f,.187f,.144f),
                S(0,1.86f,-.021f,.086f,.073f,dye: Pitch));
            coat.Loft(Cream,20,.02f,S(0,1.395f,.088f,.024f,.012f),
                S(.01f,1.49f,.112f,.087f,.039f,dye: Parchment),S(.008f,1.626f,.136f,.138f,.041f),
                S(.01f,1.732f,.128f,.161f,.063f),S(0,1.805f,.087f,.118f,.064f,dye: Ash),
                S(0,1.874f,.072f,.104f,.084f));
            for (int j=0;j<6;j++)
            {
                float w=.027f+j*.018f;
                float y=1.478f+j*.042f;
                float z=.137f+j*.01f;
                coat.Tendon(Parchment,.008f,V(-w,y+.019f,z-.012f),V(-.01f,y,z+.016f),
                    V(w*.51f,y+.023f,z+.014f),V(w,y+.01f,z));
                coat.Oval(Tarnish,V(0,y+.004f,z+.018f),V(.028f,.03f,.024f),default,9);
            }
            coat.Loft(Rubber,16,.061f,S(0,1.825f,.06f,.091f,.081f),
                S(-.012f,1.91f,.078f,.062f,.068f),S(.018f,2.013f,.119f,.077f,.079f,dye: Husk),
                S(0,2.071f,.126f,.072f));
            for (int s=-1;s<=1;s+=2)
            {
                coat.Loft(Garnet,16,-1,S(.026f*s,1.34f,.077f,.021f,.021f,dye: Pitch),
                    S(.104f*s,1.49f,.119f,.042f,.027f),S(.181f*s,1.625f,.118f,.063f,.026f,dye: Brocade),
                    S(.265f*s,1.725f,.109f,.089f,.042f),S(.287f*s,1.749f,.102f,.013f,.016f,dye: Mourning),
                    S(.234f*s,1.797f,.119f,.086f,.039f,dye: Brocade),
                    S(.154f*s,1.846f,.069f,.065f,.042f),S(.108f*s,1.902f,.011f,.027f,.032f,dye: Velvet));
                coat.Tendon(Brass,.011f,V(.03f*s,1.343f,.094f),V(.104f*s,1.496f,.154f),
                    V(.18f*s,1.631f,.153f),V(.307f*s,1.732f,.152f));
                coat.Oval(Garnet,V(.057f*s,1.768f,.185f),V(.112f,.097f,.056f),V(0,19*s,17*s));
                coat.Oval(Brocade,V(.071f*s,1.773f,.199f),V(.104f,.082f,.052f),V(0,23*s,25*s));
                // Arched embroidery and rank stripes are visible from the back too.
                for (int j=0;j<3;j++)
                {
                    float y=1.806f-j*.026f;
                    coat.Tendon(j==0 ? Brass : Tarnish,.011f,V(.132f*s,y,-.149f),
                        V(.236f*s,y-.073f,-.211f),V(.292f*s,y-.051f,-.203f),
                        V(.361f*s,y+.031f,-.12f));
                }
                coat.Loft(Mourning,22,-1,S(.334f*s,1.679f,-.018f,.119f,.094f),
                    S(.39f*s,1.776f,-.018f,.135f,.161f),S(.433f*s,1.821f,-.034f,.124f,.152f,dye: Garnet),
                    S(.484f*s,1.872f,-.071f,.063f,.127f,dye: Brocade),
                    S(.514f*s,1.918f,-.088f,.011f,.044f,dye: Tarnish));
                var leg=MakeShin(p.body,s,1.073f,Mourning,Pitch,.257f);
                if (s<0) p.legL=leg;
                else p.legR=leg;
                MakeProjectionistArm(p,s);
            }
            coat.Oval(Brass,V(0,1.777f,.219f),V(.057f,.058f,.044f));
            coat.Oval(Red,V(0,1.777f,.242f),V(.035f,.034f,.012f));
            // A strip of positives sewn in place of the seam.
            FilmStrip(coat,.087f,12,t=>V(-.123f+.071f*Sin(t*2*PI),.976f+.405f*t,.109f+.021f*Sin(PI*t)));
            coat.Bake(this,p.body);
            MakeTwinMasks(p);
            return p;
        }

        // Pin-thin sleeves end in opera gloves. One hand is raised in greeting,
        // the other trails a strip which is not connected to either spool.
        void MakeProjectionistArm(Puppet p, int s)
        {
            var sleeve=new Sculpt();
            var arm=Joint(p.body,"Смокинг",V(.424f*s,1.742f,-.024f));
            sleeve.Loft(Mourning,18,-1,S(-.04f*s,.049f,0,.098f),
                S(.022f*s,-.043f,0,.112f,.115f),S(.076f*s,-.128f,-.049f,.079f,.084f),
                S(.094f*s,-.198f,-.12f,.067f,.068f,dye: Garnet),
                S(.102f*s,-.227f,-.133f,.067f,.069f,dye: Brocade),
                S(.109f*s,-.249f,-.146f,.059f),S(.14f*s,-.404f,-.221f,.042f,.046f),
                S(.146f*s,-.466f,-.252f,.063f,.06f,dye: Velvet),
                S(.153f*s,-.504f,-.269f,.055f,.064f,dye: Garnet),
                S(.156f*s,-.526f,-.228f,.047f,.048f,dye: Tarnish),
                S(.147f*s,-.579f,-.149f,.057f,.052f),S(.144f*s,-.682f,-.04f,.05f,.046f),
                S(.116f*s,-.802f,.082f,.039f,.043f,dye: Velvet),
                S(.114f*s,-.854f,.131f,.051f,.048f,dye: Brocade),
                S(.103f*s,-.887f,.167f,.069f,.062f,dye: Brass),
                S(.099f*s,-.891f,.174f,.072f,.071f,dye: Ivory),
                S(.089f*s,-.964f,.248f,.091f,.079f,dye: Cream),
                S(.087f*s,-.973f,.256f,.039f,.031f,dye: Ash));
            sleeve.Tendon(Brass,.006f,V(.139f*s,-.561f,-.089f),V(.12f*s,-.696f,.043f),
                V(.102f*s,-.77f,.129f),V(.087f*s,-.879f,.211f));
            sleeve.Bake(this,arm);

            var wrist=Joint(arm,"Белая перчатка",V(.087f*s,-.957f,.241f));
            MakeClutch(wrist,s,s<0 ? .336f:.39f,Cream,Pitch,s<0);
            if (s<0) { p.left=arm; p.handL=wrist; }
            else
            {
                p.right=arm;
                p.handR=wrist;
                var strip=new Sculpt();
                FilmStrip(strip,.074f,6,t=>V(.048f+.051f*Sin(t*PI*2),-.126f-.458f*t,.017f+.088f*t));
                strip.Bake(this,Joint(wrist,"Обрезок"),false);
            }
        }

        static void AnimateProjectionist(float dt, Puppet p, bool hunting)
        {
            // Held by a gaze, even the two spools stop on the same perforation.
            if (!hunting && p.motion<.09f && p.clock>0) return;
            var g=new Gait(p,dt,hunting);
            // Capture only the face in discrete frames. The body and feet still
            // interpolate with the rest of the cast and the network clock.
            float tick=Floor(5*g.beat)/5;
            float twist=Sin(tick*1.67f);
            float skip=Sin(tick*3.1f)>.74f ? 1 : 0;
            float split=.004f*skip+.038f*g.hunt;
            p.body.localPosition=V(.025f*g.step,.023f*g.lift,.037f*g.hunt);
            p.body.localRotation=Quaternion.Euler(4*g.hunt,4*g.step,1.3f*g.step);
            p.head.localRotation=Quaternion.Euler(8-5*twist-9*g.hunt,-8*twist,11-19*skip-4*g.step);
            p.hornL.localPosition=V(-split,.014f*g.hunt,0);
            p.hornR.localPosition=V(split,-.024f*g.hunt,0);
            p.hornL.localRotation=Quaternion.Euler(-2*skip,-3*g.hunt,-6*g.hunt);
            p.hornR.localRotation=Quaternion.Euler(4*skip,4*g.hunt,7*g.hunt);
            p.minute.localRotation=Quaternion.Euler(0,0,tick*37);
            p.hour.localRotation=Quaternion.Euler(0,0,-tick*58);
            p.jaw.localRotation=Quaternion.Euler(-6*twist-23*g.hunt,0,-6*twist);
            p.left.localRotation=Quaternion.Euler(-94+7*twist-11*g.hunt,-3,13*skip-6);
            p.right.localRotation=Quaternion.Euler(-5-62*g.hunt+9*g.step,0,9);
            p.handL.localRotation=Quaternion.Euler(-37-12*skip,14,-12-17*twist);
            p.handR.localRotation=Quaternion.Euler(-21*g.hunt-6*twist,-14,8+14*skip);
            p.legL.localRotation=Quaternion.Euler(-23*g.step,0,0);
            p.legR.localRotation=Quaternion.Euler(23*g.step,0,0);
        }
    }
}
