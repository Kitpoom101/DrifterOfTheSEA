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
    [SerializeField] private GameObject tilePrefab;
    [Tooltip("Must match the tile prefab's actual world-space width/depth (e.g. a default Unity Plane is 10x10).")]
    [SerializeField] private float tileSize = 20f;

    [Header("Generation")]
    [SerializeField] private Transform target; // usually the player
    [Tooltip("How many tiles out from the target's current tile to keep loaded, in each direction. 3 = a 7x7 grid of tiles.")]
    [SerializeField] private int viewDistance = 3;

    private readonly Dictionary<Vector2Int, GameObject> activeTiles = new Dictionary<Vector2Int, GameObject>();
    private readonly Queue<GameObject> tilePool = new Queue<GameObject>();

    private Vector2Int lastTargetCoord;
    private bool hasGeneratedOnce;

    private void Update()
    {
        if (target == null) return;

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
                activeTiles[coord] = SpawnTile(coord);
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
        GameObject tile = tilePool.Count > 0 ? tilePool.Dequeue() : Instantiate(tilePrefab, transform);
        tile.transform.position = CoordToWorld(coord);
        tile.SetActive(true);
        return tile;
    }

    private void RecycleTile(GameObject tile)
    {
        tile.SetActive(false);
        tilePool.Enqueue(tile);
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
}