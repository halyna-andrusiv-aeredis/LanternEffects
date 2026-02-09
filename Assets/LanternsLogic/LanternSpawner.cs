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
        GameObject lantern = Instantiate(lanternPrefab, transform.position, Quaternion.identity);
        
        if (lantern.GetComponent<Lantern>() == null)
        {
            lantern.AddComponent<Lantern>();
        }
    }

    public void SetLanternPrefab(GameObject prefab)
    {
        lanternPrefab = prefab;
    }
}
