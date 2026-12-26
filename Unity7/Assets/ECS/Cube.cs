using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace EcsBoids
{
    [BurstCompile]
    [WithAll(typeof(CubeComponent))]
    public partial struct CubeJob : IJobEntity
    {
        private const float Epsilon = 1e-6f;

        public float DeltaTime { private get; set; }
        public BoidsComponent Boids { private get; set; }
        [ReadOnly] public NativeArray<float3> Positions;
        [WriteOnly] public NativeArray<float3> NextPositions;
        [ReadOnly] public NativeArray<float3> Velocities;
        [WriteOnly] public NativeArray<float3> NextVelocities;

        private void Execute([EntityIndexInQuery] int index, ref LocalTransform transform)
        {
            var position = Positions[index];
            var separationSum = float3.zero;
            var alignmentSum = float3.zero;
            var cohesionSum = float3.zero;
            var separationCount = 0;
            var alignmentCount = 0;
            var cohesionCount = 0;
            var acceleration = float3.zero;

            for (var i = 0; i < Positions.Length; i++)
            {
                if (index == i)
                {
                    continue;
                }

                var cubePosition = Positions[i];
                var diff = position - cubePosition;
                var sqrLength = math.lengthsq(diff);
                var length = math.sqrt(sqrLength);

                if (length < Boids.SeparationDistance && sqrLength > Epsilon)
                {
                    separationSum += diff / sqrLength;
                    separationCount++;
                }

                if (length < Boids.AlignmentDistance)
                {
                    alignmentSum += Velocities[i];
                    alignmentCount++;
                }

                if (length < Boids.CohesionDistance)
                {
                    cohesionSum += cubePosition;
                    cohesionCount++;
                }
            }

            if (separationCount > 0)
            {
                acceleration += separationSum * Boids.SeparationCoefficient;
            }

            if (alignmentCount > 0)
            {
                var meanVelocity = alignmentSum / alignmentCount;
                acceleration += (meanVelocity - Velocities[index]) * Boids.AlignmentCoefficient;
            }

            if (cohesionCount > 0)
            {
                var meanPos = cohesionSum / cohesionCount;
                var toward = meanPos - position;
                acceleration += toward * Boids.CohesionCoefficient;
            }

            var avoidance = float3.zero;
            avoidance.x = (position.x < -Boids.SpaceScale) ? avoidance.x + 1.0f : avoidance.x;
            avoidance.x = (position.x > Boids.SpaceScale) ? avoidance.x - 1.0f : avoidance.x;
            avoidance.y = (position.y < -Boids.SpaceScale) ? avoidance.y + 1.0f : avoidance.y;
            avoidance.y = (position.y > Boids.SpaceScale) ? avoidance.y - 1.0f : avoidance.y;
            avoidance.z = (position.z < -Boids.SpaceScale) ? avoidance.z + 1.0f : avoidance.z;
            avoidance.z = (position.z > Boids.SpaceScale) ? avoidance.z - 1.0f : avoidance.z;

            acceleration += avoidance * Boids.WallAvoidanceCoefficient;

            var velocity = Velocities[index];

            velocity += acceleration * DeltaTime;
            velocity = ClampSpeed(velocity, Boids.MaxSpeed, Boids.MinSpeed);
            NextVelocities[index] = velocity;

            var nextPosition = position + velocity * DeltaTime;
            transform.Position = nextPosition;
            NextPositions[index] = nextPosition;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float3 ClampSpeed(float3 velocity, float maxSpeed, float minSpeed)
        {
            var speed = math.length(velocity);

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
