using System.Collections.Specialized;
using ObservableCollections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

public class CubesDemo : MonoBehaviour
{
    [SerializeField] private GameObject prefab;
    [SerializeField] private Transform root;

    private ObjectPool<GameObject> pool;
    private ObservableList<int> numbers;
    private ISynchronizedView<int, GameObject> view;

    private int counter;

    void Awake()
    {
        pool = new ObjectPool<GameObject>(
            createFunc: () =>
            {
                var go = Instantiate(prefab, root);
                go.SetActive(false);
                return go;
            },
            actionOnGet: go => go.SetActive(true),
            actionOnRelease: go => go.SetActive(false),
            actionOnDestroy: Destroy,
            collectionCheck: false
        );
    }

    void Start()
    {
        numbers = new ObservableList<int>();
        
        view = numbers.CreateView(x =>
        {
            var go = pool.Get();

            go.transform.SetParent(root, false);
            go.name = $"Item {x}";
            return go;
        });

        view.ViewChanged += OnViewChanged;
    }

    void OnDestroy()
    {
        if (view != null)
        {
            view.ViewChanged -= OnViewChanged;
            view.Dispose();
        }
        pool.Clear();
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            counter++;
            numbers.Add(counter);
        }

        if (Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame)
        {
            if (numbers.Count > 0)
                numbers.RemoveAt(numbers.Count - 1);
        }
    }

    void OnViewChanged(in SynchronizedViewChangedEventArgs<int, GameObject> e)
    {
        if (e.Action == NotifyCollectionChangedAction.Remove)
        {
            pool.Release(e.OldItem.View);
        }
    }
}
