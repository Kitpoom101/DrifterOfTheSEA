using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Periodically spawns collectible item prefabs on the floor around a target (the player).
/// Attach to an empty "ItemSpawner" GameObject in the scene.
/// </summary>
public class ItemSpawner : MonoBehaviour
{
    [Header("Item")]
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private float itemHeight = 0.5f; // sits above the floor

    [Header("Spawn Area")]
    [SerializeField] private Transform target; // usually the player
    [SerializeField] private float spawnRadius = 25f;
    [Tooltip("Don't spawn closer than this to the target, so items don't appear right on top of the player. Must be smaller than Spawn Radius.")]
    [SerializeField] private float minDistanceFromTarget = 5f;

    [Header("Timing")]
    [SerializeField] private float spawnInterval = 2f;
    [SerializeField] private int maxActiveItems = 20;

    private readonly List<GameObject> spawnedItems = new List<GameObject>();
    private float timer;

    private void Update()
    {
        if (target == null || itemPrefab == null) return;

        // Unity overloads == for destroyed objects, so this correctly drops
        // items that were collected (and therefore Destroy()'d) since last check.
        spawnedItems.RemoveAll(item => item == null);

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
        Vector2 randomOffset;
        do
        {
            randomOffset = Random.insideUnitCircle * spawnRadius;
        } while (randomOffset.magnitude < minDistanceFromTarget);

        Vector3 spawnPos = target.position + new Vector3(randomOffset.x, itemHeight, randomOffset.y);
        GameObject item = Instantiate(itemPrefab, spawnPos, Quaternion.identity);
        spawnedItems.Add(item);
    }
}