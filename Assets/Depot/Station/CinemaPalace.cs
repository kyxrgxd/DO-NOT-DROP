using UnityEngine;
using Paint = Depot.StationMesh.Paint;
using static Depot.StationMap;

namespace Depot
{
    // Raised boxes sit outside the circulation aisles. All projection surfaces
    // are on solid walls guaranteed by RouteLayouts.Cinema for every seed.
    public sealed partial class Station
    {
        static readonly Paint Garnet = new Paint(0x9b1d32,4);
        static readonly Paint Velvet = new Paint(0x50192b,4);
        static readonly Paint Ebony = new Paint(0x241425,1);
        static readonly Paint Gilt = new Paint(0xe4b260,1);
        static readonly Paint Porcelain = new Paint(0xf3dbba);
        static readonly Paint Footlight = Paint.Neon(0xffcf85,2.5f);
        static readonly Paint Marquee = Paint.Neon(0xff993a,1.42f);

        static bool Auditorium(int room) => room is 3 or 6 or 9 or 12;
        static int ScreenSide(int room) => room == 6 ? 2 : 0;
        static float HallHeight(int i) => i is 4 or 8 ? 5.84f : i == 15 ? 5.26f :
            Auditorium(i) ? 5.13f : i == 5 || i == 10 ? 4.65f : 3.57f;
        static float PrintHeight(int i) => i == 9 ? 2.21f : 2.37f;
        static float PrintWidth(int i) => i switch { 3 => 3.51f, 6 => 3.90f, _ => 4.82f };
        static bool Gallery(int i,int s) => (i == 8 || i == 12) && s == 3 || i == 3 && s == 2 || i == 15 && s == 1;
        static Paint HallVelvet(int i) => i switch
        {
            1 or 2 or 3 => new Paint(0x174959,4),
            6 or 7 or 10 or 11 => new Paint(0x532642,4),
            12 or 13 or 14 => new Paint(0x5b2032,4),
            _ => Velvet
        };

        void PicturePalace(StationMesh m, Transform hall, int i)
        {
            float h = HallHeight(i);
            bool gallery = Auditorium(i) || i is 8 or 15;
            bool chandelier = i is 1 or 4 or 5 or 8 or 10;
            bool cold = i is 2 or 3 or 6 or 11 or 13;
            var carpet = new Paint(cold ? 0x33536c : i == 15 ? 0x572638 : 0x892c35,7);
            m.Box(carpet,0,-.06f,0,ShiftState.Size,.12f,ShiftState.Size);
            m.Box(Ebony,0,h+.075f,0,ShiftState.Size,.15f,ShiftState.Size);

            // Paired brass lines along the approach, split around the floor medallion.
            for (int s = 0; s < 4; s++)
            {
                m.frame = Quaternion.AngleAxis(s*90,Vector3.up);
                float from = Auditorium(i) || i == 15 ? 1.54f : 1.02f;
                for (int sign = -1; sign <= 1; sign+=2)
                {
                    m.Box(Gilt,.79f*sign,.002f,(5+from)*.5f,.054f,.004f,5-from);
                    m.Box(Ebony,.87f*sign,.003f,(5+from)*.5f,.073f,.006f,5-from);
                }
            }

            m.frame = Quaternion.identity;
            float radius = Auditorium(i) || i == 15 ? 1.76f : 1.32f;
            m.Cylinder(Ebony,Vector3.zero,Vector3.up*.009f,radius,radius,48);
            m.Cylinder(Gilt,Vector3.up*.009f,Vector3.up*.012f,radius-.055f,radius-.055f,48);
            m.Cylinder(HallVelvet(i),Vector3.up*.012f,Vector3.up*.015f,radius-.087f,radius-.087f,48);
            for (int j=0; j<24; j++)
            {
                m.frame = Quaternion.AngleAxis(15*j,Vector3.up);
                m.Box(j%3==0 ? Gilt : Ebony,0,.017f,radius*.61f,.041f,.004f,radius*.32f);
            }
            m.frame = Quaternion.identity;
            float offset = gallery ? -1.35f : 0;
            float level = Mathf.Min(h-.48f, gallery ? 4.04f : 3.72f);
            if (chandelier)
            {
                // A stepped crystal waterfall with a brass crown.
                const float y = .19f;
                float r = i is 4 or 8 ? 1.21f : .63f;
                float rim = level + y;
                m.Cylinder(Iron,Vector3.up*rim,Vector3.up*h,.042f,.048f,8);
                m.Cylinder(Gilt,Vector3.up*rim,Vector3.up*(rim+.067f),r,r,32);
                for (int j = 0; j < 24; j++)
                {
                    m.frame = Quaternion.AngleAxis(15*j,Vector3.up);
                    if (j%4==0)
                        m.Cylinder(Brass,new Vector3(0,rim,.87f*r),new Vector3(0,h,.14f*r),.017f,.017f,6);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = (1-k*.26f)*r;
                        float length = (.24f+k*.14f)*r + (j%2 == 0 ? .08f : 0);
                        var v = new Vector3(0,rim,at);
                        m.Cylinder(k == 1 ? Gilt : j%3 == 0 ? Footlight : Bone,v,v-Vector3.up*length,.034f,.028f,5);
                    }
                }
                m.frame = Quaternion.identity;
                m.Cylinder(Lamp,Vector3.up*(level-.37f*r),Vector3.up*rim,r*.17f,.31f*r,16);
                level -= .52f*r;
                offset = 0;
            }
            else
            {
                var socket = new Vector3(offset,level,0);
                m.Cylinder(Brass,socket,socket+Vector3.up*(h-level),.031f,.031f);
                m.Cylinder(Ebony,socket,socket+Vector3.up*.15f,.39f,.21f,16);
                m.Cylinder(cold ? Tube : Lamp,socket,socket-Vector3.up*.12f,.34f,.19f,16);
                level -= .18f;
            }

