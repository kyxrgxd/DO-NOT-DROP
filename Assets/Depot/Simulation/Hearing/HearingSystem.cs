using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;

namespace Depot.Hearing
{
    internal enum SoundKind : byte { Step, LoadedStep, Run, Horn, Voice, Bag }

    // At most movement or horn plus speech per worker, and six ringing bags
    // (in the depot, only one bag and up to two simultaneous signals).
    [InternalBufferCapacity(14)]
    internal struct SoundEvent : IBufferElementData
    {
        public float2 position;
        public int hops;
        public SoundKind kind;
        public float level;
    }

    internal struct Listener : IComponentData
    {
        public float2 position, target;
        public float score;
    }

    // A single synchronous reduction. Scheduling parallel jobs for 14 sounds
    // would delay the decision until after this step's movement and attacks.
    [DisableAutoCreation, BurstCompile]
    internal partial struct HearingSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.EntityManager.AddComponent<Listener>(state.SystemHandle);
            state.EntityManager.AddComponent<SoundEvent>(state.SystemHandle);
        }

        [BurstCompile(FloatMode = FloatMode.Strict)]
        public void OnUpdate(ref SystemState state)
        {
            var manager = state.EntityManager;
            var ear = manager.GetComponentData<Listener>(state.SystemHandle);
            var sounds = manager.GetBuffer<SoundEvent>(state.SystemHandle, true);
            for (int i = 0; i < sounds.Length; i++)
            {
                var sound = sounds[i];
                float radius = sound.kind switch
                {
                    SoundKind.Step => 1.25f,
                    SoundKind.LoadedStep => 2.25f,
                    SoundKind.Run => 18,
                    SoundKind.Horn => 38,
                    SoundKind.Voice => 5 + 17 * sound.level,
                    SoundKind.Bag => 26,
                    _ => 0
                };
                float score = radius - math.distance(ear.position, sound.position) - math.max(0, sound.hops - 1) * 3;
                // Equal scores retain the earlier event in stable worker and bag order.
                if (score <= ear.score) continue;
                ear.score = score;
                ear.target = sound.position;
            }
            manager.SetComponentData(state.SystemHandle, ear);
        }
    }
}
