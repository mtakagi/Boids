using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

public struct BoidsComponent : IComponentData
{
    public int Count { get; set; }
    public Entity Cube { get; set; }
    public float Space { get; set; }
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

    private NativeArray<float3> currentPositions;
    private NativeArray<float3> nextPositions;
    private NativeArray<float3> currentVelocities;
    private NativeArray<float3> nextVelocities;

    private GameObject[] cubes;

    private class Baker : Baker<Boids>
    {
        public override void Bake(Boids authoring)
        {
            var entity = GetEntity(TransformUsageFlags.None);
            var component = new BoidsComponent
            {
                Count = authoring.count,
                Cube = GetEntity(authoring.cubePrefab, TransformUsageFlags.Dynamic),
                Space = authoring.space,
                SeparationDistance = authoring.separationDistance,
                AlignmentDistance = authoring.alignmentDistance,
                CohesionDistance = authoring.cohesionDistance,
                SeparationCoefficient = authoring.separationCoefficient,
                AlignmentCoefficient = authoring.alignmentCoefficient,
                CohesionCoefficient = authoring.cohesionCoefficient,
                WallAvoidanceCoefficient = authoring.wallAvoidanceCoefficient,
                SpaceScale = authoring.spaceScale,
                MaxSpeed = authoring.maxSpeed,
                MinSpeed = authoring.minSpeed,
            };

            AddComponent(entity, component);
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
