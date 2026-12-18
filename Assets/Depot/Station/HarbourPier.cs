using UnityEngine;
using Paint = Depot.StationMesh.Paint;
using static Depot.StationMap;

namespace Depot
{
    // The wooden decks follow the simulation's convex outlines down to the
    // diagonal cuts. Water shows through the gaps between neighbouring piers.
    public sealed partial class Station
    {
        static readonly Paint Boards = new Paint(0x88573e,5);
        static readonly Paint Rope = new Paint(0xcc9b65,4);
        static bool Cabin(int i) => i is 5 or 6 or 9 or 10;
        static bool BankEdge(int i, int s) => s switch
        {
            0 => i >= 12, 1 => i % 4 == 3, 2 => i < 4, _ => i % 4 == 0
        };

        static Vector3 GaugePosition(int i) => new Vector3(i % 2 == 0 ? 1.07f : -.73f, 2.71f, .22f);

        void PierCanopy(StationMesh m, Transform hall, int i)
        {
            var plan = Halls[i];
            bool cabin = Cabin(i);
            bool awning = i is 1 or 2 or 4 or 8 or 13 or 14;
            float roof = cabin ? 3.6f : 4.12f;
            float x = .5f*(plan.depth[1]-plan.depth[3]);
            float z = .5f*(plan.depth[0]-plan.depth[2]);
            float span = plan.depth[1]+plan.depth[3];
            float length = plan.depth[0]+plan.depth[2];
            if (cabin)
            {
                m.Box(new Paint(0x807467,4),x,roof+.04f,z,span+.16f,.12f,length+.16f);
                for (int j = -2; j <= 2; j++)
                    m.Box(Tar,x,roof-.086f,z+j*length*.216f,span,.17f,.128f);
            }
            else if (awning)
            {
                // Three-ply curved canopy. The river side is completely open.
                float half = span * .50f;
                for (int j = -4; j <= 4; ++j)
                {
                    float y = roof-.039f*j*j;
                    m.Box(j%2 == 0 ? Teal : Tar,x+j*half/4.5f,y,z,half/4.23f,.077f,length+.04f,-j*4.5f);
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    float u = z + end*(length*.5f-.25f);
                    m.Box(Tar,x,3.32f,u,span,.15f,.18f);
                    for (int side = -1; side <= 1; side += 2)
                        m.Cylinder(Oxide,new Vector3(x,roof,u),new Vector3(x+side*half,3.32f,u),.074f,.074f,6);
                }
            }

            var at = GaugePosition(i);
            var anchor = at + Vector3.up * .74f;
            if (cabin || awning)
                m.Cylinder(Tar, at, at+Vector3.up*(roof-at.y), .034f,.034f,8);
            else
            {
                float east = plan.depth[1], west = plan.depth[3];
                float y = anchor.y + .40f;
                m.Cylinder(Tar,new Vector3(east,y,0),anchor,.026f,.026f,6);
                m.Cylinder(Tar,new Vector3(-west,y,0),anchor,.026f,.026f,6);
                m.Cylinder(Tar, at,anchor,.029f,.029f,8);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float u = sign == 1 ? east : -west;
                    // Opening jambs support the cable instead of a pole across a gangway.
                    int side = sign == 1 ? 1 : 3;
                    float off = HalfDoor(i,side) + .089f;
                    m.Cylinder(Oxide,new Vector3(u,2.77f,off),new Vector3(u,y,0),.044f,.044f,8);
                }
            }
            m.Cylinder(Tar,at+Vector3.down*.24f,at+Vector3.down*.16f,.17f,.20f,16);
            m.Cylinder(Oxide,at+Vector3.up*.16f,at+Vector3.up*.22f,.207f,.166f,16);
            m.Cylinder(Tar,at+Vector3.up*.26f,at+Vector3.up*.38f,.25f,.061f,16);
            m.Cylinder(Paper,at+Vector3.down*.26f,at+Vector3.down*.24f,.129f,.115f,16);

            int colour = i is 1 or 3 or 6 or 8 or 12 or 14 ? 0xffae6b : 0x92d6ef;
            intensity[i] = (cabin ? 8.6f : 10.1f)*(style ? style.pendants : 1);
            pendants[i] = Bulb(hall,at+Vector3.down*.32f,colour,intensity[i],6.1f,true);
        }

