using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Jobs;

namespace JobBoids
{
    public class Boids : MonoBehaviour
    {
        [SerializeField] private int count = 1000;
        [SerializeField] private float space = 2.0f;
        [SerializeField] private GameObject cubePrefab;
        [SerializeField] private float separationDistance = 3f;
        [SerializeField] private float alignmentDistance = 10f;
        [SerializeField] private float cohesionDistance = 10f;
        [SerializeField] private float separationCoefficient = 15f;
        [SerializeField] private float alignmentCoefficient = 2f;
        [SerializeField] private float cohesionCoefficient = 0.8f;
        [SerializeField] private float wallAvoidanceCoefficient = 250f;
        [SerializeField] private float spaceScale = 50f;
        [SerializeField] private float maxSpeed = 20f;
        [SerializeField] private float minSpeed = 5f;

        private TransformAccessArray Positions { get; set; }

        private NativeArray<float3> currentPositions;
        private NativeArray<float3> nextPositions;
        private NativeArray<float3> currentVelocities;
        private NativeArray<float3> nextVelocities;

        private GameObject[] cubes;

        private async Awaitable Start()
        {
            var positions = new Vector3[count];
            var rotations = new[] { Quaternion.identity };

            UnityEngine.Random.InitState(12345);

            currentPositions = new NativeArray<float3>(count, Allocator.Persistent);
            nextPositions = new NativeArray<float3>(count, Allocator.Persistent);
            currentVelocities = new NativeArray<float3>(count, Allocator.Persistent);
            nextVelocities = new NativeArray<float3>(count, Allocator.Persistent);

            for (var i = 0; i < count; i++)
            {
                var x = i % 10;
                var y = i / 10 % 10;
                var z = i / 100;
                var position = new Vector3(x, y, z) * space;

                positions[i] = position;
                currentPositions[i] = position;
                currentVelocities[i] = UnityEngine.Random.onUnitSphere * minSpeed;
            }

            cubes = await InstantiateAsync(cubePrefab, count, positions, rotations);

            var transforms = new Transform[count];

            for (var i = 0; i < count; i++)
            {
                var cube = cubes[i];
                transforms[i] = cube.transform;
            }

            Positions = new TransformAccessArray(transforms);
        }

        private void Update()
        {
            if (!Positions.isCreated)
            {
                return;
            }

            var job = new CubeJob(
                deltaTime: Time.deltaTime,
                positions: currentPositions,
                nextPositions: nextPositions,
                velocities: currentVelocities,
                nextVelocities: nextVelocities,
                separationDistance: separationDistance,
                alignmentDistance: alignmentDistance,
                cohesionDistance: cohesionDistance,
                separationCoefficient: separationCoefficient,
                alignmentCoefficient: alignmentCoefficient,
                cohesionCoefficient: cohesionCoefficient,
                wallAvoidanceCoefficient: wallAvoidanceCoefficient,
                spaceScale: spaceScale,
                maxSpeed: maxSpeed,
                minSpeed: minSpeed);

            job.Schedule(Positions).Complete();

            (currentPositions, nextPositions) = (nextPositions, currentPositions);
            (currentVelocities, nextVelocities) = (nextVelocities, currentVelocities);
        }

        private void OnDestroy()
        {
            if (Positions.isCreated)
            {
                Positions.Dispose();
            }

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

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one * spaceScale * 2);
        }
#endif
    }
}
