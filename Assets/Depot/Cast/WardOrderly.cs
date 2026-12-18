using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        const int Scrub = 0x42675F, Crease = 0x27483F, Linen = 0xACBDA2;
        const int Gauze = 0xCBC5A9, Stain = 0x917563, Gristle = 0x92755E;

        // A bowed thorax, hanging hands and an overgrown shoulder. The split in
        // the gown is cut into the cloth surface so the ribs remain visible.
        Puppet MakeOrderly(Transform root)
        {
            var p = new Puppet { root = Joint(root,"Санитар") };
            p.body = Joint(p.root,"Gown");
            p.head = Joint(p.body,"Gauze",V(.062f,1.874f,.283f));
            var gown = new Sculpt();
            Vector3 Smock(int j,float a)
            {
                float t = j/12f;
                float trim = Sin(a*13+t)+.7f*Cos(a*17-2*t);
                float r = .326f - .11f*t + .024f*trim*(1-.5f*t);
                float slit = Pow(Max(0,Sin(a-.32f)),6);
                float hem = .286f+.093f*Sin(15*a)+.038f*Cos(25*a)+.42f*slit;
                return V(Cos(a)*r+.022f*Sin(5*t),Lerp(hem,1.198f,t),
                    -.092f+.09f*t+(.093f*slit+Sin(a))*.93f*r);
            }
            gown.Skin(13,72,Smock,(j,a)=>j==0 ? 0x643F30 : j<3 ? 0x443336 :
                j<6 || Cos(13*a)<-.67f ? Crease : Scrub);
            gown.Skin(6,72,(j,a)=>Smock(5-j,a),(j,a)=>j<4 ? Pitch : Crease);
            gown.Loft(Scrub,40,.051f,S(0,1.072f,-.015f,.245f,.189f,Crease),
                S(.002f,1.201f,-.072f,.219f,.16f),S(-.014f,1.334f,-.084f,.262f,.176f),
                S(-.041f,1.55f,-.093f,.376f,.232f,Crease),S(-.063f,1.697f,-.032f,.443f,.298f),
                S(-.07f,1.759f,-.03f,.454f,.286f),S(-.092f,1.83f,-.049f,.402f,.248f),
                S(-.137f,1.916f,-.074f,.281f,.229f,Crease),
                S(-.154f,1.985f,-.104f,.154f,.159f),S(-.202f,2.025f,-.117f,.031f));
            gown.Loft(Bruise,24,-1,S(0,1.71f,.018f,.15f),S(.025f,1.883f,.074f,.162f),
                S(.041f,1.923f,.201f,.166f,.147f,Ash),S(.053f,1.899f,.287f,.107f));
            gown.Loft(Throat,32,.039f,S(0,1.091f,.123f,.019f,.017f),
                S(-.009f,1.197f,.118f,.147f,.069f),S(.02f,1.39f,.128f,.211f,.104f),
                S(.013f,1.607f,.165f,.271f,.105f,Husk), S(-.028f,1.708f,.161f,.081f,.066f));
            for (int i=0;i<8;i++)
            {
                float t = i/7f;
                gown.Tendon(Stain,.031f,V(-.066f,1.121f+.78f*t,-.218f-.125f*Sin(PI*t)),
                    V(-.055f,1.148f+.78f*t,-.282f-.102f*Sin(PI*t)),
                    V(-.013f,1.168f+.78f*t,-.305f-.122f*Sin(PI*t)),
                    V(.02f,1.238f+.78f*t,-.297f-.111f*Sin(PI*t)),Gauze);
            }
            for (int s=-1;s<=1;s+=2)
            {
                // Inward tips move apart with each inhalation of the body.
                for (int j=0;j<6;j++)
                {
                    float t = j/5f, h=1.645f-.089f*j, r=.287f-.127f*t;
                    float gap = j==3 && s<0 ? .127f : .03f+.015f*Sin(j*2.7f+s);
                    float d = .297f-.104f*t;
                    gown.Loft(Gristle,10,-1,S(s*r,h,.03f,.029f,.034f,Bruise),
                        S(s*(r+.048f),h-.022f,d*.521f,.037f,.043f),
                        S(s*r*.76f,h-.069f,d*.869f,.027f,.035f,Ivory),
                        S(s*r*.53f,h-.081f,d,.022f,.028f),
                        S(s*gap,h-.034f,d+.01f,.017f,.021f,Stain),
                        S(s*(gap-.012f),h-.027f,d+.029f,.003f));
                }
                gown.Loft(Scrub,20,.075f,S(.126f*s,1.028f,.133f,.009f),
                    S(.211f*s,1.303f,.124f,.076f,.079f,Crease),
                    S(.314f*s,1.511f,.124f,.101f,.116f),
                    S(.307f*s,1.65f,.122f,.076f,.101f,Linen),
                    S(.213f*s,1.734f,.14f,.133f,.081f),S(.128f*s,1.81f,.093f,.104f,.087f,Crease),
                    S(.095f*s,1.872f,.054f,.022f));
                gown.Tendon(Linen,.026f,V(.271f*s,1.674f,.211f),V(.239f*s,1.473f,.242f),
                    V(.142f*s,1.031f,.249f),V(.18f*s,.746f,.204f),Stain);
                var shoulder = Joint(p.body,"Gown sleeve",V(s*.392f,s<0?1.77f:1.662f,0));
                var arm = new Sculpt();
                arm.Loft(Scrub,32,.093f,S(s*.125f,-.438f,-.081f,.063f,.066f,Crease),
                    S(s*.133f,-.41f,-.081f,.141f,.144f,Linen),
                    S(s*.127f,-.383f,-.087f,.142f,.146f,Crease),
                    S(s*.094f,-.248f,-.101f,.119f,.131f),S(s*.072f,-.19f,-.076f,.152f,.136f),
                    S(s*.023f,-.038f,0,.165f,.171f),S(-s*.044f,.122f,0,.116f,.129f),
                    S(-s*.071f,.159f,-.024f,.024f));
                arm.Loft(Ash,18,-1,S(s*.125f,-.369f,-.082f,.084f),
                    S(s*.165f,-.505f,-.132f,.067f,.065f,Stain),
                    S(s*.183f,-.561f,-.16f,.079f,.092f,Bruise),
                    S(s*.201f,-.658f,-.11f,.068f,.072f),
                    S(s*.212f,-.772f,-.038f,.099f,.079f,Gristle),
                    S(s*.19f,-.883f,.028f,.071f),
                    S(s*.161f,-1.074f,.129f,.053f,.047f,Bruise),S(s*.112f,-1.167f,.162f,.044f,.046f));
                for (int i=0;i<4;i++)
                {
                    float u = i/3f;
                    Vector3 a=V(s*(.19f-.029f*u),-.912f-.143f*u,.039f+.079f*u);
                    arm.Rod(i==1?Stain:Gauze,a-V(0,.026f,-.012f),a+V(0,.026f,-.012f),
                        .07f-.011f*u,.076f-.01f*u,16);
                }
                for(int i=-1;i<=1;i++)
                    arm.Tendon(Bruise,.009f,V(s*.241f,-.646f,-.059f),
                        V(s*(.237f+.044f*i),-.763f,.037f),
                        V(s*(.196f+.034f*i),-.833f,.068f),
                        V(.173f*s,-.915f,.099f),Ash);
                arm.Bake(this,shoulder);
                var wrist = Joint(shoulder,"Palpation",V(.116f*s,-1.152f,.15f));
                MakeClutch(wrist,s,s<0?.394f:.334f,Ash,0x4D3636,true);
                var leg = MakeShin(p.body,s,.847f,0x59484A,Stain,.206f);
                if (s<0) { p.left=shoulder; p.handL=wrist; p.legL=leg; }
                else { p.right=shoulder; p.handR=wrist; p.legR=leg; }
            }
            gown.Bake(this,p.body);
            MakeBandages(p);
            return p;
        }

        void MakeBandages(Puppet p)
        {
            var mask = new Sculpt();
            mask.Loft(Stain,32,.042f,S(-.021f,-.19f,.096f,.048f,.061f),
                S(-.019f,-.131f,.074f,.141f,.14f),S(.003f,-.021f,.029f,.192f,.183f,Throat),
                S(.005f,.068f,.027f,.201f,.19f,Throat), S(0,.174f,.011f,.182f,.166f),
                S(.017f,.237f,-.019f,.116f,.108f),S(.032f,.266f,-.044f,.018f));
            // Two low strips drop away at the centre, exposing a vertical mouth.
            for (int i=0;i<8;i++)
            {
                float y = -.183f+i*.059f;
                float width = .209f-.039f*Pow((i-3.75f)/3.75f,2);
                float slope = (i%2==0?1:-1)*.056f;
                mask.Skin(6,48,(j,a)=>
                {
                    float edge = j==0 || j==5 ? -.027f : .009f;
                    float front = Max(0,Sin(a));
                    float gap = i<4 ? -.112f*Pow(front,4) : .016f*front;
                    float loose = i<3 ? .044f*front : 0;
                    return V((width+edge)*Cos(a),y+.015f*j+slope*Cos(a)+gap+.006f*Sin(4*a+i),
                        .025f + (width+.016f+edge+loose)*Sin(a));
                },(j,a)=> j==0 || j==5 ? 0x735D52 : (i==2 || i==5) ? Stain : i==0 ? Bruise : Gauze);
            }
            for(int s=-1;s<=1;s+=2)
            {
                var socket = V(.078f*s,.016f,.221f);
                mask.Oval(Throat,socket,V(.143f,.084f,.071f),V(0,0,s*11),18);
                ExposedEye(mask,socket+V(0,-.007f,.028f),s<0?.022f:.014f,Mint);
                mask.Tendon(Stain,.023f,socket+V(-.065f,.009f,.009f),
                    socket+V(-.021f,.057f,.029f),socket+V(.041f,.058f,.016f),socket+V(.083f,.028f,-.026f),Ivory);
                mask.Tendon(Husk,.009f,socket+V(.021f,-.017f,.026f),socket+V(.021f,-.066f,.029f),
                    socket+V(.033f,-.129f,.041f),socket+V(.041f,-.169f,.012f));
            }
            mask.Oval(Throat,V(-.011f,-.168f,.254f),V(.145f,.273f,.086f),V(0,0,-13),20);
            for (int i=0;i<8;i++)
            {
                float y=-.074f-i*.026f;
                var a = V(-.021f+.021f*Sin(i)+.33f*(y+.17f),y,.292f);
                mask.Tendon(Vein,.01f,a+V(-.065f,0,-.026f),a+V(-.031f,0,.01f),
                    a+V(.043f,.009f,.014f),a+V(.073f,-.011f,-.039f),Stain);
            }
            // Forehead mirror with a central observation aperture and a metallic hinge.
            mask.Ring(Hide,V(0,.151f,.022f),Vector3.up,.209f,.024f,36);
            mask.Rod(Steel,V(-.09f,.143f,.179f),V(-.126f,.244f,.233f),.019f,-1,12);
            var mirror = V(-.127f,.26f,.238f);
            float[] radius = { .024f,.047f,.083f,.117f,.14f,.149f,.155f,.148f,.084f,.023f };
            float[] depth = { .003f,.005f,.013f,.033f,.054f,.056f,.032f,.017f,-.017f,-.027f };
            mask.Skin(radius.Length,40,(i,a) => mirror + V(Cos(a)*radius[i],Sin(a)*radius[i],
                depth[i]+.14f*Cos(a)*radius[i]), (i,a)=>i==0 ? Iron : i==2 ? Linen : i==4 ? Bone :
                    i==5 ? Steel : i>6 ? Iron : Steel);
            mask.Oval(Throat,mirror-V(0,0,.021f),V(.061f,.061f,.024f));
            mask.Oval(Mint,mirror+V(.074f,.066f,.035f),V(.039f,.013f,.009f),V(0,0,-37),10);
            mask.Bake(this,p.head);
            // Loose end of the bandage swings under the chin.
            p.pendulum = Joint(p.head,"Trailing gauze",V(.162f,-.074f,.099f));
            var cloth = new Sculpt();
            cloth.Loft(Gauze,14,.021f,S(.072f,-.596f,.133f,.004f,.003f,Bruise),
                S(.106f,-.561f,.141f,.037f,.016f,Stain),S(.103f,-.462f,.091f,.034f,.009f),
                S(.081f,-.341f,.093f,.021f,.029f),S(.047f,-.202f,.111f,.041f,.017f),
                S(.033f,-.08f,.072f,.031f,.015f,Stain),S(0,0,0,.043f,.028f));
            cloth.Bake(this,p.pendulum);
        }

        static void AnimateOrderly(float dt, Puppet p, bool chase)
        {
            if (!chase && p.motion < .09f && p.clock > 0) return;
            var g = new Gait(p,dt,chase);
            float twitch = Sin(g.beat*23)*g.snap;
            p.body.localPosition = V(.043f*g.step,.034f*g.lift,.063f*g.hunt);
            p.body.localRotation = Quaternion.Euler(5*g.hunt,4*g.step,3*g.step);
            p.body.localScale = V(1+.036f*g.breath,1+.012f*g.breath,1+.032f*g.breath);
            p.head.localRotation = Quaternion.Euler(-7+3*g.breath,-9*g.step+12*g.snap,14-32*g.snap+4*twitch);
            p.pendulum.localRotation = Quaternion.Euler(-11*g.step-16*g.hunt,9*g.breath,-21*g.snap);
            p.left.localRotation = Quaternion.Euler(-9+13*g.step-69*g.hunt,0,-4);
            p.right.localRotation = Quaternion.Euler(-23-13*g.step-44*g.hunt,0,4);
            p.handL.localRotation = Quaternion.Euler(-11*g.breath-38*g.hunt,12,-21+6*twitch);
            p.handR.localRotation = Quaternion.Euler(-11*g.step-31*g.hunt,-11,11+14*g.breath);
            p.legL.localRotation = Quaternion.Euler(-18*g.step,0,0);
            p.legR.localRotation = Quaternion.Euler(18*g.step,0,0);
        }
    }
}
