using Unity.Collections;
using UnityEngine;
using UnityEngine.Jobs;
using Random = UnityEngine.Random;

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

    private Transform[] transforms;
    private Vector3[] currentPositions;
    private Vector3[] currentVelocities;
    private Vector3[] nextVelocities;

    private GameObject[] cubes;

    private async Awaitable Start()
    {
        var positions = new Vector3[count];
        var rotations = new[] { Quaternion.identity };

        Random.InitState(12345);

        currentPositions = new Vector3[count];
        currentVelocities = new Vector3[count];
        nextVelocities = new Vector3[count];

        for (var i = 0; i < count; i++)
        {
            var x = i % 10;
            var y = i / 10 % 10;
            var z = i / 100;
            var position = new Vector3(x, y, z) * space;

            positions[i] = position;
            currentPositions[i] = position;
            currentVelocities[i] = Random.onUnitSphere * minSpeed;
            nextVelocities[i] = currentVelocities[i];
        }

        cubes = await InstantiateAsync(cubePrefab, count, positions, rotations);

        transforms = new Transform[count];

        for (var i = 0; i < count; i++)
        {
            var cube = cubes[i];
            transforms[i] = cube.transform;
        }

        Positions = new TransformAccessArray(transforms);
    }

    private void Update()
    {
        if (transforms == null)
        {
            return;
        }

        var posArray  = new NativeArray<Vector3>(currentPositions,  Allocator.TempJob);
        var velArray  = new NativeArray<Vector3>(currentVelocities, Allocator.TempJob);
        var nextArray = new NativeArray<Vector3>(count, Allocator.TempJob);

        var job = new CubeJob(
            deltaTime: Time.deltaTime,
            positions: posArray,
            velocities: velArray,
            nextVelocities: nextArray,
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

        nextArray.CopyTo(nextVelocities);

        posArray.Dispose();
        velArray.Dispose();
        nextArray.Dispose();

        (currentVelocities, nextVelocities) = (nextVelocities, currentVelocities);

        for (var i = 0; i < transforms.Length; i++)
        {
            currentPositions[i] = transforms[i].position;
        }
    }

    private void OnDestroy()
    {
        if (Positions.isCreated)
        {
            Positions.Dispose();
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
