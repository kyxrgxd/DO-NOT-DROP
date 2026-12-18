using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        static void Audience(StationMesh m, Transform hall, float width, float h)
        {
            // An entire raked auditorium behind the low balustrade. The first
            // row starts beyond the collision plane, not in the playable aisle.
            const float length = 4.65f;
            m.Panel(Ebony,0,h*.5f,length,width,h);
            m.Box(Velvet,0,h+.016f,length*.5f,width,.055f,length);
            m.Box(Ebony,0,.32f,-.027f,width,.64f,.093f);
            m.Box(Gilt,0,.63f,-.047f,width,.072f,.135f);
            m.Box(Brass,0,.125f,-.047f,width,.033f,.135f);
            for (int j = -4; j <= 4; j++) m.Panel(Brass,j*.101f*width,.36f,-.085f,.18f,.18f,45);

            for (int side=-1;side<=1;side+=2)
            {
                m.Box(HallVelvet(1),side*width*.5f,h*.5f,length*.5f,.088f,h,length);
                m.Box(Brass,side*width*.5f,h*.5f,-.085f,.114f,h,.139f);
                Curtain(m,side*(width*.5f-.259f),.49f,h-.38f,.46f,.057f);
                for (int k = 0; k < 4; k++)
                    m.Box(Footlight,side*(width*.5f-.054f),1.48f+k*.55f,1.2f+k*.89f,.084f,.29f,.22f);
            }

            int count=Mathf.Max(3,Mathf.FloorToInt((width-1.10f)/.66f));
            for (int row = 0; row < 4; row++)
            {
                float y = .59f + row*.55f;
                float z = .10f+row*1.12f;
                m.Box(Ebony,0,y*.5f,z+.56f,width,y,1.12f);
                m.Box(Brass,0,y-.033f,z,width,.056f,.062f);
                for (int n=0; n<count; n++)
                {
                    float x = .66f*(n-(count-1)*.5f);
                    var saved = m.origin;
                    m.origin += m.frame * new Vector3(x,y,z+.59f);
                    int key = 11*row + n;
                    VelvetSeat(m,key%5==1 || key%7==3 || key==0 || key==count-1, key);
                    m.origin = saved;
                }
            }

            m.Box(Ebony,0,h-.40f,-.037f,width,.80f,.17f);
            m.Box(Brass,0,h-.75f,-.094f,width,.071f,.116f);
            int lamps = Mathf.FloorToInt(width/.28f);
            for (int j=0;j<lamps;j++)
                m.Disc(j%4==0 ? Marquee : Gilt,(j-(lamps-1)*.5f)*.26f,h-.51f,-.14f,.053f,.052f,12);
            Bulb(hall, m.origin+m.frame*new Vector3(.84f,3.8f,1.55f),0xc43c3e,4.6f,5.5f);
            Bulb(hall, m.origin+m.frame*new Vector3(-1.28f,2.4f,.12f),0xffad6b,1.76f,4.7f);
        }

        static void VelvetSeat(StationMesh m,bool occupied,int index)
        {
            m.Box(Ebony,0,.22f,.054f,.46f,.44f,.42f);
            m.Box(Garnet,0,.45f,-.027f,.53f,.13f,.486f);
            m.Box(Velvet,0,.792f,.22f,.56f,.71f,.127f,0,9);
            m.Disc(Garnet,0,1.13f,.273f,.278f,.124f,14);
            m.Panel(Garnet,0,.939f,.124f,.518f,.527f);
            for (int sign=-1; sign<=1; sign+=2)
            {
                m.Box(Brass,.274f*sign,.38f,0,.052f,.76f,.064f);
                m.Box(Ebony,.273f*sign,.734f,0,.094f,.072f,.515f);
            }
            if (!occupied) return;
            float headY = 1.29f + .079f*Mathf.Sin(index*7);
            float lean = Mathf.Sin(index*2.7f)*.057f;
            m.Cylinder(Black,new Vector3(0,.52f,0),new Vector3(0,1.07f,.022f),.155f,.218f,10);
            m.Cylinder(Black,new Vector3(0,1,.022f),new Vector3(lean,headY,-.082f),.153f,.061f,8);
            m.Oval(Ebony,lean,headY,-.153f,.135f,.187f,16);
            for (int side=-1;side<=1;side+=2)
            {
                m.Cylinder(Tar,new Vector3(side*.176f,1.01f,0),new Vector3(side*.263f,.762f,-.097f),.074f,.069f,8);
                m.Oval(index%4==1 ? Lamp : Paper,lean+.058f*side,headY+.016f,-.155f,.015f,.025f,8);
                m.Box(Bone,side*.26f,.787f,-.154f,.054f,.046f,.16f);
            }
            if (index%2==0)
            {
                m.Disc(Tar,lean,headY+.116f,-.051f,.145f,.204f,16);
                m.Panel(Tar,lean,headY+.109f,-.163f,.426f,.035f,index%13);
            }
            else m.Oval(Black,lean,headY-.074f,-.16f,.027f,.051f,10);
        }

        static void Curtain(StationMesh m,float x,float low,float top,float width,float depth)
        {
            int folds=Mathf.Max(3,Mathf.CeilToInt(width/.135f));
            for (int k = 0; k < folds; ++k)
            {
                float u = x + width*((k+.5f)/folds-.5f);
                float y = low + .073f*Mathf.Abs(k-folds*.5f);
                var foot = new Vector3(u,y,depth);
                float radius = width/folds*.78f;
                m.Cylinder(k%2==0 ? Garnet : new Paint(0x71192a,4),foot,new Vector3(u,top,depth),radius,radius*.98f,8);
                m.Cylinder(Brass,foot,foot+Vector3.up*.034f,radius+.005f,radius+.005f,8);
            }
        }

        static void Stage(StationMesh m, Transform hall, int i)
        {
            float y=PrintHeight(i), w=PrintWidth(i), h=w*9/16;
            m.Box(Ebony,0,y,-.041f,w+.36f,h+.46f,.081f);
            m.Box(Gilt,0,y,-.09f,w+.168f,h+.168f,.031f);
            m.Box(Black,0,y,-.112f,w+.13f,h+.13f,.021f);
            for (int side=-1; side<=1;side+=2)
            {
                Curtain(m,side*(w*.5f+.157f),.07f,4.53f,.273f,-.134f);
                m.Box(Gilt,side*(w*.5f+.116f),1.56f,-.198f,.206f,.271f,.067f);
                m.Box(Brass,side*(w*.5f+.116f),1.56f,-.243f,.162f,.174f,.052f,30);
            }
            float cornice = y + h*.5f;
            for (int j=-3;j<=3;j++)
            {
                float x=j*(w+.36f)/7;
                m.Oval(Garnet,x,cornice+.46f,-.18f,w*.091f,.358f,24);
                m.Oval(Gilt,x,cornice+.147f,-.193f,.046f,.083f,10);
            }
            m.Box(Ebony,0,cornice+.674f,-.101f,w+.50f,.463f,.163f);
            m.Panel(Gilt,0,cornice+.445f,-.188f,w+.47f,.055f);
            m.Label(Footlight,i.ToString("00"),0,cornice+.675f,-.19f,.258f);
            for(int j=-4;j<=4;j++)
                m.Disc(j%2==0 ? Marquee : Brass,j*w*.091f,.68f,-.072f,.043f,.057f,10);
            Bulb(hall,m.origin+m.frame*new Vector3(0,.83f,-.61f),0xff9653,1.05f,3.9f);
        }

        static void PalaceFurniture(StationMesh m,int room,FurnitureKind kind)
        {
            switch(kind)
            {
                case FurnitureKind.Bench:
                    for (int side = -1;side<=1;side+=2)
                    {
                        var saved = m.origin;
                        m.origin += m.frame*Vector3.right*(.331f*side);
                        VelvetSeat(m,false,0);
                        m.origin = saved;
                    }
                    break;
                case FurnitureKind.Chair:
                    m.Box(Ebony,0,.23f,.015f,.405f,.46f,.401f);
                    m.Box(Garnet,0,.48f,0,.476f,.10f,.46f);
                    m.Box(Garnet,0,.77f,.18f,.45f,.61f,.095f);
                    m.Disc(Velvet,0,1.04f,.18f,.222f,.08f);
                    break;
                case FurnitureKind.Table:
                    Table(m,room is 1 or 5 or 14);
                    break;
                case FurnitureKind.Cart:
                    Cart(m,false);
                    for (int j=-1;j<=1;j++)
                    {
                        var bottom = new Vector3(j*.46f,.362f,0);
                        for (int k=0;k<j+3;k++)
                        {
                            m.Cylinder(k%2==0 ? Steel : Gilt,bottom,bottom+Vector3.up*.076f,.215f,.215f,16);
                            bottom += Vector3.up*.083f;
                        }
                    }
                    break;
                case FurnitureKind.Drum:
                    for (int k=0;k<7;k++)
                    {
                        var low = Vector3.up*(k*.118f);
                        m.Cylinder(k%2==0 ? Gilt : Iron,low,low+Vector3.up*.113f,.311f,.311f,16);
                        m.Cylinder(Ebony,low+Vector3.up*.016f,low+Vector3.up*.083f,.313f,.313f,16);
                    }
                    break;
                case FurnitureKind.Lockers:
                    m.Box(Ebony,0,1.13f,0,1.37f,2.26f,.748f);
                    for (int n = 0; n < 6; n++)
                    {
                        float y = .361f+n*.32f;
                        m.Box(Gilt,0,y-.148f,-.283f,1.39f,.026f,.267f);
                        for (int j = -2; j <= 2; j++)
                        {
                            float x = j*.257f;
                            m.Disc((j+n)%3==0 ? Steel : Brass,x,y,-.366f,.121f,.092f,12);
                            m.Disc(Ebony,x,y,-.416f,.048f,.006f,8);
                        }
                    }
                    break;
                case FurnitureKind.Radio:
                    Radio(m);
                    break;
            }
        }
    }
}
