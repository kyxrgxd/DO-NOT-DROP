using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        readonly Transform[] prints = new Transform[2], silhouettes = new Transform[2], reels = new Transform[2];
        readonly Light[] screenSpill = new Light[2];
        Transform readyLamp;

        void Projection(StationMesh m, Transform hall, int room, ShiftState state)
        {
            if (room == 15)
            {
                Projector(m, hall);
                return;
            }
            int id = state.screens[0] == room ? 0 : state.screens[1] == room ? 1 : -1;
            if (id < 0) return;
            var frame = Child(hall, "Экран " + room, Vector3.up * PrintHeight(room));
            frame.localRotation = Quaternion.AngleAxis(90 * ScreenSide(room),Vector3.up);
            var depth = StationMap.Halls[room].depth[ScreenSide(room)] - .14f;
            frame.localPosition += frame.forward*depth;
            float w = PrintWidth(room);
            frame.localScale = Vector3.one * w;
            var ink = new Paint(0x10121C);
            var sky = Paint.Neon(id == 0 ? 0x7adadd : 0xfcbb86, 1.08f);
            var silver = Paint.Neon(0xffefd6, 1.65f);
            // The incident survives in two separate frames. Each image is built in
            // screen space with its own moving foreground, without external textures.
            m.Panel(sky,0,0,0,.998f,.56f);
            m.Oval(silver,id == 0 ? .22f : -.25f,.114f,-.002f,.112f,.112f);
            for (int i = 0; i < 29; i++)
            {
                float x=(i-14)*.034f, h=.024f+.065f*Mathf.Abs(Mathf.Sin(i*i+.4f));
                m.Panel(new Paint(0x363445),x,-.099f+h*.5f,-.003f,.035f,h);
                m.Panel(silver,x,-.1f+.56f*h,-.004f,.007f,.007f);
            }
            m.Panel(ink,0,-.183f,-.005f,1,.194f);
            for (int i = -10; i <= 10; i++)
                m.Panel(sky,i*.043f,-.19f+.05f*Mathf.Sin(7.21f*i),-.006f,.069f,.003f);
            prints[id] = Mount(frame,"Свет проектора",Keep(m.Make("Остановившееся утро"))).transform;
            if (id == 0)
            {
                m.Panel(ink,0,-.077f,-.012f,.645f,.061f);
                m.Panel(ink,0,-.008f,-.012f,.436f,.088f);
                m.Panel(ink,-.113f,.059f,-.012f,.061f,.09f,-8);
                m.Panel(ink,0,.105f,-.012f,.008f,.155f);
                m.Panel(ink,.031f,.164f,-.012f,.06f,.034f);
                for (int k = -4; k <= 4; k++)
                {
                    m.Panel(silver,k*.046f,.001f,-.013f,.033f,.042f);
                    m.Oval(ink,k*.046f,.002f,-.014f,.009f,.014f,12);
                    m.Oval(ink,k*.046f,-.022f,-.014f,.015f,.016f,12);
                }
                m.Panel(ink,.315f,-.068f,-.012f,.069f,.051f,38);
            }
            else
            {
                m.Panel(ink,0,.005f,-.012f,.655f,.29f);
                m.Panel(silver,0,-.079f,-.013f,.655f,.007f);
                for (int k=-2; k<=2; k++)
                {
                    float x=k*.124f;
                    m.Panel(silver,x,.041f,-.014f,.099f,.129f);
                    if (k == 1)
                    {
                        m.Oval(ink,x,.034f,-.016f,.038f,.056f);
                        for (int j=-1;j<=1;j+=2) m.Oval(silver,x+.014f*j,.041f,-.017f,.008f,.004f,10);
                    }
                    else m.Panel(ink,x,.04f,-.015f,.005f,.13f);
                }
                m.Label(silver,"00",0,-.049f,-.016f,.036f);
            }
            silhouettes[id] = Mount(prints[id], "Пассажиры",Keep(m.Make("Последний сеанс"))).transform;
            screenSpill[id]=Bulb(hall,frame.localPosition-frame.forward*.84f,id==0 ? 0x64dedb : 0xf6a273,0,5);
            MarkTrack(m,Marquee,16);
            Mount(hall, "Позиция фонаря",Keep(m.Make("Метка")));
        }

        void Projector(StationMesh m, Transform hall)
        {
            var post=Child(hall,"Кинопроектор",new Vector3(.94f,0,.87f));
            post.localRotation=Quaternion.Euler(0,32,0);
            for (int i = 0; i < 3; i++)
            {
                var foot = Quaternion.AngleAxis(120 * i,Vector3.up) * Vector3.forward * .435f;
                m.Cylinder(Brass,foot,Vector3.up*1.04f,.035f,.055f);
            }
            m.Box(Ebony,0,1.22f,0,.36f,.51f,.64f);
            m.Box(Brass,0,1.46f,0,.381f,.036f,.671f);
            m.Box(Brass,0,1.015f,0,.381f,.046f,.671f);
            m.Disc(Iron,0,1.29f,-.44f,.14f,.29f);
            m.Disc(Gilt,0,1.29f,-.59f,.119f,.035f);
            m.Disc(Footlight,0,1.29f,-.62f,.09f,.031f);
            for(int i = 0; i < 7; ++i)
                m.Box(Brass,0,1.21f,.206f-.055f*i,.371f,.132f,.014f);
            Mount(post,"Блок объектива",Keep(m.Make("Оптика")));
            for (int i=0;i<2;i++)
            {
                m.Disc(Gilt,0,0,0,.25f,.08f,36);
                m.Disc(Ebony,0,0,-.043f,.223f,.008f,36);
                for(int j=0;j<4;j++) m.Box(Brass,0,0,-.052f,.036f,.462f,.025f,45*j);
                m.Disc(Amber,0,0,-.067f,.046f,.019f);
                reels[i]=Mount(post,"Катушка "+i,Keep(m.Make("Катушка")),new Vector3(-.119f,1.698f,(i-.5f)*.535f)).transform;
            }
            m.Disc(Mint,0,0,0,.092f,.021f,24);
            readyLamp=Mount(post,"Рабочий свет",Keep(m.Make("Сигнал")),new Vector3(0,1.29f,-.655f)).transform;
        }

        void UpdateProjection(ShiftState state)
        {
            readyLamp.gameObject.SetActive(state.projecting);
            for (int i = 0; i < 2; ++i)
            {
                reels[i].localRotation=Quaternion.Euler(0,90,state.projecting ? age*(i==0 ? 80 : 54) : 0);
                float progress=state.development[i];
                prints[i].gameObject.SetActive(state.projecting);
                screenSpill[i].intensity=state.projecting ? .88f+progress*4 : 0;
                silhouettes[i].gameObject.SetActive(progress > .025f);
                silhouettes[i].localPosition=Vector3.right * ((i==0 ? 1 : -1)*(.139f-.23f*progress));
                silhouettes[i].localScale=new Vector3(1,.12f+progress*.88f,1);
            }
        }
    }
}
