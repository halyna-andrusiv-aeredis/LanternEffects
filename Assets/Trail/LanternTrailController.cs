using UnityEngine;

public class LanternTrailController : MonoBehaviour
{
    public ComputeShader trailCompute;
    public Material trailMaterial;

    public int pointsCount = 120;
    public float trailWidth = 0.5f;
    public float stepDistance = 0.04f;
    public float lifeTime = 2.0f;
    [Range(0, 1)] public float fadeStart = 0.2f;

    private GraphicsBuffer _trailBuffer;
    private Vector3 _lastPosition;
    private RenderParams _rp;

    struct TrailPoint { public Vector3 position; public float timeAlive; }

    void Start()
    {
        _trailBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, pointsCount, 16);
        TrailPoint[] initialData = new TrailPoint[pointsCount];
        for (int i = 0; i < pointsCount; i++)
        {
            // Прив'язуємо всі точки до поточної позиції, щоб не було лінії з 0,0,0
            initialData[i].position = transform.position;
            // Ставимо час життя більше ніж lifeTime, щоб вони були невидимі
            initialData[i].timeAlive = lifeTime + 1.0f; 
        }
        _trailBuffer.SetData(initialData);
        _lastPosition = transform.position;
        _rp = new RenderParams(trailMaterial);
    }

    void Update()
    {
        if (_trailBuffer == null) return;
        int kernel = trailCompute.FindKernel("UpdateTrailLantern");

        trailCompute.SetBuffer(kernel, "_TrailBuffer", _trailBuffer);
        trailCompute.SetVector("_LanternPosition", transform.position);
        trailCompute.SetFloat("_DeltaTime", Time.deltaTime);
        trailCompute.SetInt("_PointsPerTrail", pointsCount);
        trailCompute.Dispatch(kernel, 1, 1, 1);

        if (Vector3.Distance(transform.position, _lastPosition) > stepDistance)
        {
            _lastPosition = transform.position;
        }

        // Обновляємо Bounds, щоб шлейф не зникав
        _rp.worldBounds = new Bounds(transform.position, Vector3.one * 100f);

        trailMaterial.SetBuffer("_TrailBuffer", _trailBuffer);
        trailMaterial.SetInt("_PointsCount", pointsCount);
        trailMaterial.SetFloat("_Width", trailWidth);
        trailMaterial.SetFloat("_LifeTime", lifeTime);
        trailMaterial.SetFloat("_FadeStart", fadeStart);

        Graphics.RenderPrimitives(_rp, MeshTopology.Triangles, (pointsCount - 1) * 6);
    }

    void OnDestroy() { _trailBuffer?.Release(); }
}