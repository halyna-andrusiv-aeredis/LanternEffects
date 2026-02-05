using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class LanternSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private GameObject lanternPrefab;
#if ENABLE_INPUT_SYSTEM
    [SerializeField] private Key spawnKey = Key.Space;
#else
    [SerializeField] private KeyCode spawnKey = KeyCode.Space;
#endif

    private void Update()
    {
        // Перевіряємо натискання клавіші
        bool keyPressed = false;
        
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null)
        {
            keyPressed = Keyboard.current[spawnKey].wasPressedThisFrame;
        }
#else
        keyPressed = Input.GetKeyDown(spawnKey);
#endif

        if (keyPressed && lanternPrefab != null)
        {
            SpawnLantern();
        }
    }

    private void SpawnLantern()
    {
        // Створюємо лантерну на позиції спавнера
        GameObject lantern = Instantiate(lanternPrefab, transform.position, Quaternion.identity);
        
        // Додаємо компонент LanternRising, якщо його немає
        if (lantern.GetComponent<LanternRising>() == null)
        {
            lantern.AddComponent<LanternRising>();
        }
    }

    public void SetLanternPrefab(GameObject prefab)
    {
        lanternPrefab = prefab;
    }
}
