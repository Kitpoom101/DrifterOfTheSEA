using System;
using UnityEngine;

/// <summary>
/// Simple singleton manager that tracks and broadcasts the player's score.
/// </summary>
public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public event Action<int> OnScoreChanged;

    [SerializeField] private int currentScore = 0;

    public int CurrentScore => currentScore;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Adds points to the player's score and notifies listeners.
    /// </summary>
    /// <param name="points">Number of points to add.</param>
    public void AddScore(int points)
    {
        currentScore += points;
        Debug.Log($"Score updated! New Score: {currentScore}");
        OnScoreChanged?.Invoke(currentScore);
    }
}
