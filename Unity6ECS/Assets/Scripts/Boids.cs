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
    private Vector3[] nextPositions;
    private Vector3[] currentVelocities;
    private Vector3[] nextVelocities;

    private NativeArray<Vector3> currentPositionArray;
    private NativeArray<Vector3> nextPositionArray;
    private NativeArray<Vector3> currentVelocitiesArray;
    private NativeArray<Vector3> nextVelocitiesArray;

    private GameObject[] cubes;

    private async Awaitable Start()
    {
        var positions = new Vector3[count];
        var rotations = new[] { Quaternion.identity };

        Random.InitState(12345);

        currentPositions = new Vector3[count];
        nextPositions = new Vector3[count];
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
            nextPositions[i] = currentPositions[i];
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

        currentPositionArray = new NativeArray<Vector3>(currentPositions, Allocator.Persistent);
        nextPositionArray = new NativeArray<Vector3>(nextPositions, Allocator.Persistent);
        currentVelocitiesArray = new NativeArray<Vector3>(currentVelocities, Allocator.Persistent);
        nextVelocitiesArray = new NativeArray<Vector3>(nextVelocities, Allocator.Persistent);
    }

    private void Update()
    {
        if (transforms == null)
        {
            return;
        }

        var job = new CubeJob(
            deltaTime: Time.deltaTime,
            positions: currentPositionArray,
            nextPositions: nextPositionArray,
            velocities: currentVelocitiesArray,
            nextVelocities: nextVelocitiesArray,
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

        (currentPositionArray, nextPositionArray) = (nextPositionArray, currentPositionArray);
        (currentVelocitiesArray, nextVelocitiesArray) = (nextVelocitiesArray, currentVelocitiesArray);
    }

    private void OnDestroy()
    {
        if (Positions.isCreated)
        {
            Positions.Dispose();
        }

        if (currentPositionArray.IsCreated)
        {
            currentPositionArray.Dispose();
        }

        if (nextPositionArray.IsCreated)
        {
            nextPositionArray.Dispose();
        }

        if (currentVelocitiesArray.IsCreated)
        {
            currentVelocitiesArray.Dispose();
        }

        if (nextVelocitiesArray.IsCreated)
        {
            nextVelocitiesArray.Dispose();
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
