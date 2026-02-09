using UnityEngine;

public class Lantern : MonoBehaviour
{
    [Header("Rising Settings")]
    [SerializeField] private float riseSpeed = 2f;
    [SerializeField] private float lifetime = 5f;
    
    private float timer = 0f;

    private void Start()
    {
        LanternManager.Instance.RegisterLantern(this);
    }

    private void Update()
    {
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        timer += Time.deltaTime;
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        LanternManager.Instance.UnregisterLantern(this);
    }
}
