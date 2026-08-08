using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manages the Game Over state, pausing the game and programmatically 
/// generating a clean Game Over screen overlay when the player dies.
/// </summary>
public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance { get; private set; }

    [Header("Game Over Settings")]
    [Tooltip("Will search for PlayerStats in the scene if left null.")]
    [SerializeField] private PlayerStats playerStats;

    private GameObject gameOverUIInstance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        if (playerStats == null)
        {
            playerStats = FindObjectOfType<PlayerStats>();
        }

        if (playerStats != null)
        {
            playerStats.OnPlayerDeath += OnGameOver;
        }
        else
        {
            Debug.LogError("GameOverManager: No PlayerStats found in scene!");
        }
    }

    private void OnDestroy()
    {
        if (playerStats != null)
        {
            playerStats.OnPlayerDeath -= OnGameOver;
        }
    }

    private void OnGameOver()
    {
        // Pause the game
        Time.timeScale = 0f;

        // Disable player movement
        TopDownMovement movement = playerStats.GetComponent<TopDownMovement>();
        if (movement != null)
        {
            movement.enabled = false;
        }

        // Generate the UI
        CreateGameOverUI();
    }

    private void CreateGameOverUI()
    {
        if (gameOverUIInstance != null) return;

        // 1. Create Canvas GameObject
        gameOverUIInstance = new GameObject("GameOverCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = gameOverUIInstance.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // Draw on top of everything

        CanvasScaler scaler = gameOverUIInstance.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // 2. Background Panel
        GameObject panelObj = new GameObject("BackgroundPanel", typeof(Image));
        panelObj.transform.SetParent(gameOverUIInstance.transform, false);
        Image bgImage = panelObj.GetComponent<Image>();
        bgImage.color = new Color(0.08f, 0.08f, 0.12f, 0.9f); // Dark blue-grey overlay

        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.sizeDelta = Vector2.zero;

        // 3. Title Text
        GameObject titleObj = new GameObject("TitleText", typeof(Text));
        titleObj.transform.SetParent(panelObj.transform, false);
        Text titleText = titleObj.GetComponent<Text>();
        titleText.text = "GAME OVER";
        titleText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleText.fontSize = GetResponsiveFontSize(90, 42, 110);
        titleText.fontStyle = FontStyle.Bold;
        titleText.color = new Color(0.95f, 0.25f, 0.25f, 1f); // Vibrant Red
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.resizeTextForBestFit = true;
        titleText.resizeTextMinSize = 36;
        titleText.resizeTextMaxSize = 110;

        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 200);
        titleRect.sizeDelta = GetResponsiveSize(0.6f, 0.14f, 600f, 1000f, 90f, 180f);

        // 4. Score Text
        int finalScore = ScoreManager.Instance != null ? ScoreManager.Instance.CurrentScore : 0;
        GameObject scoreObj = new GameObject("ScoreText", typeof(Text));
        scoreObj.transform.SetParent(panelObj.transform, false);
        Text scoreText = scoreObj.GetComponent<Text>();
        scoreText.text = $"FINAL SCORE: {finalScore}";
        scoreText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        scoreText.fontSize = GetResponsiveFontSize(40, 24, 60);
        scoreText.color = Color.white;
        scoreText.alignment = TextAnchor.MiddleCenter;
        scoreText.resizeTextForBestFit = true;
        scoreText.resizeTextMinSize = 20;
        scoreText.resizeTextMaxSize = 60;

        RectTransform scoreRect = scoreObj.GetComponent<RectTransform>();
        scoreRect.anchoredPosition = new Vector2(0, 50);
        scoreRect.sizeDelta = GetResponsiveSize(0.7f, 0.08f, 500f, 900f, 50f, 100f);

        // 5. Restart Button
        CreateButton(panelObj.transform, "RestartButton", "RESTART", new Vector2(0, -100), RestartGame);

        // 6. Quit Button
        CreateButton(panelObj.transform, "QuitButton", "QUIT", new Vector2(0, -220), QuitGame);

        // Enable Cursor
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    private void CreateButton(Transform parent, string name, string textLabel, Vector2 position, UnityEngine.Events.UnityAction onClickAction)
    {
        // Button Parent GameObject
        GameObject btnObj = new GameObject(name, typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = new Color(0.2f, 0.22f, 0.3f, 1f); // Sleek slate-blue

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(onClickAction);

        // Hover color effect
        ColorBlock colors = btn.colors;
        colors.normalColor = new Color(0.2f, 0.22f, 0.3f, 1f);
        colors.highlightedColor = new Color(0.3f, 0.35f, 0.48f, 1f);
        colors.pressedColor = new Color(0.15f, 0.16f, 0.22f, 1f);
        btn.colors = colors;

        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchoredPosition = position;
        btnRect.sizeDelta = GetResponsiveSize(0.3f, 0.08f, 220f, 420f, 56f, 90f);

        // Button Text Child
        GameObject txtObj = new GameObject("Label", typeof(Text));
        txtObj.transform.SetParent(btnObj.transform, false);

        Text txt = txtObj.GetComponent<Text>();
        txt.text = textLabel;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = GetResponsiveFontSize(24, 18, 36);
        txt.fontStyle = FontStyle.Bold;
        txt.color = Color.white;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = 16;
        txt.resizeTextMaxSize = 36;

        RectTransform txtRect = txtObj.GetComponent<RectTransform>();
        txtRect.anchorMin = Vector2.zero;
        txtRect.anchorMax = Vector2.one;
        txtRect.sizeDelta = Vector2.zero;
    }

    private int GetResponsiveFontSize(float baseSize, int minSize, int maxSize)
    {
        float reference = Mathf.Min(Screen.width, Screen.height);
        return Mathf.Clamp(Mathf.RoundToInt(baseSize * (reference / 1080f)), minSize, maxSize);
    }

    private Vector2 GetResponsiveSize(float widthRatio, float heightRatio, float minWidth, float maxWidth, float minHeight, float maxHeight)
    {
        float width = Mathf.Clamp(Screen.width * widthRatio, minWidth, maxWidth);
        float height = Mathf.Clamp(Screen.height * heightRatio, minHeight, maxHeight);
        return new Vector2(width, height);
    }

    public void RestartGame()
    {
        // Unpause
        Time.timeScale = 1f;
        
        // Reload current scene
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
