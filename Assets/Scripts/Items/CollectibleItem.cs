using UnityEngine;

/// <summary>
/// Put this on a collectible item prefab. Requires a Collider set to "Is Trigger".
/// The player GameObject must be tagged "Player" for pickup to register.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CollectibleItem : MonoBehaviour
{
    public enum ItemType { Score, Boost, Enemy, Heal }

    [Header("Item Config")]
    [SerializeField] private ItemType itemType = ItemType.Score;
    [SerializeField] private string itemName = "Common Item";

    [Header("Score Settings")]
    [SerializeField] private int scoreValue = 1;

    [Header("Boost Settings")]
    [SerializeField] private float minBoost = 2f;
    [SerializeField] private float maxBoost = 10f;
    [SerializeField] private float boostDuration = 3f;

    [Header("Heart Settings")]
    [SerializeField] private int heartChangeAmount = 1;

    [Header("Audio")]
    [SerializeField] private AudioClip pickUp;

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
        AudioManager.Instance.PlayPickupAudio(pickUp);
        switch (itemType)
        {
            case ItemType.Score:
                if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.AddScore(scoreValue);
                }
                else
                {
                    Debug.LogWarning("ScoreManager instance not found in scene!");
                }
                Debug.Log($"Collected {itemName} (+{scoreValue} Score)");
                break;

            case ItemType.Boost:
                TopDownMovement movement = other.GetComponent<TopDownMovement>();
                if (movement != null)
                {
                    float randomBoost = UnityEngine.Random.Range(minBoost, maxBoost);
                    randomBoost = Mathf.Round(randomBoost * 10f) / 10f; // clean formatting
                    movement.ApplySpeedBoost(randomBoost, boostDuration);
                    //AudioManager.Instance.PlayPickupAudio();
                }
                Debug.Log($"Collected {itemName} (Speed Boost Active!)");
                break;

            case ItemType.Enemy:
                PlayerStats statsEnemy = other.GetComponent<PlayerStats>();
                if (statsEnemy != null)
                {
                    statsEnemy.TakeDamage(heartChangeAmount);
                }
                Debug.Log($"Collected {itemName} (Took {heartChangeAmount} Damage!)");
                break;

            case ItemType.Heal:
                PlayerStats statsHeal = other.GetComponent<PlayerStats>();
                if (statsHeal != null)
                {
                    statsHeal.Heal(heartChangeAmount);
                }
                Debug.Log($"Collected {itemName} (Healed {heartChangeAmount} Hearts!)");
                break;
        }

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
