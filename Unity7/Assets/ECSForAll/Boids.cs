using Unity.Entities;
using UnityEngine;

namespace EcsForAllBoids
{
    public struct BoidsComponent : IComponentData
    {
        public float SeparationDistance { get; set; }
        public float AlignmentDistance { get; set; }
        public float CohesionDistance { get; set; }
        public float SeparationCoefficient { get; set; }
        public float AlignmentCoefficient { get; set; }
        public float CohesionCoefficient { get; set; }
        public float WallAvoidanceCoefficient { get; set; }
        public float SpaceScale { get; set; }
        public float MaxSpeed { get; set; }
        public float MinSpeed { get; set; }
    }

    public struct CubeComponent : IComponentData
    {
    }

    public class Boids : MonoBehaviour
    {
        [SerializeField] private int count = 1000;
        [SerializeField] private float space = 2.0f;
        [SerializeField] private GameObject cubePrefab;

        private async Awaitable Start()
        {
            var positions = new Vector3[count];
            var rotations = new[] { Quaternion.identity };

            for (var i = 0; i < count; i++)
            {
                var x = i % 10;
                var y = i / 10 % 10;
                var z = i / 100;
                var position = new Vector3(x, y, z) * space;

                positions[i] = position;
            }

            var cubes = await InstantiateAsync(cubePrefab, count, positions, rotations);

            for (var i = 0; i < count; i++)
            {
                var cube = cubes[i];
                cube.AddComponentData<CubeComponent>();
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            var component = GetComponentData<BoidsComponent>();
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one * component.SpaceScale * 2);
        }
#endif
    }
}
