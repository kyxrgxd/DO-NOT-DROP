using UnityEngine;

namespace Depot
{
    // One observer, one field notebook. The network snapshot never grants discoveries.
    internal sealed class FieldNotes
    {
        const string Key = "Depot.Seen.v2";
        readonly bool save;
        StationMap sight;
        float[] exposure;
        int encounters;
        public int Records { get; private set; }
        public int Published { get; private set; }
        public int Rooms { get; private set; }
        public int Exits { get; private set; }
        public int Count
        {
            get
            {
                int count = 0;
                for (int i = 0; i < PassengerRules.Count; ++i) if (Listed(i)) ++count;
                return count;
            }
        }

        public FieldNotes(bool persistent)
        {
            save = persistent;
            if (persistent) Records = PlayerPrefs.GetInt(Key, 0) & ((1 << PassengerRules.Count) - 1);
        }

        public void Start(ShiftState state)
        {
            Rooms = Exits = Published = encounters = 0;
            exposure = new float[state.monsters.Length];
            sight = new StationMap(new int[state.doors.Length], new System.Random(state.seed), state.contract);
        }

        public int Hops(int from, int to) => sight.Hops(from, to);
        public bool Visited(int room) => (Rooms & 1 << room) != 0;
        public bool Listed(int id) => (Records & 1 << id) != 0;

        public void Visit(ShiftState state, int room)
        {
            if (Visited(room)) return;
            Rooms |= 1 << room;
            int open = state.doors[room];
            if ((open & 1) != 0) Exits |= 1 << (room + 4);
            if ((open & 2) != 0) Exits |= 1 << (room + 1);
            if ((open & 4) != 0) Exits |= 1 << (room - 4);
            if ((open & 8) != 0) Exits |= 1 << (room - 1);
            Exits &= ~Rooms;
        }

        public void Observe(ShiftState state, Worker me, Camera eye, float dt)
        {
            if (me.down > 0 || state.phase != Phase.Playing) return;
            Visit(state, ShiftState.Room(me.pos));
            for (int i = 0; i < state.monsters.Length; i++)
            {
                int id = PassengerRules.Identity(state.contract, i);
                if (((Records | encounters) & 1 << id) != 0) continue;
                var at = state.monsters[i].pos;
                var pt = eye.WorldToViewportPoint(at + Vector3.up * PassengerRules.Height(id));
                bool seen = pt.z > 0 && pt.z < (me.lamp ? 12f : 7f) && pt.x > .025f && pt.x < .975f &&
                          pt.y > .025f && pt.y < .975f && sight.Clear(me.pos, at);
                exposure[i] = seen ? exposure[i] + dt : 0;
                if (exposure[i] >= .12f) encounters |= 1 << id;
            }
        }

        public void Close(Phase end)
        {
            if (end == Phase.Playing) return;
            Published = encounters & ~Records;
            Records |= Published;
            if (save && Published != 0)
            {
                PlayerPrefs.SetInt(Key, Records);
                PlayerPrefs.Save();
            }
        }
    }
}
