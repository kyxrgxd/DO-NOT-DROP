using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        MeshRenderer seal03, seal12;

        // A little house in crayon, still taped to the lid. Both the prologue
        // and a porter looking down at the handle see the same sunrise.
        MeshRenderer MakeFatherCase(Transform root)
        {
            var tr = Joint(root, "Чемодан отца");
            var m = new Sculpt();
            const int scarlet = 0xD52924, piping = 0xFF7950;
            m.Box(scarlet,V(0,.224f,0),V(.718f,.435f,.323f),.049f);
            m.Box(Velvet,V(0,.224f,0),V(.733f,.446f,.025f),.009f);
            m.Box(Brass,V(0,.224f,0),V(.736f,.448f,.009f),.004f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Hide,V(s*.298f,.224f,0),V(.037f,.448f,.334f),.014f);
                m.Box(Brass,V(s*.298f,.449f,0),V(.061f,.023f,.086f));
                m.Box(Leather,V(s*.298f,.461f,0),V(.035f,.008f,.051f));
                for (int f = -1; f <= 1; f += 2)
                {
                    for (int j = 0; j < 2; j++)
                    {
                        float y = .055f + j*.336f;
                        m.Box(Tarnish,V(s*.312f,y,f*.124f),V(.113f,.102f,.097f),.035f);
                        m.Oval(Gold,V(s*.30f,y,f*.173f),V(.025f,.025f,.014f),default,10);
                        m.Rod(piping,V(-.259f,y,.162f*f),V(.259f,y,.162f*f),.003f,-1,6);
                    }
                    for (int j = 0; j < 9; j++)
                    {
                        var stitch = V(s*.294f,.12f+.025f*j,.167f*f);
                        m.Rod(Brass,stitch,stitch+.012f*Vector3.up,.0025f,-1,6);
                    }
                }
                // The paper is tilted. Build the house, sun and grass in its local frame.
                var rot = Quaternion.Euler(0,0,-6);
                Vector3 Draw(float x, float y, float z = 0) => V(-.049f,.222f,.17f*s) + rot*V(x,y,s*z);
                m.Box(Ivory,Draw(0,0),V(.263f,.201f,.012f),.005f,rot.eulerAngles);
                m.Box(Parchment,Draw(-.031f,.094f,.008f),V(.089f,.036f,.009f),.003f,V(0,0,-13));
                void Line(int pigment, float x, float y, float u, float v) =>
                    m.Rod(pigment,Draw(x,y,.007f),Draw(u,v,.007f),.005f,.003f,6);
                Line(0x398D69,-.118f,-.076f,.122f,-.066f);
                Line(Ink,-.045f,-.078f,-.049f,.008f);
                Line(Ink,.079f,-.072f,.071f,.015f);
                Line(Red,-.072f,-.007f,.011f,.069f);
                Line(Red,.008f,.069f,.088f,.003f);
                Line(Red,-.055f,.002f,.079f,.013f);
                m.Box(Honey,Draw(-.013f,-.028f,.007f),V(.033f,.035f,.006f),.002f,rot.eulerAngles);
                m.Box(Leather,Draw(.039f,-.045f,.007f),V(.036f,.054f,.006f),.002f,rot.eulerAngles);
                m.Oval(Badge,Draw(-.093f,.043f,.007f),V(.036f,.032f,.008f),default,12);
                for (int i = 0; i < 7; i++)
                {
                    float x = Cos(i*.898f), y = Sin(i*.898f);
                    Line(Amber,-.093f+x*.021f,.043f+y*.021f,-.093f+x*.035f,.043f+y*.035f);
                }
            }
            AddHandle(m,0,.071f);
            seal03 = MakeSeal(tr,-1,"03");
            seal12 = MakeSeal(tr,1,"12");
            return m.Bake(this,tr);
        }

        MeshRenderer MakeSeal(Transform tr, int side, string label)
        {
            var band = new Sculpt();
            float x = side*.219f;
            band.Box(Coal,V(x,.226f,0),V(.077f,.454f,.352f),.016f);
            for (int s = -1; s <= 1; s += 2)
            {
                band.Box(Brass,V(x,.245f,.179f*s),V(.109f,.121f,.029f));
                band.Box(Iron,V(x,.245f,.193f*s),V(.089f,.098f,.014f));
                band.Oval(Signal,V(x,.253f,.201f*s),V(.043f,.043f,.015f),default,14);
                band.Box(Signal,V(x,.229f,.201f*s),V(.018f,.035f,.011f));
                for (int j = 0; j < 3; j++)
                    band.Box(Brass,V(x,.113f+j*.018f,.176f*s),V(.069f,.008f,.005f));
            }
            return band.Bake(this,Joint(tr,"Пломба " + label));
        }
    }
}
