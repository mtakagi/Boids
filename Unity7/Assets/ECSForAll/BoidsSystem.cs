using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace EcsForAllBoids
{
    public partial struct BoidsSystem : ISystem
    {
        private NativeArray<float3> currentPositions;
        private NativeArray<float3> nextPositions;
        private NativeArray<float3> currentVelocities;
        private NativeArray<float3> nextVelocities;

        void ISystem.OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BoidsComponent>();
            state.RequireForUpdate<CubeComponent>();
        }

        void ISystem.OnUpdate(ref SystemState state)
        {
            var boids = SystemAPI.GetSingleton<BoidsComponent>();

            if (!currentPositions.IsCreated)
            {
                var query = new EntityQueryBuilder(Allocator.Temp).WithAll<CubeComponent, TransformRef>().Build(ref state);
                var count = query.CalculateEntityCount();
                var random = new Random(12345u);
                var i = 0;

                currentPositions = new NativeArray<float3>(count, Allocator.Persistent);
                nextPositions = new NativeArray<float3>(count, Allocator.Persistent);
                currentVelocities = new NativeArray<float3>(count, Allocator.Persistent);
                nextVelocities = new NativeArray<float3>(count, Allocator.Persistent);

                foreach (var transform in SystemAPI.Query<TransformRef>().WithAll<CubeComponent>())
                {
                    currentPositions[i] = transform.LocalPosition;
                    currentVelocities[i] = random.NextFloat3Direction() * boids.MinSpeed;
                    i++;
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
