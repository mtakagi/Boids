using UnityEngine;

public class Cube : MonoBehaviour
{
    public Boids Boids { private get; set; }
    public int Index { get; set; }
    public float SeparationDistance { private get; set; }
    public float AlignmentDistance { private get; set; }
    public float CohesionDistance { private get; set; }
    public float SeparationCoefficient { private get; set; }
    public float AlignmentCoefficient { private get; set; }
    public float CohesionCoefficient { private get; set; }
    public float WallAvoidanceCoefficient { private get; set; }
    public float SpaceScale { private get; set; }
    public float MaxSpeed { private get; set; }

    private Vector3 Position
    {
        get => transformCache.position;
        set => transformCache.position = value;
    }

    private Transform transformCache;

    private void Start()
    {
        transformCache = transform;
    }

    private void Update()
    {
        if (ReferenceEquals(Boids, null))
        {
            return;
        }

        var positions = Boids.CurrentPositions;
        var velocities = Boids.CurrentVelocities;
        var position = positions[Index];
        var separationSum = Vector3.zero;
        var alignmentSum = Vector3.zero;
        var cohesionSum = Vector3.zero;
        var separationCount = 0;
        var alignmentCount = 0;
        var cohesionCount = 0;
        var acceleration = Vector3.zero;

        for (var i = 0; i < positions.Length; i++)
        {
            if (Index == i)
            {
                continue;
            }

            var cubePosition = positions[i];
            var diff = position - cubePosition;
            var length = diff.magnitude;

            if (length < SeparationDistance)
            {
                separationSum += diff;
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
            var meanSeparation = separationSum / separationCount;
            acceleration += meanSeparation * SeparationCoefficient;
        }

        if (alignmentCount > 0)
        {
            var meanVelocity = alignmentSum / alignmentCount;
            acceleration += meanVelocity * AlignmentCoefficient;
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

        var velocity = velocities[Index];

        velocity += acceleration * Time.deltaTime;
        velocity = Vector3.ClampMagnitude(velocity, MaxSpeed);
        Boids.NextVelocities[Index] = velocity;
        Position += velocity * Time.deltaTime;
    }
}
