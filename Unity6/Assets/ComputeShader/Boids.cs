using JetBrains.Annotations;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using UnityEngine;
using Unity.Mathematics;
using UnityEngine.Rendering;

namespace ComputeShaderBoids
{
    public class Boids : MonoBehaviour
    {
        private static readonly int Input = Shader.PropertyToID("Input");
        private static readonly int Output = Shader.PropertyToID("Output");
        private static readonly int Count = Shader.PropertyToID("count");
        private static readonly int SeparationDistance = Shader.PropertyToID("SeparationDistance");
        private static readonly int AlignmentDistance = Shader.PropertyToID("AlignmentDistance");
        private static readonly int CohesionDistance = Shader.PropertyToID("CohesionDistance");
        private static readonly int SeparationCoefficient = Shader.PropertyToID("SeparationCoefficient");
        private static readonly int AlignmentCoefficient = Shader.PropertyToID("AlignmentCoefficient");
        private static readonly int CohesionCoefficient = Shader.PropertyToID("CohesionCoefficient");
        private static readonly int WallAvoidanceCoefficient = Shader.PropertyToID("WallAvoidanceCoefficient");
        private static readonly int SpaceScale = Shader.PropertyToID("SpaceScale");
        private static readonly int MaxSpeed = Shader.PropertyToID("MaxSpeed");
        private static readonly int MinSpeed = Shader.PropertyToID("MinSpeed");
        private static readonly int DeltaTime = Shader.PropertyToID("deltaTime");

        private struct BoidsData
        {
            public float3 CurrentPosition;
            [UsedImplicitly]
            public float3 CurrentVelocity;
        }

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
        [SerializeField] private ComputeShader computeShader;

        private Transform[] transforms;

        private int kernel;
        private int groupCount;

        private GraphicsBuffer current;
        private GraphicsBuffer next;

        private async Awaitable Start()
        {
            var positions = new Vector3[count];
            var rotations = new[] { Quaternion.identity };
            var array = new NativeArray<BoidsData>(count, Allocator.Persistent);

            UnityEngine.Random.InitState(12345);

            for (var i = 0; i < count; i++)
            {
                var x = i % 10;
                var y = i / 10 % 10;
                var z = i / 100;
                var position = new Vector3(x, y, z) * space;
                var velocity = UnityEngine.Random.onUnitSphere * minSpeed;

                array[i] = new BoidsData
                {
                    CurrentPosition = position,
                    CurrentVelocity = velocity,
                };
                positions[i] = position;
            }

            var cubes = await InstantiateAsync(cubePrefab, count, positions, rotations);

            transforms = new Transform[count];

            for (var i = 0; i < count; i++)
            {
                var cube = cubes[i];
                transforms[i] = cube.transform;
            }

            kernel = computeShader.FindKernel("CSMain");
            current = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, UnsafeUtility.SizeOf<BoidsData>());
            next = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, UnsafeUtility.SizeOf<BoidsData>());
            current.SetData(array);
            next.SetData(array);

            array.Dispose();

            computeShader.SetBuffer(kernel, Input, current);
            computeShader.SetBuffer(kernel, Output, next);
            computeShader.SetInt(Count, count);
            computeShader.SetFloat(SeparationDistance, separationDistance);
            computeShader.SetFloat(AlignmentDistance, alignmentDistance);
            computeShader.SetFloat(CohesionDistance, cohesionDistance);
            computeShader.SetFloat(SeparationCoefficient, separationCoefficient);
            computeShader.SetFloat(AlignmentCoefficient, alignmentCoefficient);
            computeShader.SetFloat(CohesionCoefficient, cohesionCoefficient);
            computeShader.SetFloat(WallAvoidanceCoefficient, wallAvoidanceCoefficient);
            computeShader.SetFloat(SpaceScale, spaceScale);
            computeShader.SetFloat(MaxSpeed, maxSpeed);
            computeShader.SetFloat(MinSpeed, minSpeed);

            computeShader.GetKernelThreadGroupSizes(kernel, out var size, out _, out _);

            groupCount = Mathf.CeilToInt((float)count / size);
        }

        private void Update()
        {
            if (transforms == null)
            {
                return;
            }

            computeShader.SetBuffer(kernel, Input, current);
            computeShader.SetBuffer(kernel, Output, next);
            computeShader.SetFloat(DeltaTime, Time.deltaTime);
            computeShader.Dispatch(kernel, groupCount, 1, 1);
            (current, next) = (next, current);

            AsyncGPUReadback.Request(current, request =>
            {
                if (!request.hasError && transforms != null)
                {
                    var data = request.GetData<BoidsData>();

                    for (var i = 0; i < data.Length; i++)
                    {
                        var boids = data[i];

                        transforms[i].position = boids.CurrentPosition;
                    }
                }
            });
        }

        private void OnDestroy()
        {
            transforms = null;
            AsyncGPUReadback.WaitAllRequests();
            current?.Dispose();
            next?.Dispose();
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
