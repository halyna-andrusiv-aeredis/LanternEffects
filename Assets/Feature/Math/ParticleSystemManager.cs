using UnityEngine;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential)]
public struct Particle {
    public float x, y, z;
    public float vx, vy, vz;
    public float life;
    public float speedMult;
}

public class ParticleSystemManager : MonoBehaviour
{
    public static ParticleSystemManager Instance { get; private set; }

    [Header("Settings")]
    public int maxParticles = 1000000;
    public Material particleMaterial;
    public ComputeShader updateShader;

    [Header("Spawn Settings")]
    [Range(1, 500)]
    public int particlesPerLantern = 100;

    // Interop дані
    private Particle[] _particles;
    private GCHandle _handle;
    private IntPtr _pointer;
    private ComputeBuffer _buffer;
    private int _kernelID;

    // Відстеження індексу для кільцевого буфера
    private int _lastSpawnedIndex = 0;

    // Кешовані масиви для уникнення GC.Alloc
    private float[] _batchX = new float[1000];
    private float[] _batchY = new float[1000];
    private float[] _batchZ = new float[1000];
    private List<float> _posX = new List<float>();
    private List<float> _posY = new List<float>();
    private List<float> _posZ = new List<float>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        InitManager();
    }

    private void InitManager()
    {
        _particles = new Particle[maxParticles];
        _handle = GCHandle.Alloc(_particles, GCHandleType.Pinned);
        _pointer = _handle.AddrOfPinnedObject();
        
        // Створюємо буфер
        _buffer = new ComputeBuffer(maxParticles, 32);
        _buffer.SetData(_particles);

        _kernelID = updateShader.FindKernel("CSUpdate");
    }

    public void RequestSpawn(Vector3 position)
    {
        // Обмежуємо кількість запитів за кадр, щоб не вийти за межі _batch масивів
        if (_posX.Count < 1000)
        {
            _posX.Add(position.x);
            _posY.Add(position.y);
            _posZ.Add(position.z);
        }
    }

    void Update()
    {
        if (_pointer == IntPtr.Zero) return;
        
        updateShader.SetFloat("_DeltaTime", Time.deltaTime);
        updateShader.SetInt("_MaxParticles", maxParticles);
        updateShader.SetBuffer(_kernelID, "_Particles", _buffer);
        int threadGroups = Mathf.Max(1, Mathf.CeilToInt(maxParticles / 64f));
        updateShader.Dispatch(_kernelID, threadGroups, 1, 1);
        
        if (_posX.Count > 0)
        {
            int lanternCount = _posX.Count;
            int totalNewParticles = Mathf.Min(lanternCount * particlesPerLantern, maxParticles);

            for (int i = 0; i < lanternCount; i++) {
                _batchX[i] = _posX[i]; _batchY[i] = _posY[i]; _batchZ[i] = _posZ[i];
            }

            int startIndex = _lastSpawnedIndex;
            
            NativeMath.SpawnBatch(_pointer, maxParticles, _batchX, _batchY, _batchZ, lanternCount, particlesPerLantern, startIndex);
            
            if (startIndex + totalNewParticles <= maxParticles) {
                _buffer.SetData(_particles, startIndex, startIndex, totalNewParticles);
            } else {
                int firstPart = maxParticles - startIndex;
                int secondPart = totalNewParticles - firstPart;
                _buffer.SetData(_particles, startIndex, startIndex, firstPart);
                _buffer.SetData(_particles, 0, 0, secondPart);
            }

            _lastSpawnedIndex = (_lastSpawnedIndex + totalNewParticles) % maxParticles;

            _posX.Clear(); _posY.Clear(); _posZ.Clear();
        }
    }

    void OnRenderObject()
    {
        if (_buffer == null) return;
        
        particleMaterial.SetBuffer("_Particles", _buffer);
        particleMaterial.SetPass(0);
        Graphics.DrawProceduralNow(MeshTopology.Points, maxParticles,1);
    }

    private void OnDestroy()
    {
        if (_handle.IsAllocated) _handle.Free();
        if (_buffer != null) _buffer.Release();
    }
}