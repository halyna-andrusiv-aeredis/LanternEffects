using UnityEngine;

public class Lantern : MonoBehaviour
{
    [Header("Rising Settings")]
    [SerializeField] private float riseSpeed = 2f;
    [SerializeField] private float lifetime = 5f;
    [SerializeField] private float _lifetimeOffset = 0.5f;
    
    private float _timer = 0f;

    private void Start()
    {
        LanternManager.Instance.RegisterLantern(this);
        _lifetimeOffset = Random.Range(0f, _lifetimeOffset);
    }

    private void Update()
    {
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        _timer += Time.deltaTime;
        if (_timer >= lifetime + _lifetimeOffset)
        {
            Destroy(gameObject);
        }
        
    }
    

    private void OnDestroy()
    {
        ParticleSystemManager.Instance.RequestSpawn(transform.position);
        LanternManager.Instance.UnregisterLantern(this);
    }
}
