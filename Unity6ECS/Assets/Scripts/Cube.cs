using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Jobs;

[BurstCompile]
internal struct CubeJob : IJobParallelForTransform
{
    private const float Epsilon = 1e-6f;

    private float SeparationDistance { get; }
    private float AlignmentDistance { get; }
    private float CohesionDistance { get; }
    private float SeparationCoefficient { get; }
    private float AlignmentCoefficient { get; }
    private float CohesionCoefficient { get; }
    private float WallAvoidanceCoefficient { get; }
    private float SpaceScale { get; }
    private float MaxSpeed { get; }
    private float MinSpeed { get; }

    [ReadOnly] private readonly float deltaTime;
    [ReadOnly] private NativeArray<Vector3> positions;
    [WriteOnly] private NativeArray<Vector3> nextPositions;
    [ReadOnly] private NativeArray<Vector3> velocities;
    [WriteOnly] private NativeArray<Vector3> nextVelocities;

    public CubeJob(
        float deltaTime,
        NativeArray<Vector3> positions,
        NativeArray<Vector3> nextPositions,
        NativeArray<Vector3> velocities,
        NativeArray<Vector3> nextVelocities,
        float separationDistance,
        float alignmentDistance,
        float cohesionDistance,
        float separationCoefficient,
        float alignmentCoefficient,
        float cohesionCoefficient,
        float wallAvoidanceCoefficient,
        float spaceScale,
        float maxSpeed,
        float minSpeed
    )
    {
        this.deltaTime = deltaTime;
        this.positions = positions;
        this.nextPositions = nextPositions;
        this.velocities = velocities;
        this.nextVelocities = nextVelocities;
        SeparationDistance = separationDistance;
        AlignmentDistance = alignmentDistance;
        CohesionDistance = cohesionDistance;
        SeparationCoefficient = separationCoefficient;
        AlignmentCoefficient = alignmentCoefficient;
        CohesionCoefficient = cohesionCoefficient;
        WallAvoidanceCoefficient = wallAvoidanceCoefficient;
        SpaceScale = spaceScale;
        MaxSpeed = maxSpeed;
        MinSpeed = minSpeed;
    }

    void IJobParallelForTransform.Execute(int index, TransformAccess transform)
    {
        var position = positions[index];
        var separationSum = Vector3.zero;
        var alignmentSum = Vector3.zero;
        var cohesionSum = Vector3.zero;
        var separationCount = 0;
        var alignmentCount = 0;
        var cohesionCount = 0;
        var acceleration = Vector3.zero;

        for (var i = 0; i < positions.Length; i++)
        {
            if (index == i)
            {
                continue;
            }

            var cubePosition = positions[i];
            var diff = position - cubePosition;
            var sqrLength = diff.sqrMagnitude;
            var length = Mathf.Sqrt(sqrLength);

            if (length < SeparationDistance && sqrLength > Epsilon)
            {
                separationSum += diff / sqrLength;
                separationCount++;
            }

            if (length < AlignmentDistance)
            {
                alignmentSum += velocities[i];
                alignmentCount++;
            }

            if (length < CohesionDistance)
            {
                cohesionSum += cubePosition;
                cohesionCount++;
            }
        }

        if (separationCount > 0)
        {
            acceleration += separationSum * SeparationCoefficient;
        }

        if (alignmentCount > 0)
        {
            var meanVelocity = alignmentSum / alignmentCount;
            acceleration += (meanVelocity - velocities[index]) * AlignmentCoefficient;
        }

        if (cohesionCount > 0)
        {
            var meanPos = cohesionSum / cohesionCount;
            var toward = meanPos - position;
            acceleration += toward * CohesionCoefficient;
        }

        var avoidance = Vector3.zero;
        avoidance.x = (position.x < -SpaceScale) ? avoidance.x + 1.0f : avoidance.x;
        avoidance.x = (position.x > SpaceScale) ? avoidance.x - 1.0f : avoidance.x;
        avoidance.y = (position.y < -SpaceScale) ? avoidance.y + 1.0f : avoidance.y;
        avoidance.y = (position.y > SpaceScale) ? avoidance.y - 1.0f : avoidance.y;
        avoidance.z = (position.z < -SpaceScale) ? avoidance.z + 1.0f : avoidance.z;
        avoidance.z = (position.z > SpaceScale) ? avoidance.z - 1.0f : avoidance.z;

        acceleration += avoidance * WallAvoidanceCoefficient;

        var velocity = velocities[index];

        velocity += acceleration * deltaTime;
        velocity = ClampSpeed(velocity, MaxSpeed, MinSpeed);
        nextVelocities[index] = velocity;

        var nextPosition = position + velocity * deltaTime;
        transform.position = nextPosition;
        nextPositions[index] = nextPosition;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector3 ClampSpeed(Vector3 velocity, float maxSpeed, float minSpeed)
    {
        var speed = velocity.magnitude;

        if (speed > maxSpeed)
        {
            velocity *= maxSpeed / speed;
        }
        else if (speed < minSpeed && speed > Epsilon)
        {
            velocity *= minSpeed / speed;
        }

        return velocity;
    }
}
