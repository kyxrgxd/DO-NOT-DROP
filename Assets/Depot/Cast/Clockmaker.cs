using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        // His coat has split down the front to accommodate the pendulum.
        // The minute hand still advances one tooth at a time.
        Puppet MakeClockmaker(Transform root)
        {
            var p = new Puppet { root = Joint(root, "Часовщик") };
            p.body = Joint(p.root, "Escapement");
            p.head = Joint(p.body, "Clock face", V(0,2.104f,.105f));
            var casework = new Sculpt();
            const int lapis = 0x203235, copper = 0xA55A32;
            casework.Loft(lapis,36,.056f,S(0,.815f,-.076f,.172f,.088f,Pitch),
                S(0,1.049f,-.069f,.211f,.141f),S(0,1.33f,-.073f,.162f,.119f,Iron),
                S(0,1.471f,-.062f,.209f,.142f),S(0,1.658f,-.03f,.324f,.155f),
                S(0,1.795f,-.02f,.409f,.178f),S(0,1.863f,.023f,.248f,.151f,Coal),
                S(0,1.974f,.041f,.097f,.1f),S(0,2.07f,.065f,.091f,.1f,Husk));
            casework.Skin(8,60,(j,a) =>
            {
                float t = j/7f, tail = 1-t;
                float width = .183f + tail * (.222f + .043f*Sin(13*a+t));
                float slit = Pow(Max(0,Sin(a)),3);
                float bottom = .232f + .123f*Cos(15*a) + .083f*Sin(9*a) + .974f*slit;
                return V(width*Cos(a), Lerp(bottom,1.227f,t), -.074f-.175f*tail + Sin(a)*width*.9f);
            }, (j,a) => j == 0 ? copper : j <= 2 ? Iron : lapis);
            casework.Oval(Husk,V(0,1.51f,.109f),V(.42f,.567f,.171f));
            for (int i = 0; i < 6; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float level = 1.68f - .082f*i;
                float span = s*(.288f-.023f*i);
                casework.Tendon(Tarnish,.021f,V(span,level,-.085f),V(span,level-.066f,.183f),
                    V(span*.67f,level-.096f,.208f),V(span*.37f,level-.025f,.244f),Brass);
            }
            p.pendulum = Joint(p.body, "Pendulum", V(0,1.621f,.225f));
            var bob = new Sculpt();
            bob.Rod(Brass,default,V(0,-.741f,0),.016f,-1,10);
            bob.Oval(Brass,V(0,-.71f,0),V(.23f,.25f,.082f),default,24);
            bob.Ring(Tarnish,V(0,-.71f,.032f),Vector3.forward,.084f,.011f);
            bob.Oval(Honey,V(0,-.71f,.039f),V(.062f,.11f,.016f));
            bob.Bake(this,p.pendulum);
            for (int s = -1; s <= 1; s += 2)
            {
                casework.Loft(Velvet,20,.051f,S(s*.12f,1.098f,.036f,.01f),
                    S(s*.213f,1.412f,.068f,.063f,.051f),S(s*.301f,1.704f,.119f,.093f,.069f),
                    S(s*.346f,1.817f,.016f,.168f,.163f,copper),
                    S(s*.365f,1.902f,-.029f,.141f,.144f,Brass),
                    S(s*.316f,1.938f,-.031f,.031f));
                casework.Tendon(Brass,.012f,V(.342f*s,1.879f,.14f),V(.263f*s,1.69f,.197f),
                    V(.197f*s,1.413f,.155f),V(.123f*s,1.096f,.059f));
                casework.Tendon(Iron,.093f,V(s*.36f,1.71f,-.045f),V(s*.509f,1.793f,-.043f),
                    V(.565f*s,1.89f,-.086f),V(.644f*s,2.117f,-.084f),Tarnish);
                for (int i = 0; i < 3; i++)
                {
                    float x = s*(.188f+i*.108f);
                    casework.Tendon(Tarnish,.023f,V(x,1.741f,-.099f),V(x,1.96f,-.156f),
                        V(x,2.096f-.069f*i,-.168f),V(x*1.41f,2.261f-.09f*i,-.182f),Gold);
                }
                var arm = Joint(p.body,"Sleeve",V(s*.379f,1.769f,0));
                var sleeve = new Sculpt();
                sleeve.Loft(lapis,20,-1,S(0,.088f,0,.056f),S(.022f*s,.015f,0,.124f,.126f),
                    S(.092f*s,-.133f,-.042f,.1f),S(.121f*s,-.381f,-.114f,.057f),
                    S(.134f*s,-.481f,-.133f,.069f,.076f,Tarnish),
                    S(.142f*s,-.529f,-.137f,.079f,.081f,Brass),
                    S(.157f*s,-.564f,-.127f,.052f,.05f,Iron),
                    S(.155f*s,-.614f,-.071f,.086f), S(.148f*s,-.783f,.03f,.064f),
                    S(.133f*s,-1.073f,.155f,.044f,.054f,Tarnish),
                    S(.123f*s,-1.131f,.19f,.069f,.065f,Velvet),
                    S(.124f*s,-1.153f,.196f,.076f,.074f,Brass),
                    S(.122f*s,-1.192f,.22f,.058f,.056f,Iron));
                sleeve.Tendon(copper,.011f,V(.18f*s,-.611f,-.01f),V(.166f*s,-.793f,.092f),
                    V(.165f*s,-.973f,.16f),V(.166f*s,-1.143f,.217f));
                sleeve.Bake(this,arm);
                var wrist = Joint(arm,"Minute fingers",V(.123f*s,-1.184f,.214f));
                MakeClutch(wrist,s,.35f,0x867065,Gold,false);
                var leg = MakeShin(p.body,s,1.04f,Iron,Hide,.242f);
                if (s < 0) { p.left = arm; p.handL = wrist; p.legL = leg; }
                else { p.right = arm; p.handR = wrist; p.legR = leg; }
            }
            casework.Bake(this,p.body);
            MakeDial(p);
            return p;
        }

        void MakeDial(Puppet p)
        {
            var face = new Sculpt();
            var z = Vector3.forward;
            face.Oval(Iron,V(0,0,-.053f),V(.631f,.674f,.463f),default,32);
            face.Rod(Brass,-z*.05f,z*.079f,.348f,.359f,48);
            face.Rod(Iron,z*.08f,z*.141f,.359f,.351f,48);
            face.Rod(Tarnish,z*.14f,z*.161f,.341f,.326f,48);
            face.Rod(0xCAB180,z*.16f,z*.178f,.318f,.314f,48);
            face.Ring(Gold,z*.164f,z,.322f,.014f,52);
            face.Ring(Iron,z*.179f,z,.221f,.006f,44,5);
            face.Ring(Brass,V(0,.406f,-.021f),z,.087f,.019f,24);
            face.Rod(Tarnish,V(0,.324f,0),V(0,.386f,0),.058f,.048f,16);
            for (int j = 0; j < 60; ++j)
            {
                float a = j * PI/30;
                var d = V(Sin(a),Cos(a),0);
                if (j % 5 == 0)
                {
                    face.Rod(Pitch,z*.181f+d*.229f,z*.181f+d*.294f,.009f,.018f,8);
                    face.Oval(Brass,z*.085f+d*.358f,V(.038f,.04f,.04f),default,10);
                }
                else face.Rod(Iron,z*.181f+d*.272f,z*.181f+d*.296f,.005f,-1,6);
            }
            for (int i=0;i<5;i++)
            {
                float a = .66f + i*1.72f;
                Vector3 d = V(Cos(a),Sin(a),0);
                Vector3 crack = z*.182f + V(-.077f,.054f,0);
                face.Tendon(Husk,.011f,crack + d*.079f,crack + d*.137f,
                    crack + d*.132f + V(.02f,-.02f,0),crack + d*(i % 2 == 0 ? .187f : .226f));
            }
            ExposedEye(face,V(-.088f,.063f,.181f),.096f,Amber);
            // The enamel is pried apart below the eye.
            face.Oval(Throat,V(-.069f,-.109f,.184f),V(.228f,.117f,.031f),V(0,0,-19));
            for (int j=-4; j<=4; ++j)
            {
                float x = j*.021f;
                var top = V(-.064f+x,-.064f-.36f*x,.194f);
                face.Tendon(Ash,.01f,top,top+V(.001f,-.018f,.012f),top+V(-.003f,-.032f,.009f),
                    top+V(.003f,-.062f+.016f*Sin(j),0),Bone);
            }
            face.Bake(this,p.head);
            // Use an eccentric spindle so neither hand cuts through the glass eye.
            var pivot = V(.019f,-.012f,.294f);
            p.hour = Joint(p.head,"Hour",pivot);
            p.minute = Joint(p.head,"Minute",pivot+z*.024f);
            void Pointer(Transform joint, float length, int paint)
            {
                var m = new Sculpt();
                m.Rod(paint,V(0,-.117f,0),V(0,length,0),.011f,.006f,8);
                m.Ring(paint,V(0,length*.7f,0),z,.027f,.009f,12);
                m.Rod(paint,V(0,length*.83f,0),V(0,length,0),.021f,.001f,8);
                m.Rod(Tarnish,-z*.012f,z*.014f,.035f,.023f,14);
                m.Oval(Signal,z*.018f,V(.026f,.026f,.019f),default,10);
                m.Bake(this,joint);
            }
            Pointer(p.hour,.274f,Pitch);
            Pointer(p.minute,.437f,Velvet);
        }

        static void AnimateClockmaker(float dt, Puppet p, bool chase)
        {
            if (!chase && p.motion < .09f && p.clock > 0) return;
            var g = new Gait(p,dt,chase);
            float tick = g.beat * 1.28f, tooth = Floor(tick);
            float turn = tooth + SmoothStep(0,1,(tick-tooth)*8);
            float recoil = Sin(PI*Clamp01((tick-tooth)*5));
            p.pendulum.localRotation = Quaternion.Euler(0,0,10*Sin(PI*tick));
            p.minute.localRotation = Quaternion.Euler(0,0,-36-6*turn);
            p.hour.localRotation = Quaternion.Euler(0,0,166-.5f*turn);
            p.body.localPosition = V(.021f*g.step,.03f*g.lift+.022f*recoil,0);
            p.body.localRotation = Quaternion.Euler(6*g.hunt,-5*g.step,2*g.step);
            p.head.localRotation = Quaternion.Euler(7 + 4*g.breath,-9*g.step,12-24*g.snap+6*recoil);
            p.left.localRotation = Quaternion.Euler(-26-57*g.hunt+15*g.step,0,-6);
            p.right.localRotation = Quaternion.Euler(7-64*g.hunt-19*g.step,0,6);
            p.handL.localRotation = Quaternion.Euler(-12*g.breath,18,8 + 21*recoil);
            p.handR.localRotation = Quaternion.Euler(-28*g.hunt,-21,-17 - 22*recoil);
            p.legL.localRotation = Quaternion.Euler(-17*g.step,0,0);
            p.legR.localRotation = Quaternion.Euler(17*g.step,0,0);
        }
    }
}