            int colour = cold ? 0x8dbdff : i == 15 ? 0xff7959 : 0xffb065;
            intensity[i] = (gallery ? 10.1f : 8.9f)*(style ? style.pendants : 1);
            pendants[i] = Bulb(hall,new Vector3(offset,level-.08f,0),colour,intensity[i],level+3.1f,true);
            Bulb(hall,new Vector3(offset,level,0),colour,chandelier ? 2.5f : 1.4f,5.34f);
        }

        static void PalaceWall(StationMesh m, Transform hall, int i, int s, bool open, bool home)
        {
            var plan = Halls[i];
            int prev = (s + 3)%4;
            float depth = plan.depth[s], cut=plan.cut[s], h = HallHeight(i);
            float left = plan.cut[prev] - plan.depth[prev], right = plan.depth[(s+1)%4]-cut;
            var frame = m.frame;
            if (cut > 0)
            {
                m.origin = frame * new Vector3(right+cut*.5f,0,depth-cut*.5f);
                m.frame = frame * Quaternion.AngleAxis(45,Vector3.up);
                Proscenium(m,i,h,cut*1.414214f,cut > 1.35f);
                m.frame = frame;
            }
            if (open)
            {
                float half = HalfDoor(i,s);
                m.origin = frame * new Vector3((left-half)*.5f,0,depth);
                Proscenium(m,i,h,-half-left,false);
                m.origin = frame * new Vector3((right+half)*.5f,0,depth);
                Proscenium(m,i,h,right-half,false);
                m.origin = Vector3.zero;
                PalaceDoor(m,hall,depth,half,h,home);
            }
            else if (Auditorium(i) && s == ScreenSide(i))
            {
                m.origin = frame * Vector3.forward * depth;
                m.Panel(HallVelvet(i),(left+right)*.5f,h*.5f,0,right-left,h);
                Stage(m,hall,i);
            }
            else
            {
                m.origin = frame * new Vector3((left+right)*.5f,0,depth);
                if (Gallery(i,s)) Audience(m,hall,right-left,h);
                else Proscenium(m,i,h,right-left,true);
            }
            m.origin = Vector3.zero;
        }

