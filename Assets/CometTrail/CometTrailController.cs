using UnityEngine;

public class CometTrailController : MonoBehaviour
{
    [Header("Resources")]
    public ComputeShader trailCompute;
    public Material trailMaterial;

    [Header("Settings")]
    public int pointsCount = 100;
    public float trailWidth = 0.3f;
    public float stepDistance = 0.05f; // Дистанція між викидами "полум'я"
    public float lifeTime = 2.0f;     // Як швидко згасає хвіст

    public int totalLanterns = 303;

    private GraphicsBuffer _trailBuffer;
    private Vector3 _lastPosition;
    private int _kernelUpdate;
    private RenderParams _rp;

    
    // Структура має точно збігатися з Compute Shader та Shader
    struct TrailPoint
    {
        public Vector3 position;
        public float timeAlive;
    }

    void Start()
    {
        _kernelUpdate = trailCompute.FindKernel("UpdateTrailComet");
        _lastPosition = transform.position;

        // Розмір буфера = (кількість ліхтариків) * (кількість точок у шлейфі)
        int totalPoints = totalLanterns * pointsCount;
        _trailBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, totalPoints, 16);
        // Ініціалізація буфера
       // _trailBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, pointsCount, sizeof(float) * 4);
        
        // Початкове заповнення (щоб не було сміття в пам'яті)
        TrailPoint[] initialData = new TrailPoint[pointsCount];
        for (int i = 0; i < pointsCount; i++)
        {
            initialData[i].position = transform.position;
            initialData[i].timeAlive = 99f; // Спочатку все "мертве"
        }
        _trailBuffer.SetData(initialData);

        // Налаштування параметрів рендерингу
        _rp = new RenderParams(trailMaterial);
        _rp.worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
        
       
    }

    void Update()
    {
        if (_trailBuffer == null) return;

        float dist = Vector3.Distance(transform.position, _lastPosition);

        // 1. ОНОВЛЕННЯ ДАНИХ (Compute Shader)
        // Ми завжди оновлюємо час, але нові позиції записуємо тільки при русі
        trailCompute.SetBuffer(_kernelUpdate, "_TrailBuffer", _trailBuffer);
        trailCompute.SetVector("_CometPosition", transform.position);
        trailCompute.SetFloat("_DeltaTime", Time.deltaTime);
        trailCompute.SetInt("_PointsPerTrail", pointsCount);

        
        // Запускаємо групи потоків: (кількість ліхтариків / 64)
        int threadGroups = Mathf.CeilToInt(totalLanterns / 64f);
        trailCompute.Dispatch(_kernelUpdate, threadGroups, 1, 1);
        // Викликаємо обчислення
       // trailCompute.Dispatch(_kernelUpdate, 1, 1, 1);

        // Якщо пройшли достатню дистанцію, фіксуємо нову позицію для наступного кроку
        if (dist > stepDistance)
        {
            _lastPosition = transform.position;
        }

        // 2. РЕНДЕРИНГ
        trailMaterial.SetBuffer("_TrailBuffer", _trailBuffer);
        trailMaterial.SetInt("_PointsCount", pointsCount);
        trailMaterial.SetFloat("_Width", trailWidth);
        trailMaterial.SetFloat("_LifeTime", lifeTime);

        // Малюємо (pointsCount - 1) сегментів, по 6 вершин на кожен (2 трикутники)
        Graphics.RenderPrimitives(_rp, MeshTopology.Triangles, (pointsCount - 1) * 6);
    }

    void OnDestroy()
    {
        if (_trailBuffer != null)
        {
            _trailBuffer.Release();
            _trailBuffer = null;
        }
    }
}
