using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine.Jobs;

namespace JobBoids
{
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

        private readonly float deltaTime;
        [ReadOnly] private NativeArray<float3> positions;
        [WriteOnly] private NativeArray<float3> nextPositions;
        [ReadOnly] private NativeArray<float3> velocities;
        [WriteOnly] private NativeArray<float3> nextVelocities;

        public CubeJob(
            float deltaTime,
            NativeArray<float3> positions,
            NativeArray<float3> nextPositions,
            NativeArray<float3> velocities,
            NativeArray<float3> nextVelocities,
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
            var separationSum = float3.zero;
            var alignmentSum = float3.zero;
            var cohesionSum = float3.zero;
            var separationCount = 0;
            var alignmentCount = 0;
            var cohesionCount = 0;
            var acceleration = float3.zero;

            for (var i = 0; i < positions.Length; i++)
            {
                if (index == i)
                {
                    continue;
                }

                var cubePosition = positions[i];
                var diff = position - cubePosition;
                var sqrLength = math.lengthsq(diff);
                var length = math.sqrt(sqrLength);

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

            var avoidance = float3.zero;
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
