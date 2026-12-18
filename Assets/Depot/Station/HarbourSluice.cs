using UnityEngine;

namespace Depot
{
    public sealed partial class Station
    {
        Transform valve, pennant;
        float opening;

        void SluiceWheel(StationMesh m, Transform hall, int room)
        {
            MarkTrack(m,Amber,32);
            Mount(hall,"Шлюз",Keep(m.Make("Зона шлюза")));
            var post=Child(hall,"Ворот",new Vector3(room==3 ? .85f : -.85f,0,.81f));
            post.localRotation=Quaternion.AngleAxis(room==3 ? 49 : -49, Vector3.up);
            m.Cylinder(Tar,Vector3.zero,Vector3.up*1.22f,.18f,.12f,20);
            m.Cylinder(Brass,Vector3.up*.92f,Vector3.up*1.05f,.145f,.145f);
            m.Disc(Iron,0,1.18f,-.161f,.135f,.32f);
            m.Cylinder(Brass,Vector3.up,Vector3.up*2.39f,.026f,.026f);
            m.Box(BuoyRed,0,.83f,0,.291f,.052f,.291f);
            Mount(post,"Стойка",Keep(m.Make("Стойка")));
            for (int i = 0; i < 32; i++)
            {
                var a=Quaternion.AngleAxis(i*11.25f,Vector3.forward)*Vector3.up;
                var b=Quaternion.AngleAxis((i+1)*11.25f,Vector3.forward)*Vector3.up;
                m.Cylinder(Flaking,a*.41f,b*.41f,.037f,.037f);
                if (i%4!=0) continue;
                m.Cylinder(Brass,Vector3.zero,a*.497f,.02f,.027f);
                m.Cylinder(Boards,a*.47f,a*.59f,.033f,.034f);
            }
            m.Disc(Brass,0,0,0,.119f,.095f);
            m.Disc(BuoyRed,0,0,-.055f,.066f,.021f);
            valve=Mount(post,"Штурвал",Keep(m.Make("Штурвал")),new Vector3(0,1.18f,-.333f)).transform;
            m.Box(Mint,.237f,0,0,.459f,.261f,.023f);
            m.Box(Tar,.239f,0,-.015f,.042f,.138f,.013f);
            pennant=Mount(post,"Открыто",Keep(m.Make("Флаг"))).transform;
        }

        void TickSluice(float dt, bool open)
        {
            opening=Mathf.MoveTowards(opening,open ? 1 : 0,dt);
            valve.localRotation=Quaternion.Euler(0,0,Mathf.SmoothStep(0,301,opening));
            pennant.gameObject.SetActive(open);
            pennant.localPosition=Vector3.up*(1.46f+.75f*opening);
        }
    }
}
