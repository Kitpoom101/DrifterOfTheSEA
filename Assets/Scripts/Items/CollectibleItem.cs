using UnityEngine;

/// <summary>
/// Put this on a collectible item prefab. Requires a Collider set to "Is Trigger".
/// The player GameObject must be tagged "Player" for pickup to register.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CollectibleItem : MonoBehaviour
{
    [SerializeField] private int scoreValue = 1;
    [SerializeField] private string itemName = "Common Item";

    private ItemSpawner spawner;
    private GameObject prefabSource;

    /// <summary>
    /// Initializes the collectible with pool references for optimization.
    /// </summary>
    public void Initialize(ItemSpawner ownerSpawner, GameObject source)
    {
        spawner = ownerSpawner;
        prefabSource = source;
    }

    private void Reset()
    {
        // Auto-set the collider to trigger mode when this script is first added.
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Add score through ScoreManager if it exists
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.AddScore(scoreValue);
        }
        else
        {
            Debug.LogWarning("ScoreManager instance not found in scene! Logging score addition locally.");
        }

        Debug.Log($"Collected {itemName} (+{scoreValue})");

        if (spawner != null && prefabSource != null)
        {
            spawner.DespawnItem(gameObject, prefabSource);
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
