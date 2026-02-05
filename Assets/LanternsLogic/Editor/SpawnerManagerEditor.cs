using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class SpawnerManagerEditor : EditorWindow
{
    [Header("Spawner Settings")]
    private int spawnerCount = 300;
    private GameObject lanternPrefab;
    private float minX = -25f;
    private float maxX = 25f;
    private float minY = 0f;
    private float maxY = 0f;
    private float minZ = -25f;
    private float maxZ = 25f;
    
    [Header("Spawner Prefab (Optional)")]
    private GameObject spawnerPrefab;
    
    private Transform parentTransform;

    [MenuItem("Tools/Lantern Spawner Manager")]
    public static void ShowWindow()
    {
        SpawnerManagerEditor window = GetWindow<SpawnerManagerEditor>("Lantern Spawner Manager");
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Lantern Spawner Manager", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // Вибір батьківського об'єкта
        EditorGUILayout.LabelField("Parent Object", EditorStyles.boldLabel);
        parentTransform = (Transform)EditorGUILayout.ObjectField("Parent Transform", parentTransform, typeof(Transform), true);
        
        if (parentTransform == null)
        {
            EditorGUILayout.HelpBox("Select a Transform in the scene to use as parent, or leave empty to create a new container.", MessageType.Info);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Spawner Settings", EditorStyles.boldLabel);
        
        spawnerCount = EditorGUILayout.IntField("Spawner Count", spawnerCount);
        lanternPrefab = (GameObject)EditorGUILayout.ObjectField("Lantern Prefab", lanternPrefab, typeof(GameObject), false);
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Spawn Area", EditorStyles.boldLabel);
        minX = EditorGUILayout.FloatField("Min X", minX);
        maxX = EditorGUILayout.FloatField("Max X", maxX);
        minY = EditorGUILayout.FloatField("Min Y", minY);
        maxY = EditorGUILayout.FloatField("Max Y", maxY);
        minZ = EditorGUILayout.FloatField("Min Z", minZ);
        maxZ = EditorGUILayout.FloatField("Max Z", maxZ);
        
        EditorGUILayout.Space();
        spawnerPrefab = (GameObject)EditorGUILayout.ObjectField("Spawner Prefab (Optional)", spawnerPrefab, typeof(GameObject), false);
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Editor Tools", EditorStyles.boldLabel);
        
        // Показуємо кількість існуючих спавнерів
        if (parentTransform != null)
        {
            int existingSpawners = CountSpawners(parentTransform);
            EditorGUILayout.LabelField($"Existing Spawners: {existingSpawners}", EditorStyles.helpBox);
        }

        // Кнопка для створення спавнерів
        if (GUILayout.Button("Create Spawners", GUILayout.Height(30)))
        {
            CreateSpawners();
        }

        // Кнопка для видалення всіх спавнерів
        if (parentTransform != null)
        {
            if (GUILayout.Button("Clear All Spawners", GUILayout.Height(25)))
            {
                if (EditorUtility.DisplayDialog("Clear Spawners", 
                    "Are you sure you want to delete all spawners?", 
                    "Yes", "No"))
                {
                    ClearSpawners(parentTransform);
                }
            }
        }
    }

    private void CreateSpawners()
    {
        // Визначаємо батьківський об'єкт
        Transform parent;
        if (parentTransform == null)
        {
            // Створюємо новий контейнер
            GameObject container = new GameObject("LanternSpawnersContainer");
            parent = container.transform;
            Undo.RegisterCreatedObjectUndo(container, "Create Spawners Container");
            parentTransform = parent;
        }
        else
        {
            parent = parentTransform;
            Undo.RegisterCompleteObjectUndo(parent, "Create Spawners");
        }

        // Видаляємо старі спавнери, якщо вони є
        ClearSpawners(parent);

        // Зберігаємо seed для відтворення результатів
        Random.InitState((int)System.DateTime.Now.Ticks);
        
        for (int i = 0; i < spawnerCount; i++)
        {
            // Генеруємо випадкову позицію
            Vector3 randomPosition = new Vector3(
                Random.Range(minX, maxX),
                Random.Range(minY, maxY),
                Random.Range(minZ, maxZ)
            );

            // Створюємо спавнер
            GameObject spawner;
            if (spawnerPrefab != null)
            {
                spawner = (GameObject)PrefabUtility.InstantiatePrefab(spawnerPrefab, parent);
                spawner.transform.position = randomPosition;
                Undo.RegisterCreatedObjectUndo(spawner, "Create Spawner");
            }
            else
            {
                spawner = new GameObject($"LanternSpawner_{i}");
                spawner.transform.position = randomPosition;
                spawner.transform.SetParent(parent);
                Undo.RegisterCreatedObjectUndo(spawner, "Create Spawner");
            }

            // Додаємо компонент LanternSpawner
            LanternSpawner lanternSpawner = spawner.GetComponent<LanternSpawner>();
            if (lanternSpawner == null)
            {
                lanternSpawner = spawner.AddComponent<LanternSpawner>();
                Undo.RegisterCreatedObjectUndo(spawner, "Add LanternSpawner Component");
            }

            // Встановлюємо префаб лантерни
            if (lanternPrefab != null)
            {
                lanternSpawner.SetLanternPrefab(lanternPrefab);
            }
        }

        // Позначаємо сцену як змінену
        EditorUtility.SetDirty(parent.gameObject);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        
        Debug.Log($"Created {spawnerCount} lantern spawners");
    }

    private void ClearSpawners(Transform parent)
    {
        // Видаляємо всі дочірні об'єкти, які є спавнерами
        int childCount = parent.childCount;
        for (int i = childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (child.name.StartsWith("LanternSpawner_") || 
                child.GetComponent<LanternSpawner>() != null)
            {
                Undo.DestroyObjectImmediate(child.gameObject);
            }
        }
    }

    private int CountSpawners(Transform parent)
    {
        int count = 0;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name.StartsWith("LanternSpawner_") || 
                child.GetComponent<LanternSpawner>() != null)
            {
                count++;
            }
        }
        return count;
    }

}
