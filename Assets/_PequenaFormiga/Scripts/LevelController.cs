
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class LevelController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelData levelData;
    [SerializeField] private HealthComponent playerHealth;
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private GameObject deathTitle;
    [SerializeField] private GameObject continueMessage;

    [Header("Scene Settings")]
    [SerializeField] private string mapSceneName;
    [SerializeField, Min(0.1f)] private float fadeDuration = 1.5f;

    [Header("Audio")]
    [SerializeField] private AudioClip gameOverClip;

    private bool isLoadingScene;

    private void Awake()
    {
        bool isValid = true;

        if (!playerHealth)
        {
            Debug.LogError("Player Health Component not assigned", this);
            isValid = false;
        }

        if (!levelData || !levelData.IsValid)
        {
            Debug.LogError("Level Data not assigned or incomplete", this);
            isValid = false;
        }

        if (string.IsNullOrEmpty(mapSceneName))
        {
            Debug.LogError("Map Scene Name not assigned", this);
            isValid = false;
        }

        if (!fadeCanvasGroup)
        {
            Debug.LogError("Fade Canvas Group not assigned", this);
            isValid = false;
        }

        if (!deathTitle || !continueMessage)
        {
            Debug.LogError("Death messages not assigned", this);
            isValid = false;
        }

        if (!isValid)
        {
            enabled = false;
            return;
        }

        fadeCanvasGroup.alpha = 0f;
        fadeCanvasGroup.blocksRaycasts = false;

        deathTitle.SetActive(false);
        continueMessage.SetActive(false);

        GameSession.SetLastLevel(levelData.LevelNumber);
    }

    private void OnEnable()
    {
        if (!playerHealth)
            return;

        playerHealth.OnDeath += HandlePlayerDeath;
    }

    private void OnDisable()
    {
        if (!playerHealth)
            return;

        playerHealth.OnDeath -= HandlePlayerDeath;
    }

    private void HandlePlayerDeath()
    {
        if (isLoadingScene)
            return;

        isLoadingScene = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusic();
            AudioManager.Instance.StopAmbient();

            if (gameOverClip != null)
            {
                AudioManager.Instance.PlayGameOver(gameOverClip);
            }
        }

        StartCoroutine(DeathSequence());
    }

    public void HandlePlayerVictory()
    {
        if (isLoadingScene)
            return;

        GameSession.LevelCompleted(levelData.LevelNumber);
        isLoadingScene = true;
        StartCoroutine(FadeAndLoadScene());
    }

    private IEnumerator FadeToBlack()
    {
        fadeCanvasGroup.blocksRaycasts = true;

        float elapsedTime = 0f;

        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            fadeCanvasGroup.alpha =
                Mathf.Clamp01(elapsedTime / fadeDuration);

            yield return null;
        }

        fadeCanvasGroup.alpha = 1f;
    }

    private IEnumerator FadeAndLoadScene()
    {
        yield return FadeToBlack();

        SceneManager.LoadScene(mapSceneName);
    }

    private IEnumerator DeathSequence()
    {
        yield return FadeToBlack();

        deathTitle.SetActive(true);
        continueMessage.SetActive(true);

        // Aguarda uma nova tecla ser pressionada.
        while (Keyboard.current == null ||
              !Keyboard.current.anyKey.wasPressedThisFrame)
        {
            yield return null;
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopGameOver();
        }

        SceneManager.LoadScene(mapSceneName);
    }
}
