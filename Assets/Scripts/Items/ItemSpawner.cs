using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Periodically spawns collectible item prefabs on the floor around a target (the player).
/// Attach to an empty "ItemSpawner" GameObject in the scene.
/// </summary>
public class ItemSpawner : MonoBehaviour
{
    [System.Serializable]
    public struct SpawnableItem
    {
        public GameObject prefab;
        [Tooltip("Higher weight makes this item spawn more frequently relative to others.")]
        public float spawnWeight;
    }

    [Header("Items")]
    [SerializeField] private List<SpawnableItem> spawnableItems = new List<SpawnableItem>();
    [SerializeField] private float itemHeight = 3.5f; // sits above the floor

    [Header("Spawn Area")]
    [SerializeField] private Transform target; // usually the player
    [SerializeField] private float spawnRadius = 25f;
    [Tooltip("Don't spawn closer than this to the target, so items don't appear right on top of the player. Must be smaller than Spawn Radius.")]
    [SerializeField] private float minDistanceFromTarget = 5f;

    [Header("Timing")]
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int maxActiveItems = 20;

    private readonly List<GameObject> spawnedItems = new List<GameObject>();
    private readonly Dictionary<GameObject, Queue<GameObject>> itemPools = new Dictionary<GameObject, Queue<GameObject>>();
    private float timer;

    private void Update()
    {
        if (target == null || spawnableItems == null || spawnableItems.Count == 0) return;

        // Clean up spawnedItems list: remove null references (e.g. if destroyed externally)
        // or items that have been deactivated (returned to pool).
        spawnedItems.RemoveAll(item => item == null || !item.activeSelf);

        if (spawnedItems.Count >= maxActiveItems) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            SpawnItem();
        }
    }

    private void SpawnItem()
    {
        GameObject selectedPrefab = GetWeightedRandomItem();
        if (selectedPrefab == null) return;

        Vector2 randomOffset;
        do
        {
            randomOffset = Random.insideUnitCircle * spawnRadius;
        } while (randomOffset.magnitude < minDistanceFromTarget); //check if its too close to center from target

        Vector3 spawnPos = target.position + new Vector3(randomOffset.x, itemHeight, randomOffset.y);
        float spawnRot = Random.Range(0f, 360f);

        GameObject item = GetOrCreatePooledItem(selectedPrefab, spawnPos, Quaternion.Euler(0, spawnRot, 0));
        spawnedItems.Add(item);
    }

    private GameObject GetOrCreatePooledItem(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        if (!itemPools.TryGetValue(prefab, out Queue<GameObject> pool))
        {
            pool = new Queue<GameObject>();
            itemPools[prefab] = pool;
        }

        GameObject item;
        if (pool.Count > 0)
        {
            item = pool.Dequeue();
            item.transform.position = position;
            item.transform.rotation = rotation;
            item.SetActive(true);
        }
        else
        {
            // Instantiate as child of this ItemSpawner to keep Hierarchy clean
            item = Instantiate(prefab, position, rotation, transform);

            CollectibleItem collectible = item.GetComponent<CollectibleItem>();
            if (collectible != null)
            {
                collectible.Initialize(this, prefab);
            }
        }

        return item;
    }

    /// <summary>
    /// Deactivates an item and returns it to the corresponding prefab pool.
    /// </summary>
    public void DespawnItem(GameObject itemInstance, GameObject prefabSource)
    {
        if (itemInstance == null || prefabSource == null) return;

        itemInstance.SetActive(false);

        if (!itemPools.TryGetValue(prefabSource, out Queue<GameObject> pool))
        {
            pool = new Queue<GameObject>();
            itemPools[prefabSource] = pool;
        }

        pool.Enqueue(itemInstance);
    }

    private GameObject GetWeightedRandomItem()
    {
        float totalWeight = 0f;
        foreach (var item in spawnableItems)
        {
            if (item.prefab != null && item.spawnWeight > 0f)
            {
                totalWeight += item.spawnWeight;
            }
        }

        if (totalWeight <= 0f) return null;

        float randomValue = Random.Range(0f, totalWeight);
        float currentSum = 0f;

        foreach (var item in spawnableItems)
        {
            if (item.prefab == null || item.spawnWeight <= 0f) continue;

            currentSum += item.spawnWeight;
            if (randomValue <= currentSum)
            {
                return item.prefab;
            }
        }

        return null;
    }
}