using UnityEngine;
using Paint = Depot.StationMesh.Paint;

namespace Depot
{
    public sealed partial class Station
    {
#if UNITY_EDITOR
        // Export independent editable parts. No dynamic lamp or duplicate desk in the player.
        internal static Mesh[] CounterParts()
        {
            var m = new StationMesh { frame = Quaternion.Euler(0,180,0) };
            var parts = new System.Collections.Generic.List<Mesh>();
            // The conveyor and funnel form a continuous path from desk to sorting chute.
            m.Box(Iron,0,.423f,2.8f,3.2f,.846f,1);
            m.Box(0x185850,0,.472f,2.79f,3.132f,.621f,1.035f);
            m.Box(Brass,0,.867f,2.8f,3.2f,.061f,1.058f);
            m.Box(Brass,0,.136f,2.8f,3.2f,.041f,1.041f);
            m.Panel(Black,0,.473f,2.261f,1.923f,.451f);
            m.Label(Mint,"ПРИЁМ",0,.48f,2.251f,.256f);
            m.Box(Black,0,.904f,3.022f,1.675f,.124f,1.703f);
            for (int j=0; j<16; j++)
            {
                float z = 2.274f+j*.106f;
                m.Cylinder(j<2?Brass:Steel,new Vector3(-.77f,.973f,z),new Vector3(.77f,.973f,z),.048f,.048f,10);
            }
            m.Box(Iron,0,1.514f,3.714f,2.088f,1.747f,.335f);
            m.Panel(Black,0,1.563f,3.54f,1.78f,1.25f);
            for (int j=-5; j<=5; j++)
                m.Box(j%2==0?0x263336:0x1b2b2c,j*.153f,1.638f,3.51f,.146f,1.055f,.031f);
            m.Box(Mint,0,2.148f,3.488f,1.825f,.042f,.077f);
            for(int sign=-1;sign<=1;sign+=2)
            {
                m.Box(Brass,.808f*sign,1,3.026f,.069f,.141f,1.673f);
                m.Box(Iron,1.156f*sign,1.692f,3.7f,.124f,3.3f,.412f);
                m.Box(Mint,1.144f*sign,1.721f,3.479f,.061f,1.11f,.039f);
                m.Box(Iron,1.213f*sign,.891f,2.8f,.718f,.133f,1.033f);
                m.Box(Mint,1.201f*sign,.977f,2.355f,.491f,.025f,.039f);
                for (int k=0;k<4;k++)
                    m.Panel(Mint,sign*(1.008f+k*.122f),.482f,2.252f,.063f,.342f,sign*-24);
            }
            parts.Add(m.Make("Counter", true));
            // Oversized mechanical bell for the stationmaster.
            var p = new Vector3(-1.197f,1,2.7f);
            m.Cylinder(Black,p,p+Vector3.up*.053f,.187f,.18f,24);
            m.Cylinder(Brass,p+Vector3.up*.062f,p+Vector3.up*.207f,.166f,.074f,24);
            m.Cylinder(Iron,p+Vector3.up*.194f,p+Vector3.up*.27f,.021f,.02f);
            m.Cylinder(Red,p+Vector3.up*.264f,p+Vector3.up*.298f,.064f,.064f);
            parts.Add(m.Make("Bell", true));
            m.Box(Iron,1.174f,1.08f,2.89f,.519f,.27f,.548f);
            m.Box(Bone,1.174f,1.243f,2.906f,.463f,.188f,.363f);
            m.Panel(Black,1.174f,1.237f,2.719f,.385f,.125f);
            m.Label(Mint,"00:00",1.174f,1.237f,2.711f,.081f);
            for(int x=0;x<3;x++) m.Box(x==2?Red:Brass,1.036f+x*.129f,1.226f,2.653f,.091f,.061f,.09f);

            parts.Add(m.Make("Ticket printer", true));
            m.Box(Iron,0,2.718f,3.554f,2.796f,.795f,.408f);
            m.Panel(Brass,0,2.718f,3.34f,2.727f,.722f);
            m.Panel(0x0d312b,0,2.718f,3.331f,2.656f,.648f);
            m.Label(Mint,"00",-.882f,2.718f,3.318f,.47f);
            m.Panel(Brass,-.457f,2.718f,3.318f,.022f,.545f);
            m.Label(Paper,"БАГАЖ",.427f,2.736f,3.318f,.359f);
            for(int j=-1;j<=1;j++)
                m.Box(Brass,0,3.376f+j*.096f,3.573f,2.053f-.391f*j,.041f,.12f);
            parts.Add(m.Make("Baggage sign", true));
            return parts.ToArray();
        }
#endif

        Transform train;
        Light trainLight;
        public void Depart(float elapsed)
        {
            float t = Mathf.Max(0, elapsed - .25f);
            train.localPosition = Vector3.forward * (2.03f * t * t);
            trainLight.intensity = 4.84f * (1 - Mathf.SmoothStep(0, 1, (t - 2.95f) * 1.6f));
        }

