using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
        void Launch(StationMesh m, Vector3 position, float heading, bool cabin)
        {
            var mooring = Child(root, cabin ? "Речной трамвай" : "Шлюпка", position);
            mooring.localRotation = Quaternion.Euler(0,heading,0);
            float length = cabin ? 3.64f : 2.45f;
            float width = cabin ? 1.33f : .89f;
            float freeboard = cabin ? .81f : .49f;
            Vector3 Chine(int k, int sign, float h)
            {
                float t = (k-6)*.1666667f;
                float r = t < 0 ? 1 - .41f*t*t : 1 - .985f*t*t*t;
                var top = new Vector3(sign * width*r, freeboard + t*t*.22f, t*length);
                var keel = new Vector3(sign * width*r*.59f, -.34f, t*length*.85f);
                return Vector3.Lerp(keel,top,h);
            }

            for (int k = 0; k < 12; k++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int i = sign == 1 ? k : k+1;
                    int j = sign == 1 ? k+1 : k;
                    for (int b = 0; b < 3; b++)
                    {
                        float low = b == 0 ? 0 : b == 1 ? .40f : .80f;
                        float high = b == 0 ? .40f : b == 1 ? .80f : 1;
                        Paint paint = b == 0 ? Tar : b == 1 ? (cabin ? Teal : Oxide) : Canvas;
                        m.Face(paint,Chine(i,sign,low),Chine(i,sign,high),Chine(j,sign,high),Chine(j,sign,low));
                    }
                    var a = Chine(i,sign,1);
                    var btm = Chine(j,sign,1);
                    m.Face(Walnut, Chine(j,sign,.33f), btm, a, Chine(i,sign,.33f));
                    m.Cylinder(Tar, a, btm,.067f,.067f,8);
                    m.Cylinder(Rivet, Chine(i,sign,.82f), Chine(j,sign,.82f),.021f,.021f,6);
                    if (k % 2 == 0)
                        m.Cylinder(Oak, Chine(i,sign,.4f), a,.047f,.047f,6);
                }
                m.Face(Walnut, Chine(k,-1,.49f), Chine(k+1,-1,.49f), Chine(k+1,1,.49f), Chine(k,1,.49f));
            }
            m.Face(Teal,Chine(0,-1,0),Chine(0,-1,1),Chine(0,1,1),Chine(0,1,0));
            m.Cylinder(Tar, Chine(0,-1,1),Chine(0,1,1),.072f,.072f);
            for (int k = 2; k <= 9; k += 2)
            {
                var point = Chine(k,1,.73f);
                m.Box(Oak,0,point.y,point.z,2*point.x,.085f,.29f);
            }
            if (cabin) PilotHouse(m);
            else
            {
                m.Cylinder(Rivet,new Vector3(-.41f,.59f,-1.34f),new Vector3(.43f,.64f,1.52f),.041f,.041f,8);
                m.Box(Oak,.51f,.64f,1.68f,.19f,.048f,.54f);
                m.Cylinder(Iron,Vector3.up*.29f,Vector3.up*1.04f,.035f,.035f);
                m.Cylinder(BuoyRed,Vector3.up*1.03f,Vector3.up*1.25f,.095f,.095f);
                m.Cylinder(Tar,Vector3.up*1.25f,Vector3.up*1.31f,.119f,.079f);
            }
            var vessel = Mount(mooring,"Корпус",Keep(m.Make("Судно"))).transform;
            fleet.Add(vessel);
            Bulb(vessel,new Vector3(0, cabin ? 1.54f : 1.13f, cabin ? 1.91f : .45f),
                cabin ? 0xffaa56 : 0xff431b, cabin ? 2.8f : 1.7f,4.7f);
        }

        static void PilotHouse(StationMesh m)
        {
            m.Box(Canvas, 0,1.19f,-.41f,1.93f,1.39f,3.54f);
            m.Box(Tar,0,1.91f,-.41f,2.25f,.16f,3.86f);
            m.Box(Teal,0,2.025f,-.41f,2.18f,.077f,3.77f);
            m.Box(Oxide,0,.91f,-.41f,1.97f,.128f,3.61f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.frame = Quaternion.AngleAxis(sign*90,Vector3.up);
                for (int i = 0; i < 4; i++)
                {
                    float x = sign*.41f + .814f*(i-1.5f);
                    m.Box(Tar,x,1.45f,.969f,.81f,.72f,.06f);
                    m.Box(i==2 ? Black : Amber,x,1.45f,.977f,.719f,.613f,.068f);
                    // The passengers' eyes are glued to the landward glass.
                    if (i==1 || i==2)
                    {
                        m.Box(Black,x,1.31f,1.017f,.094f,.34f,.03f);
                        m.Disc(Black,x,1.49f,1.026f,.136f,.022f,16);
                        for (int e = -1; e <= 1; e += 2)
                            m.Disc(Lamp,x + .048f*e,1.52f,1.046f,.017f,.018f,8);
                    }
                }
                // Tyres hang between the launch and the wharf.
                for (int k = -1; k <= 1; k++)
                {
                    float x = 1.36f*k;
                    m.Cylinder(Tar, new Vector3(x,.91f,1.29f),new Vector3(x,.42f,1.42f),.023f,.023f,6);
                    m.Disc(Tar,x,.41f,1.39f,.313f,.137f,20);
                    m.Disc(Black,x,.41f,1.47f,.176f,.023f,20);
                }
            }
            m.frame = Quaternion.identity;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                m.Box(Tar,.438f*sign,1.45f,1.366f,.84f,.735f,.04f);
                m.Box(Amber,.438f*sign,1.45f,1.396f,.74f,.60f,.036f);
            }
            m.Cylinder(Tar,new Vector3(0,2,-1.45f),new Vector3(0,2.96f,-1.45f),.285f,.242f);
            m.Cylinder(Oxide,new Vector3(0,2.55f,-1.45f),new Vector3(0,2.81f,-1.45f),.269f,.269f);
            m.Cylinder(Steel,new Vector3(0,2,.81f),new Vector3(0,3.79f,.81f),.051f,.027f);
            m.Cylinder(Tar,new Vector3(-.76f,3.39f,.81f),new Vector3(.76f,3.39f,.81f),.032f,.032f);
            m.Cylinder(Lamp,new Vector3(0,3.73f,.81f),new Vector3(0,3.88f,.81f),.086f,.086f);
        }
    }
}
