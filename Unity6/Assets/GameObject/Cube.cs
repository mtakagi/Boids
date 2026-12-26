using System.Runtime.CompilerServices;
using UnityEngine;

namespace GameObjectBoids
{
    public class Cube : MonoBehaviour
    {
        private const float Epsilon = 1e-6f;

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
        public float MinSpeed { private get; set; }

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
                acceleration += (meanVelocity - velocities[Index]) * AlignmentCoefficient;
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
            velocity = ClampSpeed(velocity, MaxSpeed, MinSpeed);
            Boids.NextVelocities[Index] = velocity;
            Position += velocity * Time.deltaTime;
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
}
