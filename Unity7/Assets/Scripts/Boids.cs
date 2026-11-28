using UnityEngine;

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

    public Cube[] Cubes { get; private set; }

    private async Awaitable Start()
    {
        var positions = new Vector3[count];
        var rotations = new[] { Quaternion.identity };

        for (var i = 0; i < count; i++)
        {
            var x = i % 10;
            var y = i / 10 % 10;
            var z = i / 100;

            positions[i] = new Vector3(x, y, z) * space;
        }

        var cubes = await InstantiateAsync(cubePrefab, count, positions, rotations);

        foreach (var cube in cubes)
        {
            cube.Boids = this;
            cube.SeparationDistance = separationDistance;
            cube.AlignmentDistance = alignmentDistance;
            cube.CohesionDistance = cohesionDistance;
            cube.SeparationCoefficient = separationCoefficient;
            cube.AlignmentCoefficient = alignmentCoefficient;
            cube.CohesionCoefficient = cohesionCoefficient;
            cube.WallAvoidanceCoefficient = wallAvoidanceCoefficient;
            cube.SpaceScale = spaceScale;
            cube.MaxSpeed = maxSpeed;
        }

        Cubes = cubes;
    }

    #if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one * spaceScale * 2);
    }
    #endif
}
