using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using static Depot.ShiftState;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Depot.Hearing
{
    // Main-thread bridge used only by the authority. Shifts share one small
    // scratch world. Pursuit, retreat and previous goals stay in each Visitors.
    internal static class HearingWorld
    {
        static World world;
        static SystemHandle system;

        static void EnsureWorld()
        {
            if (world != null && world.IsCreated) return;
            Shutdown();
            world = new World("Depot / Hearing");
            Application.quitting += Shutdown;
#if UNITY_EDITOR
            AssemblyReloadEvents.beforeAssemblyReload += Shutdown;
            EditorApplication.quitting += Shutdown;
#endif
            system = world.CreateSystem<HearingSystem>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Shutdown()
        {
            Application.quitting -= Shutdown;
#if UNITY_EDITOR
            AssemblyReloadEvents.beforeAssemblyReload -= Shutdown;
            EditorApplication.quitting -= Shutdown;
#endif
            if (world != null && world.IsCreated) world.Dispose();
            world = null;
            system = default;
        }

        public static bool Listen(ShiftState state, StationMap map, Vector3 position, int ringingRooms, out Vector3 goal)
        {
            EnsureWorld();
            var manager = world.EntityManager;
            var sounds = manager.GetBuffer<SoundEvent>(system);
            sounds.Clear();
            int origin = Room(position);
            for (int room = 1; ringingRooms != 0 && room < state.doors.Length; ++room)
                if ((ringingRooms & 1 << room) != 0)
                    Add(sounds, Center(room), map.Hops(origin, room), SoundKind.Horn);
            foreach (var p in state.crew)
            {
                if (!p.active || p.down > 0) continue;
                int room = Room(p.pos);
                if (room == 0) continue;
                int hops = map.Hops(origin, room);
                if (p.honk > 0) Add(sounds, p.pos, hops, SoundKind.Horn);
                else if (p.noise > 0)
                    Add(sounds, p.pos, hops, p.noise >= .8f ? SoundKind.Run :
                        p.carrying >= 0 ? SoundKind.LoadedStep : SoundKind.Step);
                if (p.voice > 0) Add(sounds, p.pos, hops, SoundKind.Voice, p.voice);
            }
            foreach (var bag in state.bags)
            {
                if (bag.ring <= 0) continue;
                int room = Room(bag.pos);
                if (room != 0) Add(sounds, bag.pos, map.Hops(origin, room), SoundKind.Bag);
            }
            goal = default;
            if (sounds.Length == 0) return false;
            manager.SetComponentData(system, new Listener { position = new float2(position.x, position.z) });
            system.Update(world.Unmanaged);
            var result = manager.GetComponentData<Listener>(system);
            goal = new Vector3(result.target.x, 0, result.target.y);
            return result.score > 0;
        }

        static void Add(DynamicBuffer<SoundEvent> sounds, Vector3 source, int hops, SoundKind kind, float level = 1)
        {
            sounds.Add(new SoundEvent
            {
                position = new float2(source.x, source.z),
                hops = hops,
                kind = kind,
                level = level
            });
        }
    }
}
