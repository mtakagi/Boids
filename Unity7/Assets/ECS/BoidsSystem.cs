using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace EcsBoids
{
    public partial struct BoidsSystem : ISystem
    {
        private NativeArray<float3> currentPositions;
        private NativeArray<float3> nextPositions;
        private NativeArray<float3> currentVelocities;
        private NativeArray<float3> nextVelocities;

        void ISystem.OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<CubeComponent>();
            state.RequireForUpdate<BoidsComponent>();
        }

        void ISystem.OnUpdate(ref SystemState state)
        {
            var boids = SystemAPI.GetSingleton<BoidsComponent>();

            if (!currentPositions.IsCreated)
            {
                var query = SystemAPI.QueryBuilder().WithAll<CubeComponent, LocalTransform>().Build();
                var transforms = query.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                var random = new Random(12345u);

                currentPositions = new NativeArray<float3>(transforms.Length, Allocator.Persistent);
                nextPositions = new NativeArray<float3>(transforms.Length, Allocator.Persistent);
                currentVelocities = new NativeArray<float3>(transforms.Length, Allocator.Persistent);
                nextVelocities = new NativeArray<float3>(transforms.Length, Allocator.Persistent);

                for (var i = 0; i < transforms.Length; i++)
                {
                    currentPositions[i] = transforms[i].Position;
                    currentVelocities[i] = random.NextFloat3Direction() * boids.MinSpeed;
                }
            }

            new CubeJob
            {
                DeltaTime = SystemAPI.Time.DeltaTime,
                Boids = boids,
                Positions = currentPositions,
                NextPositions = nextPositions,
                Velocities = currentVelocities,
                NextVelocities = nextVelocities
            }.ScheduleParallel();

            state.EntityManager.CompleteAllTrackedJobs();

            (currentPositions, nextPositions) = (nextPositions, currentPositions);
            (currentVelocities, nextVelocities) = (nextVelocities, currentVelocities);
        }

        void ISystem.OnDestroy(ref SystemState state)
        {
            if (currentPositions.IsCreated)
            {
                currentPositions.Dispose();
            }

            if (nextPositions.IsCreated)
            {
                nextPositions.Dispose();
            }

            if (currentVelocities.IsCreated)
            {
                currentVelocities.Dispose();
            }

            if (nextVelocities.IsCreated)
            {
                nextVelocities.Dispose();
            }
        }
    }
}