        static void PalaceDoor(StationMesh m, Transform hall, float z, float half, float h, bool home)
        {
            float length = ShiftState.Size*.5f-z;
            float top = home ? 2.50f : half > 1 ? 3.45f : 2.81f;
            m.Panel(Ebony,0,(h+top)*.5f,z,2*half,h-top);
            m.Box(Ebony,0,top+.036f,z+length*.5f,2*half,.072f,length);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign*half;
                m.Box(Velvet,x+sign*.024f,top*.5f,z+length*.5f,.048f,top,length);
                m.Box(Gilt,x+sign*.019f,.93f,z+length*.5f,.057f,.044f,length);
                m.Box(Ebony,x+sign*.092f,top*.5f,z-.052f,.184f,top,.104f);
                m.Box(Gilt,x+sign*.121f,top*.5f,z-.126f,.029f,top,.046f);
                m.Box(Gilt,x+sign*.057f,top*.5f,z-.126f,.029f,top,.046f);
                m.Box(Marquee,x+sign*.09f,.47f,z-.144f,.038f,.42f,.018f);
            }
            for (int j = 0; j<3; j++)
                m.Box(j==1 ? Ebony : Brass,0,top+.048f+j*.094f,z-.067f,half*2+.44f-.15f*j,.094f,.165f);
            if (home) HomeArrow(m,hall,top+.15f,z);
            else for (int k=-3;k<=3;k++)
                m.Disc(k%2==0 ? Marquee : Gilt,half*k*.31f,top+.141f,z-.168f,.031f,.046f,10);
        }

        static void Proscenium(StationMesh m,int i,float h,float width,bool mask)
        {
            if (width <= .001f) return;
            m.Panel(HallVelvet(i),0,h*.5f,0,width,h);
            m.Box(Ebony,0,.49f,-.017f,width,.98f,.034f);
            m.Box(Brass,0,.977f,-.031f,width,.048f,.062f);
            m.Box(Brass,0,.13f,-.031f,width,.058f,.062f);
            m.Box(Gilt,0,h-.23f,-.06f,width,.081f,.12f);
            m.Box(Ebony,0,h-.13f,-.088f,width,.12f,.176f);
            if (width < .34f) return;
            int n = Mathf.CeilToInt(width / 1.67f);
            for (int k=0;k<=n;k++)
            {
                float x = width*(k/(float)n-.5f);
                m.Box(Gilt,x,h*.5f,-.035f,.040f,h-.46f,.07f);
                if (k==0 || k==n) continue;
                m.Box(Ebony,x,2.02f,-.058f,.273f,.99f,.116f);
                for (int sign=-1;sign<=1;sign+=2)
                    m.Box(Gilt,x+sign*.096f,2.06f,-.129f,.028f,.82f,.033f);
                m.Box(Marquee,x,2.04f,-.139f,.083f,.65f,.033f);
            }
            if (width < 1.14f) return;
            for (int k=0;k<n;k++)
            {
                float u=width*((k+.5f)/n-.5f);
                if (mask && k==n/2 && width/n > 1.06f)
                {
                    TheatreMask(m,u,2.13f,i%2==0);
                    continue;
                }
                float scale=Mathf.Min(1,width/n);
                for (int ray = -3; ray <= 3; ray++)
                {
                    float a=ray*11*Mathf.Deg2Rad;
                    float l=(.92f-.064f*Mathf.Abs(ray))*scale;
                    m.Panel(ray==0 ? Gilt : Brass,u - Mathf.Sin(a)*l*.5f,1.58f+Mathf.Cos(a)*l*.5f,-.031f,
                        .032f,l,ray*11);
                }
                m.Disc(Ebony,u,1.57f,-.053f,.161f,.063f,18);
                m.Disc(Brass,u,1.57f,-.091f,.123f,.019f,18);
            }
        }

        static void TheatreMask(StationMesh m,float x,float y,bool laughing)
        {
            m.Panel(Brass,x,y,-.021f,.759f,.759f,45);
            m.Panel(Ebony,x,y,-.028f,.71f,.71f,45);
            m.Oval(Gilt,x,y+.05f,-.032f,.372f,.628f);
            m.Oval(laughing ? Porcelain : Steel,x,y+.049f,-.039f,.34f,.594f);
            for (int sign=-1; sign<=1; sign+=2)
            {
                float at = x+.15f*sign;
                m.Panel(Black,at,y+.26f,-.047f,.215f,.065f,sign*(laughing ? -18 : 20));
                m.Oval(Ebony,at,y+.147f,-.05f,.111f,.064f);
                m.Oval(Footlight,at-.024f,y+.147f,-.055f,.017f,.029f,10);
                m.Panel(Velvet,at+.054f*sign,y+.014f,-.051f,.017f,.214f,sign*4);
            }
            m.Oval(Black,x,y-.22f,-.054f,laughing ? .215f : .086f,laughing ? .137f : .20f);
            if (laughing)
                for (int j=-3;j<=3;j++)
                    m.Panel(Bone,x+.045f*j,y-.169f,-.063f,.027f,.127f-j*j*.006f,7*j);
        }
    }
}
