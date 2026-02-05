using UnityEngine;

public class LanternRising : MonoBehaviour
{
    [Header("Rising Settings")]
    [SerializeField] private float riseSpeed = 2f;
    [SerializeField] private float lifetime = 5f;
    
    private float timer = 0f;
    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.position;
    }

    private void Update()
    {
        // Піднімаємо лантерну вгору
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        
        // Відлік часу життя
        timer += Time.deltaTime;
        
        // Знищуємо лантерну після закінчення часу життя
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
