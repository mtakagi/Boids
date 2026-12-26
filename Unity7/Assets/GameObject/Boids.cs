using UnityEngine;

namespace GameObjectBoids
{
    [DefaultExecutionOrder(-100)]
    public class Boids : MonoBehaviour
    {
        [SerializeField] private int count = 1000;
        [SerializeField] private float space = 2.0f;
        [SerializeField] private Cube cubePrefab;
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

        private Transform[] transforms;
        internal Vector3[] CurrentPositions;
        internal Vector3[] CurrentVelocities;
        internal Vector3[] NextVelocities;

        private async Awaitable Start()
        {
            var positions = new Vector3[count];
            var rotations = new[] { Quaternion.identity };

            Random.InitState(12345);

            CurrentPositions = new Vector3[count];
            CurrentVelocities = new Vector3[count];
            NextVelocities = new Vector3[count];

            for (var i = 0; i < count; i++)
            {
                var x = i % 10;
                var y = i / 10 % 10;
                var z = i / 100;
                var position = new Vector3(x, y, z) * space;

                positions[i] = position;
                CurrentPositions[i] = position;
                CurrentVelocities[i] = Random.onUnitSphere * minSpeed;
                NextVelocities[i] = CurrentVelocities[i];
            }

            var cubes = await InstantiateAsync(cubePrefab, count, positions, rotations);

            transforms = new Transform[count];

            for (var i = 0; i < count; i++)
            {
                var cube = cubes[i];
                transforms[i] = cube.transform;
                cube.Index = i;
                cube.SeparationDistance = separationDistance;
                cube.AlignmentDistance = alignmentDistance;
                cube.CohesionDistance = cohesionDistance;
                cube.SeparationCoefficient = separationCoefficient;
                cube.AlignmentCoefficient = alignmentCoefficient;
                cube.CohesionCoefficient = cohesionCoefficient;
                cube.WallAvoidanceCoefficient = wallAvoidanceCoefficient;
                cube.SpaceScale = spaceScale;
                cube.MaxSpeed = maxSpeed;
                cube.MinSpeed = minSpeed;
                cube.Boids = this;
            }
        }

        private void Update()
        {
            if (transforms == null)
            {
                return;
            }

            (CurrentVelocities, NextVelocities) = (NextVelocities, CurrentVelocities);

            for (var i = 0; i < transforms.Length; i++)
            {
                CurrentPositions[i] = transforms[i].position;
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
