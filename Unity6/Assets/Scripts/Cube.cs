using UnityEngine;

public class Cube : MonoBehaviour
{
    public Boids Boids { private get; set; }
    public float SeparationDistance { private get; set; }
    public float AlignmentDistance { private get; set; }
    public float CohesionDistance { private get; set; }
    public float SeparationCoefficient { private get; set; }
    public float AlignmentCoefficient { private get; set; }
    public float CohesionCoefficient { private get; set; }
    public float WallAvoidanceCoefficient { private get; set; }
    public float SpaceScale { private get; set; }
    public float MaxSpeed { private get; set; }
    private Vector3 Position => _transform.position;
    private Vector3 Velocity { get; set; }

    private Transform _transform;

    private void Start()
    {
        _transform = transform;
    }

    private void Update()
    {
        var separationSum = Vector3.zero;
        var alignmentSum = Vector3.zero;
        var cohesionSum = Vector3.zero;
        var separationCount = 0;
        var alignmentCount = 0;
        var cohesionCount = 0;
        var acceleration = Vector3.zero;

        foreach (var cube in Boids.Cubes)
        {
            if (cube == this)
            {
                continue;
            }

            var diff = Position - cube.Position;
            var length = diff.magnitude;

            if (length < SeparationDistance)
            {
                separationSum += diff;
                separationCount++;
            }

            if (length < AlignmentDistance)
            {
                alignmentSum += cube.Velocity;
                alignmentCount++;
            }

            if (length < CohesionDistance)
            {
                cohesionSum += cube.Position;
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
            var meanPos =  cohesionSum / cohesionCount;
            var toward = meanPos - Position;
            acceleration += toward * CohesionCoefficient;
        }

        var avoidance = Vector3.zero;
        avoidance.x = (Position.x < -SpaceScale) ? avoidance.x + 1.0f : avoidance.x;
        avoidance.x = (Position.x > SpaceScale) ? avoidance.x - 1.0f : avoidance.x;
        avoidance.y = (Position.y < -SpaceScale) ? avoidance.y + 1.0f : avoidance.y;
        avoidance.y = (Position.y > SpaceScale) ? avoidance.y - 1.0f : avoidance.y;
        avoidance.z = (Position.z < -SpaceScale) ? avoidance.z + 1.0f : avoidance.z;
        avoidance.z = (Position.z > SpaceScale) ? avoidance.z - 1.0f : avoidance.z;

        acceleration += avoidance * WallAvoidanceCoefficient;

        Velocity += acceleration * Time.deltaTime;

        Velocity = Vector3.ClampMagnitude(Velocity, MaxSpeed);

        _transform.position += Velocity * Time.deltaTime;
    }
}
