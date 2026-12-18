using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        void MakeTwinMasks(Puppet p)
        {
            var frame=new Sculpt();
            frame.Oval(Mourning,V(0,.026f,-.044f),V(.414f,.484f,.284f),default,32);
            frame.Oval(Pitch,V(0,-.013f,.079f),V(.38f,.423f,.204f),default,32);
            // The sprocket teeth are visible through the fracture. Behind the
            // porcelain the strip continues all the way to his brow.
            frame.Box(Pitch,V(0,.043f,.192f),V(.098f,.415f,.039f));
            for (int j=0;j<12;j++)
            {
                float y=-.119f+j*.031f;
                frame.Rod(j%3==0 ? Brass : Tarnish,V(-.061f,y,.216f),V(.061f,y,.216f),.009f,-1,8);
            }
            for (int s=-1;s<=1;s+=2)
            {
                float radius=s<0 ? .262f : .224f;
                Vector3 axle=V(.373f*s,s<0 ? .227f : .302f,-.124f);
                frame.Rod(Iron,V(.047f*s,.014f,-.119f),axle,.064f,.043f,10);
                frame.Rod(Tarnish,axle-Vector3.forward*.096f,axle+Vector3.forward*.076f,.027f,-1,12);
                frame.Oval(Gold,axle+Vector3.forward*.076f,V(.062f,.062f,.037f),default,12);
                var joint=Joint(p.head,s<0 ? "Подача" : "Приём",axle);
                var disc=new Sculpt();
                Reel(disc,radius,s<0 ? Brass : Steel,false);
                disc.Bake(this,joint);
                var half=MakeMaskHalf(p.head,s);
                if (s<0) { p.minute=joint; p.hornL=half; }
                else { p.hour=joint; p.hornR=half; }

                // Both loops leave the reels on a tangent and return through
                // the temples, the lower one hanging beside the broken smile.
                FilmStrip(frame,.063f,11,t=>
                {
                    float a=PI*(.51f-.91f*t);
                    var rim=axle+V(s*Cos(a)*radius,Sin(a)*radius,.009f);
                    var cheek=V(.159f*s,-.056f,.048f);
                    return Vector3.Lerp(rim,cheek,SmoothStep(0,1,(t-.67f)/.33f));
                });
                FilmStrip(frame,.067f,8,t=>V(s*(.301f+.072f*Sin(1.7f*t*PI)),
                    .196f-.398f*t+(s>0 ? .054f : 0),.014f+.12f*Sin(PI*t)));
            }
            frame.Bake(this,p.head);
            p.jaw=Joint(p.head,"Последний кадр",V(0,-.069f,.212f));
            var ribbon=new Sculpt();
            FilmStrip(ribbon,.079f,10,t=>V(.037f*Sin(PI*t*2)+.052f*t,
                -.46f*t,.023f+.23f*t+.059f*Sin(t*2.7f*PI)));
            ribbon.Bake(this,p.jaw);
        }

        // Two independent pieces of a theatre mask. Both are modelled from the
        // inside edge out. Their expressions change the surface as well as the dye.
        Transform MakeMaskHalf(Transform head, int s)
        {
            var tr=Joint(head,s<0 ? "Смех" : "Плач");
            var m=new Sculpt();
            const int rows=59;
            float Lip(float u) => -.089f-s*.288f*u*u;
            float Lid(float u) => .071f-s*.076f*(u-.48f);
            float Eye(float y, float u)
            {
                float dx=(u-.454f)/.312f, dy=(y-Lid(u))/.052f;
                return dx*dx+dy*dy;
            }
            float Mouth(float y, float u)
            {
                float top=Abs(y-Lip(u))/(.034f-.023f*u);
                return top*top+u*u*1.72f;
            }
            Vector3 Face(float y, float u, float forward)
            {
                float t=Clamp01((y+.251f)/.552f);
                float oval=Pow(Max(.001f,Sin(PI*t)),.36f);
                float w=(.162f+.127f*t)*oval;
                float crack=(.017f+.003f*Sin(y*94)+.004f*Sin(y*186))*(1-u);
                float x=s*(w*u+crack);
                float eye=Eye(y,u), mouth=Mouth(y,u);
                float z=.052f+.19f*oval*Sqrt(1-.84f*u*u)+.014f*forward;
                z-=.077f*Exp(-1.32f*eye);
                z+=.018f*Exp(-2.51f*(eye-1.6f)*(eye-1.6f));
                z-=.042f*Exp(-1.4f*mouth);
                z+=.013f*Exp(-2.13f*(mouth-1.33f)*(mouth-1.33f));
                z+=.044f*Exp(-19*u*u-218*y*y);
                z-=.019f*Exp(-16*(u-.78f)*(u-.78f)-291*(y+.057f)*(y+.057f));
                return V(x,y,z);
            }
            Vector3 Surface(float y, float u) => Face(y,u,Sqrt(Max(0,4*u*(1-u))));
            float U(float a) => .5f+.5f*s*Cos(a);
            float Y(int j) => -.251f+.552f*j/(rows-1);
            m.Skin(rows,80,(j,a)=>Face(Y(j),U(a),Sin(a)),(j,a)=>
            {
                float y=Y(j),u=U(a);
                float eye=Eye(y,u), mouth=Mouth(y,u);
                if (Sin(a)<=0) return Ash;
                if (eye<1.09f || mouth<.93f) return Throat;
                if (eye<1.47f) return Mourning;
                if (mouth<1.76f && u<.828f) return s<0 ? Garnet : Velvet;
                if (u<.029f || u>.952f) return Tarnish;
                if (y<-.147f || u>.828f) return s<0 ? Ivory : Ash;
                return s<0 ? Cream : Parchment;
            });
            var at=Surface(.071f,.454f)+Vector3.forward*.018f;
            m.Oval(Velvet,at,V(.056f,.044f,.054f),default,20);
            m.Oval(Signal,at+Vector3.forward*.026f,V(.032f,.037f,.029f),default,18);
            m.Oval(Throat,at+Vector3.forward*.038f,V(.012f,.026f,.008f),default,12);
            m.Oval(Bone,at+V(-.007f,.009f,.042f),V(.008f,.009f,.006f),default,8);
            // Raised black lacquer brows, a tear that has cut a channel through
            // the glaze, and an uneven row of teeth on the other side.
            Vector3 Lacquer(float u) => Surface(Lid(u)+.092f+.023f*Sin(PI*u),u)+Vector3.forward*.005f;
            for (int i=0;i<8;i++)
            {
                float u=.091f+.091f*i;
                m.Rod(Pitch,Lacquer(u),Lacquer(u+.091f),.012f-.009f*u,.011f-.009f*u,7);
            }
            if (s>0)
            {
                for (int j=0;j<2;j++)
                {
                    Vector3 Tear(float t)
                    {
                        float u=.46f+.216f*j+.035f*Sin(t*PI*2);
                        return Surface(.026f-t*(.19f-.078f*j),u)+Vector3.forward*.006f;
                    }
                    for (int i=0;i<13;i++)
                        m.Rod(i<5 ? Pitch : Garnet,Tear(i/13f),Tear((i+1)/13f),.006f,-1,6);
                    m.Oval(Brocade,Tear(1),V(.021f,.034f,.019f),default,10);
                }
            }
            else
            {
                for (int j=0;j<7;j++)
                {
                    float u=.06f+.095f*j;
                    var tooth=Surface(Lip(u),u)+Vector3.forward*.011f;
                    m.Oval(Cream,tooth,V(.012f,.044f-.029f*u,.014f),V(0,0,-22*u),10);
                }
            }
            Vector3 Scar(float y,float u) => Surface(y,u)+Vector3.forward*.004f;
            m.Tendon(Iron,.006f,Scar(.262f,.59f),Scar(.231f,.53f),Scar(.216f,.64f),Scar(.161f,.44f));
            for (int j=0;j<5;j++)
            {
                float y=.214f-j*.078f;
                m.Oval(Tarnish,Scar(y,.924f),V(.021f,.021f,.028f),default,9);
            }
            m.Bake(this,tr);
            return tr;
        }
    }
}
