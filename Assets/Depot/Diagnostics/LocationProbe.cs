#if DEPOT_TEST
using UnityEngine;
using static Depot.ShiftState;

namespace Depot
{
    // Framing only, not a traversal test. Put cameras inside actual rooms and render the station.
    public sealed partial class DepotGame
    {
        static readonly (int hall, float x, float z, float facing)[] Angles =
        {
            (4,0,-2.62f,0), (4,.7f,1.21f,-117), (5,-.5f,-.5f,37),
            (12,.16f,-2,2), (15,-1,-1,35), (8,0,-1.7f,27),
            (0,0,1.5f,0), (4,0,-1.79f,0), (1,-1.2f,0,90), (0,.4f,1.3f,180), (0,-1.85f,.2f,157)
        };

        Intent FrameLocations(float elapsed)
        {
            if (elapsed < nextReport) return new Intent { yaw = yaw, pitch = pitch };
            nextReport = elapsed + .25f;
            int shot = stage % (Angles.Length + 1);
            var job = (Contract)(stage / (Angles.Length + 1));
            if ((int)job > 2)
            {
                Debug.Log("DEPOT_FRAMES_OK");
                Application.Quit();
                return default;
            }
            stage++;
            if (shot == 0)
            {
                SelectOrder(job);
                StartShift(9);
                Back();
                return default;
            }
            var frame = Angles[shot - 1];
            var pose = Center(frame.hall) + new Vector3(frame.x, 0, frame.z);
            world.crew[0].pos = pose;
            world.crew[0].hurt = 1;
            world.monsters[0].pos = shot == 7 ? Center(4) - Vector3.forward : Center(13);
            world.monsters[0].yaw = 180;
            world.monsters[1].yaw = 180;
            world.monsters[1].pos = shot == 8 ? Center(4) + Vector3.forward * 1.1f : Center(14);
            if (shot == 7) world.crew[0].honk = .3f;
            view.Reset(pose);
            yaw = frame.facing;
            pitch = 5;
            Snapshot(job + "-" + shot);
            return new Intent { yaw = yaw, pitch = pitch };
        }
    }
}
#endif