        static void PierSide(StationMesh m, Transform hall, int i, int s, bool open, bool home)
        {
            var plan = Halls[i];
            var frame = m.frame;
            int prev = (s + 3) % 4, next = (s+1)%4;
            float depth = plan.depth[s], cut = plan.cut[s];
            float left = plan.cut[prev] - plan.depth[prev], right = plan.depth[next] - cut;
            var a = new Vector3(left,0,depth);
            var b = new Vector3(right,0,depth);
            var c = b + new Vector3(cut,0,-cut);
            Paint deck = Cabin(i) ? new Paint(0x777e70,4) : Boards;
            m.Face(deck,Vector3.zero,a,b,cut > 0 ? c : b);
            Band(m, Tar, b,a,-.40f,0);
            if (cut > 0)
            {
                Band(m,Tar,c,b,-.40f,0);
                m.origin = frame*((b+c)*.5f);
                m.frame = frame * Quaternion.AngleAxis(45,Vector3.up);
                PierBarrier(m,i,cut*1.414214f,BankEdge(i,s) || BankEdge(i,next),false);
                m.frame = frame;
            }
            if (!open)
            {
                m.origin = frame * ((a+b)*.5f);
                PierBarrier(m,i,right-left,BankEdge(i,s),true);
                m.origin = Vector3.zero;
                return;
            }

            float half = HalfDoor(i,s);
            m.origin = frame * new Vector3((left - half)*.5f,0,depth);
            PierBarrier(m,i,-half-left,false,false);
            m.origin = frame * new Vector3((right + half)*.5f,0,depth);
            PierBarrier(m,i,right-half,false,false);
            m.origin = Vector3.zero;

            // Connecting bridges are level with the planks. The two main bays
            // have their own wider sections and look out across the river.
            const float edge = ShiftState.Size * .5f;
            float length = edge - depth;
            float middle = (depth+edge)*.5f;
            bool narrow = half < 1;
            float top = home ? 2.50f : narrow ? 2.96f : 3.28f;
            m.Box(deck,0,-.116f,middle,half*2,.232f,length);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign*half;
                m.Box(Tar,x + sign*.064f,top*.5f,depth-.037f,.128f,top,.112f);
                m.Box(Rivet,x + sign*.066f,1.08f,depth-.038f,.143f,.09f,.138f);
                m.Box(Brass,x-.084f*sign,.004f,middle,.074f,.008f,length);
                m.Box(Cabin(i) || home ? Teal : Iron,x + sign*.04f,top*.5f,middle,.08f,top,length);
                m.Box(Walnut,x+sign*.004f,1.04f,middle,.037f,.11f,length);
                for (int n = 0; n < 3; n++)
                    m.Box(n == 1 ? Bone : Oxide,x+sign*.065f,1.41f+n*.125f,depth-.039f,.142f,.123f,.127f);
            }
            m.Box(Tar,0,top+.066f,middle,2*half+.27f,.132f,length+.22f);
            if (Cabin(i)) m.Panel(Teal,0,(3.60f+top)*.5f,depth,half*2,3.60f-top);
            if (home) HomeArrow(m,hall,top+.16f,depth);
        }

        static void PierBarrier(StationMesh m, int i, float width, bool openWater, bool uninterrupted)
        {
            if (width < .001f) return;
            int divisions = Mathf.Max(1,Mathf.CeilToInt(width/1.82f));
            if (openWater)
            {
                m.Box(Tar,0,.065f,0,width,.13f,.106f);
                for (int j = 0; j <= divisions; j++)
                {
                    float x = width*((float)j/divisions-.5f);
                    bool tall = uninterrupted && (j==0 || j==divisions);
                    float y = tall ? 3.48f : 1.10f;
                    m.Cylinder(Tar,new Vector3(x,-.95f,0),new Vector3(x,y,0),.088f,.061f,8);
                    m.Box(Rivet,x,.94f,0,.158f,.085f,.156f);
                    if (tall) m.Box(Amber,x,y,0,.156f,.13f,.154f);
                    if (j == divisions) continue;
                    float len = width/divisions;
                    m.Box(Steel,x+.5f*len,.92f,0,len,.063f,.062f);
                    var mid = new Vector3(x+len*.5f,.39f,0);
                    m.Cylinder(Rope,new Vector3(x,.59f,0),mid,.024f,.024f,6);
                    m.Cylinder(Rope,mid,new Vector3(x+len,.59f,0),.024f,.024f,6);
                }
                if (!uninterrupted || width < 1.86f) return;
                if (i is 3 or 12 or 15) Steps(m);
                if (width > 3.06f) FloatRing(m, -width*.30f,.84f,-.09f);
                return;
            }

            // Closed internal faces are solid to match hearing and visibility.
            float high = Cabin(i) ? 3.60f : 3.39f;
            m.Box(new Paint(Cabin(i) ? 0x34716c : 0x86583b,4),0,high*.5f,.038f,width,high,.076f);
            m.Panel(Canvas,0,.63f,-.009f,width,1.24f);
            m.Box(Iron,0,1.19f,-.035f,width,.084f,.07f);
            m.Box(Tar,0,high-.09f,-.038f,width,.18f,.12f);
            if (width < .64f) return;
            for (int k = 0; k < divisions; k++)
            {
                float x = width*((k+.5f)/divisions-.5f);
                if (k > 0) m.Box(Iron,x-width/(2*divisions),high*.5f,-.029f,.067f,high,.068f);
                if (width/divisions < .89f) continue;
                if (Cabin(i))
                {
                    m.Box(Iron,x,2.03f,-.026f,width/divisions-.14f,1.24f,.054f);
                    m.Panel(k%3 == 2 ? Paint.Neon(0xf19e4b,.72f) : Tar,x,2.03f,-.058f,width/divisions-.26f,1.12f);
                    m.Panel(Brass,x,2.36f,-.062f,width/divisions-.22f,.048f);
                    m.Panel(Brass,x,2.03f,-.062f,.048f,1.12f);
                }
                else if (k % 2 == 0)
                {
                    m.Disc(Rivet,x,2.09f,-.038f,.386f,.076f,28);
                    m.Disc(Black,x,2.09f,-.08f,.323f,.024f,28);
                    if (i % 3 == 1)
                    {
                        m.Oval(Amber,x,2.09f,-.10f,.22f,.107f);
                        m.Oval(Tar,x-.028f,2.09f,-.11f,.039f,.09f);
                    }
                }
            }
            if (uninterrupted && width > 1.21f)
            {
                m.Box(Tar,0,2.93f,-.075f,1.17f,.36f,.15f);
                m.Label(Paper,i.ToString("00"),0,2.93f,-.154f,.239f);
            }
        }

        static void Steps(StationMesh m)
        {
            for (int j = 0; j < 5; j++)
            {
                float z = .18f+j*.296f, y = -.124f-j*.15f;
                m.Box(Boards,0,y,z,1.42f,.117f,.305f);
                m.Box(Rivet,0,y+.045f,z+.127f,1.42f,.044f,.054f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var at = new Vector3(.69f*s,.91f,0);
                m.Cylinder(Iron,at,at+new Vector3(0,-.75f,1.46f),.041f,.041f);
                m.Box(Oxide,at.x,-.14f,1.46f,.10f,.82f,.10f);
            }
        }

        static void FloatRing(StationMesh m, float x, float y, float z)
        {
            Vector3 prev = new Vector3(x+.337f,y,z);
            for (int k = 1; k <= 24; k++)
            {
                float a = Mathf.PI*k/12;
                var point = new Vector3(x+.337f*Mathf.Cos(a),y+.337f*Mathf.Sin(a),z);
                var join = (point-prev).normalized * .012f;
                m.Cylinder(k%6 < 2 ? Bone : Red,prev-join,point+join,.074f,.074f,8);
                prev = point;
            }
        }

        static void PierFurniture(StationMesh m, int room, FurnitureKind kind)
        {
            switch (kind)
            {
                case FurnitureKind.Lockers:
                    m.Box(Teal,0,1.14f,0,1.34f,2.28f,.61f);
                    m.Box(Tar,0,2.31f,0,1.39f,.08f,.75f);
                    for (int j = -1; j <= 1; j+=2)
                    {
                        m.Panel(Flaking,.319f*j,1.14f,-.31f,.611f,2.22f);
                        m.Box(Iron,.319f*j,1.85f,-.329f,.51f,.29f,.036f);
                        for (int k=0;k<4;k++) m.Panel(Steel,.319f*j,1.74f+k*.072f,-.35f,.48f,.029f);
                    }
                    FloatRing(m,0,1.19f,-.339f);
                    break;
                case FurnitureKind.Radio:
                    YardFurniture(m,room,kind);
                    break;
                case FurnitureKind.Cart:
                    Cart(m,true);
                    break;
                case FurnitureKind.Table:
                    Table(m,room is 3 or 6);
                    break;
                case FurnitureKind.Chair:
                    Chair(m);
                    break;
                case FurnitureKind.Bench:
                    Bench(m);
                    break;
                case FurnitureKind.Drum:
                    if (room == 12) Cable(m);
                    else Drum(m,true);
                    break;
            }
        }
    }
}
