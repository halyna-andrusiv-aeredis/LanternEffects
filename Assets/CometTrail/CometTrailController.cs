using System.Collections.Generic;
using UnityEngine;

public class CometTrailController : MonoBehaviour
{
    [Header("Resources")]
    public ComputeShader trailCompute;
    public Material trailMaterial;

    [Header("Settings")]
    public int pointsCount = 100;
    public float trailWidth = 0.3f;
    public float lifeTime = 2.0f;
    public int totalLanterns = 300;
    
    public float updateInterval = 0.05f; 

    private GraphicsBuffer _trailBuffer;
    private GraphicsBuffer _posBuffer;
    private Vector3[] _positionsArray;
    
    private int _kernelUpdate;
    private RenderParams _rp;
    private float _stepTimer;
    
    private int _headIndex = 0;

    struct TrailPoint
    {
        public Vector3 position;
        public float timeAlive;
    }

    void Start()
    {
        _kernelUpdate = trailCompute.FindKernel("UpdateTrailComet");
        
        int totalPoints = totalLanterns * pointsCount;
        _trailBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, totalPoints, 16);// sizeof trailPoint = 16 bytes
        _posBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, totalLanterns, 12);// sizeof Vector3 = 12 bytes

        _positionsArray = new Vector3[totalLanterns];

        TrailPoint[] initialData = new TrailPoint[totalPoints];
        for (int i = 0; i < totalPoints; i++)
        {
            initialData[i].position = transform.position;
            initialData[i].timeAlive = lifeTime + 1.0f;
        }
        _trailBuffer.SetData(initialData);

        _rp = new RenderParams(trailMaterial);
        _rp.worldBounds = new Bounds(Vector3.zero, Vector3.one * 5000f);
    }

    void Update()
    {
        if (_trailBuffer == null) return;
        
        List<Lantern> lanterns = LanternManager.Instance.GetLanterns();
        int activeCount = lanterns.Count;

        for (int i = 0; i < totalLanterns; i++)
        {
            if (i < activeCount)
                _positionsArray[i] = lanterns[i].transform.position;
            else
                _positionsArray[i] = new Vector3(0, -10000, 0); 
        }
        _posBuffer.SetData(_positionsArray);
        
        _stepTimer += Time.deltaTime;
        bool spawn = false;
        if (_stepTimer >= updateInterval) {
            spawn = true;
            _stepTimer = 0;
            _headIndex = (_headIndex + 1) % pointsCount;
        }
        
        trailCompute.SetBuffer(_kernelUpdate, "_TrailBuffer", _trailBuffer);
        trailCompute.SetBuffer(_kernelUpdate, "_LanternPositions", _posBuffer);
        trailCompute.SetFloat("_DeltaTime", Time.deltaTime);
        trailCompute.SetInt("_PointsPerTrail", pointsCount);
        trailCompute.SetInt("_TotalLanterns", totalLanterns);
        trailCompute.SetBool("_ShouldSpawnNewPoint", spawn);
        trailCompute.SetInt("_HeadIndex", _headIndex);
        
        int threadGroups = Mathf.CeilToInt(totalLanterns / 64f);
        trailCompute.Dispatch(_kernelUpdate, threadGroups, 1, 1);
        
        trailMaterial.SetBuffer("_TrailBuffer", _trailBuffer);
        trailMaterial.SetInt("_PointsPerTrail", pointsCount); 
        trailMaterial.SetFloat("_Width", trailWidth);
        trailMaterial.SetFloat("_LifeTime", lifeTime);
        trailMaterial.SetInt("_HeadIndex", _headIndex);

        Graphics.RenderPrimitives(_rp, MeshTopology.Triangles, (pointsCount - 1) * 6, totalLanterns);
    }

    void OnDestroy()
    {
        _trailBuffer?.Release();
        _posBuffer?.Release();
    }
}