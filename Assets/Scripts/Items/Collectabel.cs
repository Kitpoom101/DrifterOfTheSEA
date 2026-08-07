using UnityEngine;

/// <summary>
/// Put this on a collectible item prefab. Requires a Collider set to "Is Trigger".
/// The player GameObject must be tagged "Player" for pickup to register.
/// </summary>
[RequireComponent(typeof(Collider))]
public class CollectibleItem : MonoBehaviour
{
    [SerializeField] private int scoreValue = 1;

    private void Reset()
    {
        // Auto-set the collider to trigger mode when this script is first added.
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Hook your score/inventory system here, e.g.:
        // GameManager.Instance.AddScore(scoreValue);
        Debug.Log($"Collected {gameObject.name} (+{scoreValue})");

        Destroy(gameObject);
    }
}