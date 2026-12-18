using System;
using UnityEngine;

namespace Depot
{
    // Data shared by simulation, LAN snapshots, HUD and scene.
    public enum Phase { Playing, Won, Lost }
    public enum Contract { Baggage, Call, Living, Return, Harbour, Cinema }

    [Serializable]
    public class ShiftState
    {
        public const int Width = 4;
        public const float Size = 10f;
        public const int BagCount = 6;
        public const int LivingBag = 4;
        public const int GlassBag = 1;
        public int cracked, caught;
        public Vector3 impact;
        public int caller = -1;
        public int credited;
        public float lastCall;
        public int leftBehind;
        public bool Boarded(int id) => phase == Phase.Won && (leftBehind & (1 << id)) == 0;
        public static bool OnPlatform(Worker p) => p.active && p.down <= 0 && Room(p.pos) == 0;
        public int Load => contract == Contract.Baggage ? credited : delivered;
        public int seed;
        public Contract contract;
        public bool express;
        public int signals; // 1 = hall 03, 2 = hall 12
        public int junction;
        public bool returning, homebound;
        public int chimes;
        public float nextChime;
        public float tide; // positive until the surge, negative for its remaining duration
        public int sailing;
        public int[] destinations;
        public int sluice;
        public bool sluiceOpen;
        public float exposure;
        public bool projecting;
        public int[] screens;
        public float[] development;
        public int receiverRoom, code;
        public bool answered, connected;
        public int digits, entered;
        public float alarm, temper, calming;
        public int lastCarrier = -1;
        public Vector3 livingOrigin;
        public int bursts;
        public int[] doors = new int[16]; // OPEN sides: +Z 1, +X 2, -Z 4, -X 8.
        public float intro;
        public Worker[] crew = new Worker[4];
        public Bag[] bags;
        public Visitor[] monsters;
        public int delivered, target;
        public float seconds, elapsed;
        public Phase phase;
        public string result;
        public bool ReadyToLeave => Load >= target &&
            (contract != Contract.Call || connected) &&
            (contract != Contract.Living || bags[LivingBag].owner == -2);
        public static Vector3 Center(int room) => new Vector3((room % Width) * Size, 0, (room / Width) * Size);
        public static int Room(Vector3 pos) => Mathf.Clamp(Mathf.FloorToInt(pos.x / Size + .5f), 0, Width - 1) +
            Width * Mathf.Clamp(Mathf.FloorToInt(pos.z / Size + .5f), 0, Width - 1);
        public static Vector3 Desk => new Vector3(0, 0, -2.8f);
    }

    [Serializable]
    public class Worker
    {
        public bool active, lamp = true, catching, knowsCode;
        internal bool moving; // host only: the diver follows displacement, never a stationary horn
        public Vector3 pos; // feet
        public float yaw, pitch; // degrees, Unity euler x = pitch, y = yaw
        public int carrying = -1; // index
        public float stamina = 1, noise, hurt, honk, down;
        public float voice;
        public int hp = 3;
        public string prompt, notice;
        public float noticeTime;
    }
    [Serializable]
    public class Bag
    {
        public bool cracked;
        public Vector3 pos; // bottom centre
        public int owner = -1; // -2 delivered, -1 free
        public float ring; // remaining seconds of racket
    }
    [Serializable]
    public class Visitor
    {
        public Vector3 pos;
        public float yaw;
        public bool hunting;
    }
    [Serializable]
    public struct Intent
    {
        public float strafe, forward, yaw, pitch, voice;
        public bool run, soothe, catchHeld; // held
        public bool use, drop, flash, honk; // single presses
        public int digit; // 1..4 on a single press, otherwise 0
    }
}
