using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        sealed class FilmCase
        {
            public Transform spindle, heat, scorch, pointer;
            public float exposure;
        }

        FilmCase film;

        // Open metal cheeks leave the film visible through the spokes. The same
        // reel appears twice on the projectionist, empty and turning in the air.
        static void Reel(Sculpt m, float r, int finish, bool loaded)
        {
            var axis=Vector3.forward;
            if (loaded)
            {
                m.Rod(Pitch,-axis*(r*.141f),axis*(r*.141f),r*.894f,-1,48);
                for (int i=0;i<4;i++)
                    m.Ring(i%2==0 ? Hide : Iron,axis*(r*(i*.071f-.108f)),axis,r*.893f,r*.009f,44,5);
            }
            m.Rod(Iron,-axis*(r*.21f),axis*(r*.21f),r*.197f,-1,20);
            for (int s=-1;s<=1;s+=2)
            {
                var plane=axis*(s*r*.207f);
                m.Ring(finish,plane,axis,r*.948f,r*.046f,48,8);
                m.Ring(Tarnish,plane,axis,r*.852f,r*.024f,40);
                m.Ring(finish,plane,axis,r*.314f,r*.031f,32);
                m.Rod(finish,plane,plane+axis*(s*.036f*r),r*.263f,r*.205f,20);
                m.Rod(Pitch,plane+axis*(s*.036f*r),plane+axis*(s*.043f*r),r*.104f,-1,12);
                for (int i=0;i<7;i++)
                {
                    float a=2*PI*i/7;
                    var u=V(Cos(a),Sin(a),0)*r;
                    var v=Vector3.Cross(axis,u);
                    m.Rod(finish,plane+u*.204f,plane+u*.93f,r*.072f,r*.048f,8);
                    m.Rod(finish,plane+u*.72f,plane+u*.835f+v*.146f,r*.042f,r*.033f,7);
                    m.Rod(finish,plane+u*.72f,plane+u*.835f-v*.146f,r*.042f,r*.033f,7);
                    m.Oval(i==0 ? Red : Brass,plane+u*.902f+axis*(s*.035f*r),r*V(.092f,.092f,.049f),default,9);
                    var spoke=plane+u*.531f+axis*(s*r*.056f);
                    m.Rod(Iron,spoke-.117f*u,spoke+.121f*u,r*.018f,-1,6);
                }
            }
        }

        // A flexible strip swept through a succession of punched frames. The
        // perforations are inset from both edges, including around the loops.
        static void FilmStrip(Sculpt m, float width, int frames, System.Func<float,Vector3> path)
        {
            int steps=frames*4;
            var center=new Vector3[steps+1];
            var across=new Vector3[steps+1];
            var normal=new Vector3[steps+1];
            for (int i=0;i<=steps;i++) center[i]=path((float)i/steps);
            for (int i=0;i<=steps;i++)
            {
                var tangent=(center[Min(i+1,steps)]-center[Max(0,i-1)]).normalized;
                normal[i]=(Vector3.forward-tangent*tangent.z).normalized;
                across[i]=Vector3.Cross(tangent,normal[i]);
            }
            m.Skin(steps+1,12,(i,a) =>
            {
                float u=Cos(a), v=Sin(a);
                float flat=Sign(u)*Pow(Abs(u),.42f);
                return center[i]+width*(across[i]*(.5f*flat)+normal[i]*(.046f*v));
            },(i,a) => Abs(Cos(a))>.81f ? Iron : i%4==0 ? Hide : Pitch);
            for (int i=0;i<steps;i++)
            {
                var n=normal[i]*width;
                var u=across[i]*width;
                if (i%4==0)
                    m.Rod(Tarnish,center[i]+n*.041f-u*.301f,center[i]+n*.041f+u*.301f,width*.019f,-1,5);
                for (int s=-1;s<=1;s+=2)
                {
                    var tooth=center[i]+s*u*.39f+n*.029f;
                    m.Rod(Parchment,tooth-u*.05f,tooth+u*.05f,width*.035f,-1,6);
                }
            }
        }

        MeshRenderer MakeFilm(Transform root)
        {
            var tr=Joint(root,"Плёнка последнего сеанса");
            var center=V(0,.229f,0);
            film=new FilmCase {
                spindle=Joint(tr,"Бобина",center),
                heat=Joint(tr,"Засветка",center),
                scorch=Joint(tr,"Ожог",center),
                pointer=Joint(tr,"Стрелка",center)
            };
            var spool=new Sculpt();
            Reel(spool,.225f,Steel,true);
            spool.Bake(this,film.spindle,false);
            var grip=new Sculpt();
            var needle=new Sculpt();
            var ember=new Sculpt();
            var burn=new Sculpt();
            for (int s=-1;s<=1;s+=2)
            {
                // A wire cradle supports the axle without obstructing the exposure dial.
                var axle=center+Vector3.forward*(s*.079f);
                grip.Rod(Brass,center,axle,.016f,-1,12);
                grip.Rod(Hide,axle,axle+Vector3.up*.005f,.023f,.015f,12);
                grip.Rod(Tarnish,axle,axle+V(-.164f,.126f,0),.009f,-1,8);
                grip.Rod(Tarnish,axle+V(-.164f,.126f,0),V(-.117f,.465f,s*.054f),.009f,-1,8);
                float z=.081f*s;
                for (int i=-6;i<=6;i++)
                {
                    float a=i*.19f;
                    var d=V(Sin(a),Cos(a),0);
                    var start=center+V(0,0,z)+d*.199f;
                    grip.Rod(i>=4 ? Signal : i>=0 ? Honey : Bone,start,start+d*.017f,.005f,-1,7);
                }
                // The two burns expand from the inside as light reaches the emulsion.
                ember.Rod(Honey,V(0,0,.032f*s),V(0,0,.034f*s),.193f,-1,48);
                burn.Rod(Signal,V(0,0,.035f*s),V(0,0,.037f*s),.193f,-1,48);
                needle.Rod(Signal,V(0,.017f,z),V(0,.206f,z),.01f,.003f,8);
                needle.Oval(Badge,V(0,.183f,z),V(.019f,.027f,.014f),default,10);
                grip.Rod(Brass,V(.114f*s,.453f,0),V(.11f*s,HandleHeight,0),.014f);
                grip.Oval(Brass,V(.11f*s,HandleHeight,0),V(.037f,.037f,.036f),default,12);
            }
            grip.Box(Hide,V(0,.451f,0),V(.285f,.028f,.119f));
            grip.Rod(Rubber,V(-.103f,HandleHeight,0),V(.109f,HandleHeight,0),.02f);
            for (int i=-4;i<=4;i++) grip.Ring(Leather,V(.021f*i,HandleHeight,0),Vector3.right,.019f,.003f,12,4);
            FilmStrip(grip,.069f,6,t=>V(.115f+.147f*t+.025f*Sin(t*2*PI),.45f-.266f*t,-.056f-.086f*Sin(PI*t)));
            grip.Box(Brass,V(.111f,.447f,-.062f),V(.063f,.032f,.028f));
            needle.Bake(this,film.pointer,false);
            ember.Bake(this,film.heat,false);
            burn.Bake(this,film.scorch,false);
            return grip.Bake(this,tr);
        }

        void AnimateFilm(float dt, ShiftState state, Transform tr, bool held)
        {
            film.exposure=Lerp(film.exposure,Clamp01(state.exposure),1-Exp(-23*dt));
            float e=film.exposure;
            float quake=SmoothStep(0,1,(e-.54f)/.46f)*Sin(44*time);
            film.pointer.localRotation=Quaternion.Euler(0,0,65-130*e+3*quake);
            film.spindle.localRotation=Quaternion.Euler(0,0,17-159*e+4*quake);
            float light=Max(.01f,Sqrt(e));
            film.heat.localScale=V(light,light,1);
            float over=Max(.01f,Sqrt(InverseLerp(.46f,1,e)));
            film.scorch.localScale=V(over,over,1);
            if (!held) return;
            tr.localRotation=Quaternion.Euler(.9f*quake,2*quake,2.4f*quake);
            tr.localPosition=tr.localRotation*(Vector3.down*(HandleHeight*tr.localScale.y));
        }
    }
}
