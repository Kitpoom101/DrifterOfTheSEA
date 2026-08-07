using System;
using Cinemachine;
using UnityEngine;

/// <summary>
/// Manages player status variables such as health (hearts).
/// </summary>
public class PlayerStats : MonoBehaviour
{
    [Header("Hearts")]
    [SerializeField] private int maxHearts = 5;
    [SerializeField] private int currentHearts = 3;

    [Header("Impuls Hit")]
    [SerializeField] private CinemachineImpulseSource impulseSource;

    public int MaxHearts => maxHearts;
    public int CurrentHearts => currentHearts;

    public event Action<int> OnHeartsChanged;
    public event Action OnPlayerDeath;

    private void Start()
    {
        // Clamp starting health
        currentHearts = Mathf.Clamp(currentHearts, 0, maxHearts);
        OnHeartsChanged?.Invoke(currentHearts);
    }

    /// <summary>
    /// Reduces the player's hearts.
    /// </summary>
    public void TakeDamage(int amount)
    {
        if (amount <= 0) return;

        currentHearts = Mathf.Max(currentHearts - amount, 0);
        Debug.Log($"Player took damage! Hearts: {currentHearts}/{maxHearts}");
        OnHeartsChanged?.Invoke(currentHearts);
        impulseSource.GenerateImpulse(Vector3.right);

        if (currentHearts <= 0)
        {
            Debug.Log("Player has run out of hearts!");
            OnPlayerDeath?.Invoke();
        }
    }

    /// <summary>
    /// Restores player hearts up to maxHearts.
    /// </summary>
    public void Heal(int amount)
    {
        if (amount <= 0 || currentHearts >= maxHearts) return;

        currentHearts = Mathf.Min(currentHearts + amount, maxHearts);
        Debug.Log($"Player healed! Hearts: {currentHearts}/{maxHearts}");
        OnHeartsChanged?.Invoke(currentHearts);
    }
}
