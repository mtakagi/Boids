using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace EcsBoids
{
    public partial struct CubeSpawnSystem : ISystem
    {
        void ISystem.OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<BoidsComponent>();
        }

        void ISystem.OnUpdate(ref SystemState state)
        {
            var boids = SystemAPI.GetSingleton<BoidsComponent>();

            var entities = state.EntityManager.Instantiate(boids.Cube, boids.Count, Allocator.Temp);
            state.EntityManager.AddComponent<CubeComponent>(entities);

            for (var i = 0; i < boids.Count; ++i)
            {
                var entity = entities[i];
                var x = i % 10;
                var y = i / 10 % 10;
                var z = i / 100;
                var position = new float3(x, y, z) * boids.Space;

                var transform = SystemAPI.GetComponentRW<LocalTransform>(entity);
                transform.ValueRW = LocalTransform.FromPosition(position);
            }

            state.Enabled = false;
        }

        void ISystem.OnDestroy(ref SystemState state)
        {
        }
    }
}
