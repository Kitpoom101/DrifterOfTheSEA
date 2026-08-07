using UnityEngine;
using TMPro;

/// <summary>
/// Updates the HUD UI in real-time, including Score, Speed (velocity), and HP (hearts).
/// </summary>
public class HUDManager : MonoBehaviour
{
    [Header("UI Text References")]
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI speedText;

    [Header("HP / Hearts References")]
    [Tooltip("Assign heart icons in order from left to right.")]
    [SerializeField] private GameObject[] heartImages;

    private PlayerStats playerStats;
    private Rigidbody playerRigidbody;

    private void Start()
    {
        // Locate player components
        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            playerStats = player.GetComponent<PlayerStats>();
            playerRigidbody = player.GetComponent<Rigidbody>();
        }

        // Hook Score updates
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.OnScoreChanged += UpdateScoreUI;
            UpdateScoreUI(ScoreManager.Instance.CurrentScore);
        }
        else
        {
            UpdateScoreUI(0);
        }

        // Hook Health/Hearts updates
        if (playerStats != null)
        {
            playerStats.OnHeartsChanged += UpdateHeartsUI;
            UpdateHeartsUI(playerStats.CurrentHearts);
        }
    }

    private void OnDestroy()
    {
        if (ScoreManager.Instance != null)
        {
            ScoreManager.Instance.OnScoreChanged -= UpdateScoreUI;
        }

        if (playerStats != null)
        {
            playerStats.OnHeartsChanged -= UpdateHeartsUI;
        }
    }

    private void Update()
    {
        // Update speedometer based on player physical velocity
        if (playerRigidbody != null && speedText != null)
        {
            Vector3 flatVelocity = new Vector3(playerRigidbody.velocity.x, 0f, playerRigidbody.velocity.z);
            float speedKmh = flatVelocity.magnitude * 3.6f; // approximate km/h scale
            speedText.text = $"Speed : {speedKmh:F1}";
        }
    }

    private void UpdateScoreUI(int score)
    {
        if (scoreText != null)
        {
            scoreText.text = $"Score : {score}";
        }
    }

    private void UpdateHeartsUI(int currentHearts)
    {
        if (heartImages == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] != null)
            {
                // Active if the index is less than current hearts
                heartImages[i].SetActive(i < currentHearts);
            }
        }
    }
}
