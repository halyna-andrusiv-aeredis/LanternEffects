using System.Collections.Generic;
using UnityEngine;

public class LanternTrailController : MonoBehaviour
{
    [Header("Resources")]
    public ComputeShader trailCompute;
    public Material trailMaterial;

    [Header("Settings")]
    public int pointsCount = 120;
    public float trailWidth = 0.5f;
    public float lifeTime = 2.0f;
    public int totalLanterns = 300;
    public float updateInterval = 0.04f; 

    private GraphicsBuffer _trailBuffer;
    private GraphicsBuffer _posBuffer;
    private Vector3[] _positionsArray;
    private float _stepTimer;
    private RenderParams _rp;
    private int _kernelUpdate;

    struct TrailPoint { public Vector3 position; public float timeAlive; }

    void Start()
    {
        _kernelUpdate = trailCompute.FindKernel("UpdateTrailLantern");
        
        int totalPoints = totalLanterns * pointsCount;
        _trailBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, totalPoints, 16);
        _posBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, totalLanterns, 12);
        _positionsArray = new Vector3[totalLanterns];

        TrailPoint[] initialData = new TrailPoint[totalPoints];
        for (int i = 0; i < totalPoints; i++) {
            initialData[i].position = transform.position;
            initialData[i].timeAlive = lifeTime + 1f;
        }
        _trailBuffer.SetData(initialData);

        _rp = new RenderParams(trailMaterial);
        _rp.worldBounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
    }

    void Update()
    {
        if (_trailBuffer == null) return;

        // Збір позицій ліхтариків
        List<Lantern> lanterns = LanternManager.Instance.GetLanterns();
        for (int i = 0; i < totalLanterns; i++) {
            if (i < lanterns.Count && lanterns[i].gameObject.activeInHierarchy) {
                _positionsArray[i] = lanterns[i].transform.position;
            } else {
                _positionsArray[i] = new Vector3(0, -10000, 0);
            }
        }
        _posBuffer.SetData(_positionsArray);

        // Таймер кроку
        _stepTimer += Time.deltaTime;
        bool spawn = _stepTimer >= updateInterval;
        if (spawn) _stepTimer = 0;

        // Compute Shader
        trailCompute.SetBuffer(_kernelUpdate, "_TrailBuffer", _trailBuffer);
        trailCompute.SetBuffer(_kernelUpdate, "_LanternPositions", _posBuffer);
        trailCompute.SetInt("_PointsPerTrail", pointsCount);
        trailCompute.SetInt("_TotalLanterns", totalLanterns);
        trailCompute.SetFloat("_DeltaTime", Time.deltaTime);
        trailCompute.SetBool("_ShouldSpawnNewPoint", spawn);
        
        int groups = Mathf.CeilToInt(totalLanterns / 64f);
        trailCompute.Dispatch(_kernelUpdate, groups, 1, 1);

        // Rendering
        trailMaterial.SetBuffer("_TrailBuffer", _trailBuffer);
        trailMaterial.SetInt("_PointsPerTrail", pointsCount); // Назва має збігатися з шейдером!
        trailMaterial.SetFloat("_Width", trailWidth);
        trailMaterial.SetFloat("_LifeTime", lifeTime);

        Graphics.RenderPrimitives(_rp, MeshTopology.Triangles, (pointsCount - 1) * 6, totalLanterns);
    }

    void OnDestroy() { _trailBuffer?.Release(); _posBuffer?.Release(); }
}