        void Platform(StationMesh m, Transform hall, int i)
        {
            // A recessed coach outside the tiled hall. Railings follow the collision plane.
            m.Box(Black, 0, -.091f, 4.69f, 8, .192f, 1.51f);
            m.Box(Black, 0, 3.689f, 4.68f, 8, 2.065f, 1.576f);
            m.Box(Iron, 0, 1.61f, 5.093f, 8, 3.28f, .212f);
            var platform = m;
            if (i == 0)
            {
                m.Panel(Black, 0, 1.53f, 4.981f, 8, 3.1f);
                for (int j = -1; j <= 1; j++)
                    for (int side = -1; side <= 1; side += 2)
                        m.Disc(Amber, 1.6f * j + .074f * side, 1.85f - .19f * j, 4.961f, .03f, .027f);
                m = new StationMesh { frame = platform.frame };
            }
            m.Box(i == 0 ? 0x126056 : 0x653533, 0, .461f, 4.906f, 8, 1.027f, .236f);
            m.Box(Bone, 0, 1.756f, 4.896f, 8, 1.556f, .184f);
            m.Box(Iron, 0, 2.658f, 4.987f, 8, .392f, .351f, 0, 32);
            m.Box(Red, 0, .89f, 4.774f, 8, .104f, .059f);
            m.Box(Brass, 0, 1.016f, 4.78f, 8, .032f, .058f);
            for (int k = 0; k < 4; k++) m.Box(Iron, 0, .219f + k * .095f, 4.769f, 8, .034f, .078f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                platform.Box(Iron, sign * 3.939f, 2.267f, 4.572f, .121f, 4.6f, 1.45f);
                platform.Box(Stone, (sign < 0 ? -3.62f : 3.50f), 2.29f, 4.19f, .513f, 4.59f, .698f);
                platform.Box(Brass, (sign < 0 ? -3.62f : 3.50f), 1.305f, 4.22f, .565f, .079f, .758f);
                platform.Box(Iron, (sign < 0 ? -3.62f : 3.50f), .632f, 4.2f, .528f, 1.256f, .706f);
                // Closed double doors.
                m.Box(Iron, sign * .494f, 1.221f, 4.644f, .981f, 2.46f, .276f);
                m.Panel(0x215251, sign * .494f, 1.221f, 4.501f, .891f, 2.36f);
                m.Panel(Brass, sign * .494f, 1.647f, 4.488f, .695f, 1.212f);
                m.Panel(Paint.Neon(0xf6aa65, 1.51f), sign * .494f, 1.647f, 4.475f, .61f, 1.131f);
                m.Box(Iron, sign * .15f, .891f, 4.434f, .07f, .439f, .136f);
                for (int j = 0; j < 2; j++)
                {
                    float x = sign * (1.76f + j * 1.455f);
                    m.Box(Iron, x, 1.701f, 4.74f, 1.342f, 1.181f, .171f);
                    m.Panel(Brass, x, 1.701f, 4.638f, 1.264f, 1.12f);
                    m.Panel(Paint.Neon(0xffbe7a, 1.91f), x, 1.701f, 4.631f, 1.174f, 1.012f);
                    m.Panel(Iron, x, 1.988f, 4.615f, 1.185f, .048f);
                    if (sign == 1 && j == 0 || sign == -1 && j == 1)
                    {
                        // A pair of impossible silhouettes, their tiny lights reflected in the glass.
                        m.Disc(Black, x + .054f, 1.831f, 4.585f, .172f, .042f, 18);
                        m.Panel(Black, x + .054f, 1.605f, 4.58f, .146f, .347f);
                        m.Disc(Black, x + .037f, 1.331f, 4.563f, .327f, .042f, 17);
                        for (int eye = -1; eye <= 1; eye += 2)
                            m.Panel(Lamp, x + .058f + eye * .061f, 1.84f, 4.546f, .032f, .036f);
                    }
                }
            }

            if (i == 0)
            {
                train = Child(hall, "Рейс 00", Vector3.zero);
                var coach = Keep(m.Make("Вагон"));
                for (int n = 0; n < 3; n++)
                {
                    var car = Child(train, "Вагон " + n, Vector3.back * (8.1f * n));
                    car.gameObject.AddComponent<MeshFilter>().sharedMesh = coach;
                    car.gameObject.AddComponent<MeshRenderer>().sharedMaterial = enamel;
                }
                m = platform;
            }
            m.Box(Iron, 0, 3.312f, 3.986f, 8, .711f, .423f);
            m.Box(Brass, 0, 2.964f, 3.968f, 8, .055f, .476f);
            m.Box(Black, 0, 3.203f, 3.75f, 2.43f, .412f, .092f);
            m.Label(Amber, "ПЛАТФОРМА 00", 0, 3.219f, 3.691f, .204f);
            m.Box(Brass, 0, .003f, 3.533f, 6.795f, .005f, .135f);
            for (int k = -4; k <= 4; k++)
            {
                m.Box(Iron, k * .795f, .492f, 3.928f, .075f, .985f, .082f);
                m.Box(Iron, k * .795f, .09f, 3.928f, .168f, .18f, .161f);
            }
            m.Box(Iron, 0, .424f, 3.924f, 6.984f, .04f, .05f);
            m.Cylinder(Brass, new Vector3(-3.58f, .931f, 3.897f), new Vector3(3.58f, .931f, 3.897f), .051f, .051f, 12);
            var glow = Bulb(hall, m.frame * new Vector3(0, 1.856f, 4.191f), 0xff8e47, 4.84f, 5.53f);
            if (i == 0) trainLight = glow;
        }
    }
}
