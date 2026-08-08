using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns a grid of floor tiles around a target (the player) and recycles them
/// as the target moves, giving the illusion of an infinite floor. Uses object
/// pooling so tiles are reused instead of constantly Instantiate/Destroy'd.
/// Attach to an empty "FloorGenerator" GameObject in the scene.
/// </summary>
public class InfiniteFloorGenerator : MonoBehaviour
{
    [Header("Tile Setup")]
    [Tooltip("Must match the tile prefab's actual world-space width/depth (e.g. a default Unity Plane is 10x10).")]
    [SerializeField] private float tileSize = 20f;
    [Tooltip("If enabled, the generator will attempt to auto-detect an appropriate tileSize from the first assigned prefab to avoid overlaps.")]
    [SerializeField] private bool autoDetectTileSize = true;

    [Header("Generation")]
    [SerializeField] private Transform target; // usually the player
    [Tooltip("How many tiles out from the target's current tile to keep loaded, in each direction. 3 = a 7x7 grid of tiles.")]
    [SerializeField] private int viewDistance = 3;

    [Header("Prefabs")]
    [Tooltip("Assign one or more tile prefabs. Example: index 0 = floor, index 1 = water.")]
    [SerializeField] private List<GameObject> tilePrefabs = new List<GameObject>();
    [Tooltip("Chance (0..1) to pick the second prefab when only two prefabs are assigned.")]
    [SerializeField] private float waterChance = 0.5f;

    private readonly Dictionary<Vector2Int, GameObject> activeTiles = new Dictionary<Vector2Int, GameObject>();
    private readonly Dictionary<GameObject, Queue<GameObject>> tilePools = new Dictionary<GameObject, Queue<GameObject>>();

    private Vector2Int lastTargetCoord;
    private bool hasGeneratedOnce;

    private void Update()
    {
        if (target == null) return;

        // ensure tileSize matches prefab sizes when requested
        if (autoDetectTileSize && tilePrefabs != null && tilePrefabs.Count > 0 && Mathf.Approximately(tileSize, 0f))
        {
            AutoDetectTileSize();
        }

        Vector2Int currentCoord = WorldToCoord(target.position);

        // Only rebuild the tile set when the target actually crosses into a new tile,
        // not every single frame.
        if (hasGeneratedOnce && currentCoord == lastTargetCoord) return;

        lastTargetCoord = currentCoord;
        hasGeneratedOnce = true;
        UpdateTiles(currentCoord);
    }

    private void UpdateTiles(Vector2Int centerCoord)
    {
        var neededCoords = new HashSet<Vector2Int>();
        for (int x = -viewDistance; x <= viewDistance; x++)
        {
            for (int z = -viewDistance; z <= viewDistance; z++)
            {
                neededCoords.Add(centerCoord + new Vector2Int(x, z));
            }
        }

        // Spawn any tiles that should exist but don't yet.
        foreach (var coord in neededCoords)
        {
            if (!activeTiles.ContainsKey(coord))
            {
                GameObject tile = SpawnTile(coord);
                if (tile != null)
                    activeTiles[coord] = tile;
            }
        }

        // Recycle tiles that fell out of range.
        var toRemove = new List<Vector2Int>();
        foreach (var kvp in activeTiles)
        {
            if (!neededCoords.Contains(kvp.Key))
            {
                toRemove.Add(kvp.Key);
            }
        }

        foreach (var coord in toRemove)
        {
            RecycleTile(activeTiles[coord]);
            activeTiles.Remove(coord);
        }
    }

    private GameObject SpawnTile(Vector2Int coord)
    {
        if (tilePrefabs == null || tilePrefabs.Count == 0)
        {
            Debug.LogError("InfiniteFloorGenerator: no tilePrefabs assigned — cannot spawn tiles.");
            return null;
        }
        GameObject prefab = GetRandomTilePrefab();

        if (!tilePools.TryGetValue(prefab, out Queue<GameObject> pool))
        {
            pool = new Queue<GameObject>();
            tilePools[prefab] = pool;
        }

        GameObject tile;
        if (pool.Count > 0)
        {
            tile = pool.Dequeue();
            tile.transform.position = CoordToWorld(coord);
            tile.SetActive(true);
        }
        else
        {
            tile = Instantiate(prefab, transform);
            tile.transform.position = CoordToWorld(coord);
            // attach marker so we know which prefab this tile came from when recycling
            var marker = tile.GetComponent<TileMarker>() ?? tile.AddComponent<TileMarker>();
            marker.prefabSource = prefab;
        }

        return tile;
    }

    private void RecycleTile(GameObject tile)
    {
        if (tile == null) return;

        var marker = tile.GetComponent<TileMarker>();
        GameObject keyPrefab = marker != null && marker.prefabSource != null ? marker.prefabSource : (tilePrefabs.Count > 0 ? tilePrefabs[0] : null);

        tile.SetActive(false);

        if (keyPrefab != null)
        {
            if (!tilePools.TryGetValue(keyPrefab, out Queue<GameObject> pool))
            {
                pool = new Queue<GameObject>();
                tilePools[keyPrefab] = pool;
            }

            pool.Enqueue(tile);
        }
        else
        {
            Destroy(tile);
        }
    }

    private Vector2Int WorldToCoord(Vector3 worldPos)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPos.x / tileSize),
            Mathf.RoundToInt(worldPos.z / tileSize)
        );
    }

    private Vector3 CoordToWorld(Vector2Int coord)
    {
        return new Vector3(coord.x * tileSize, -3f, coord.y * tileSize);
    }

    private void AutoDetectTileSize()
    {
        float detected = 0f;
        foreach (var prefab in tilePrefabs)
        {
            if (prefab == null) continue;

            // try renderer bounds first
            var rend = prefab.GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                detected = Mathf.Max(detected, Mathf.Max(rend.bounds.size.x, rend.bounds.size.z));
                continue;
            }

            // fallback to collider bounds
            var col = prefab.GetComponentInChildren<Collider>();
            if (col != null)
            {
                detected = Mathf.Max(detected, Mathf.Max(col.bounds.size.x, col.bounds.size.z));
            }
        }

        if (detected > 0f)
        {
            tileSize = detected;
            Debug.Log($"InfiniteFloorGenerator: auto-detected tileSize = {tileSize:F2}");
        }
        else
        {
            Debug.LogWarning("InfiniteFloorGenerator: auto-detect failed — keep manual tileSize.");
        }
    }

    private GameObject GetRandomTilePrefab()
    {
        if (tilePrefabs == null || tilePrefabs.Count == 0)
        {
            Debug.LogError("InfiniteFloorGenerator: no tilePrefabs assigned in the inspector.");
            return null;
        }

        if (tilePrefabs.Count == 1)
        {
            return tilePrefabs[0];
        }

        if (tilePrefabs.Count == 2)
        {
            return Random.value < waterChance ? tilePrefabs[1] : tilePrefabs[0];
        }

        return tilePrefabs[Random.Range(0, tilePrefabs.Count)];
    }

    // simple marker used to remember which prefab produced a pooled tile
    private class TileMarker : MonoBehaviour
    {
        public GameObject prefabSource;
    }
}