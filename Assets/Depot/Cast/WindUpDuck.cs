using UnityEngine;
using static UnityEngine.Mathf;

namespace Depot
{
    public sealed partial class Cast
    {
        sealed class Boat
        {
            public Transform hull, key;
            public Vector3 last;
            public bool placed;
        }

        readonly Boat[] boats;

        Boat MakeDuck(Transform parent, int id)
        {
            var hull = Joint(parent, id == 0 ? "Утёнок • Лимон" : "Утёнок • Мята");
            var key = Joint(hull, "Заводной ключ", V(0,.35f,-.265f));
            var m = new Sculpt();
            int dye = id == 0 ? 0xFFBD27 : 0x29DFC3;
            int edge = id == 0 ? 0xF0871B : 0x24A595;
            m.Oval(Rubber,V(0,.093f,0),V(.51f,.176f,.87f));
            m.Oval(dye,V(0,.193f,0),V(.56f,.31f,.90f),default,24);
            m.Oval(dye,V(0,.388f,.246f),V(.35f,.38f,.34f),V(-11,0,0),22);
            m.Oval(0xFD6721,V(0,.345f,.418f),V(.245f,.097f,.215f),V(-9,0,0));
            m.Oval(Ink,V(0,.335f,.457f),V(.193f,.009f,.171f),V(-9,0,0));
            m.Oval(0xFE8315,V(0,.316f,.424f),V(.209f,.054f,.183f),V(-6,0,0));
            m.Oval(dye,V(0,.559f,.187f),V(.073f,.15f,.083f),V(-56,0,0));
            for (int j = -1; j <= 1; j += 2)
            {
                m.Oval(Bone,V(.109f*j,.441f,.349f),V(.103f,.116f,.081f));
                m.Oval(Ink,V(.123f*j,.442f,.377f),V(.067f,.077f,.052f));
                m.Oval(Mint,V(.132f*j,.461f,.397f),V(.019f,.019f,.017f),default,8);
                m.Oval(edge,V(.238f*j,.221f,0),V(.118f,.163f,.384f),V(14,0,0));
                for (int k = 0; k < 3; k++)
                    m.Oval(dye,V(.291f*j,.253f-.035f*k,-.05f+.03f*k),V(.018f,.038f,.245f),V(11,0,0),10);
            }
            m.Box(Hide,V(0,.367f,-.09f),V(.395f,.21f,.197f),.027f);
            for (int j = -1; j <= 1; j += 2)
            {
                m.Box(Brass,V(.119f*j,.367f,-.09f),V(.034f,.215f,.202f),.005f);
                m.Rod(Leather,V(.061f*j,.476f,-.088f),V(.061f*j,.525f,-.088f),.01f);
            }
            m.Rod(Leather,V(-.061f,.525f,-.088f),V(.061f,.525f,-.088f),.012f);
            m.Box(id == 0 ? Badge : Mint,V(0,.374f,-.196f),V(.115f,.084f,.018f));
            m.Bake(this,hull);
            var spring = new Sculpt();
            spring.Rod(Brass,Vector3.down*.087f,Vector3.up*.121f,.015f);
            for (int j = -1; j <= 1; j += 2)
                spring.Ring(Brass,V(j*.049f,.141f,0),Vector3.forward,.052f,.012f,18,6);
            spring.Bake(this,key);
            return new Boat { hull = hull, key = key };
        }

        void AnimateDuck(float dt, ShiftState state, int id)
        {
            var boat = boats[id];
            var bag = state.bags[id];
            boat.hull.gameObject.SetActive(bag.owner != -2);
            if (bag.owner == -2) return;
            Vector3 at = bag.pos;
            Vector3 move = at - boat.last;
            bool sailing = (state.sailing & 1 << id) != 0;
            float t = time * (sailing ? 7 : 3.2f) + id;
            at.y = Max(.015f, Station.TideHeight(state.tide)) + .014f * Sin(t);
            float a = boat.hull.eulerAngles.y;
            if (!boat.placed) a = 183;
            else if (sailing && move.sqrMagnitude > .0001f) a = Atan2(move.x,move.z) * Rad2Deg;
            var target = Quaternion.Euler(3*Cos(t), a, 3.8f * Sin(t));
            float blend = boat.placed ? 1-Exp(-23*dt) : 1;
            boat.hull.SetPositionAndRotation(Vector3.Lerp(boat.hull.position,at,blend),
                Quaternion.Slerp(boat.hull.rotation,target,blend));
            boat.key.localRotation = Quaternion.Euler(0,time*(sailing ? 317 : 27),0);
            boat.placed = true;
            boat.last = bag.pos;
        }
    }
}
