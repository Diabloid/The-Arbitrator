using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using TMPro;

public class LoadingScreenManager : MonoBehaviour
{
    public static LoadingScreenManager Instance { get; private set; }

    [Header("UI Елементи")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Slider progressBar;      // Повзунок загрузки (опціонально)
    [SerializeField] private TMP_Text progressText;   // Текст відсотків (опціонально)

    [Header("Налаштування")]
    [SerializeField] private float fadeDuration = 0.5f;
    [SerializeField] private float minLoadTime = 1.0f;

    private bool _isLoading = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // Виклик за НАЗВОЮ сцени з фолбеком на стандартний SceneManager
    public static void LoadSceneOrFallback(string sceneName)
    {
        if (Instance != null)
        {
            Instance.LoadScene(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    // Виклик за ІНДЕКСОМ сцени з фолбеком на стандартний SceneManager
    public static void LoadSceneOrFallback(int sceneBuildIndex)
    {
        if (Instance != null)
        {
            Instance.LoadScene(sceneBuildIndex);
        }
        else
        {
            SceneManager.LoadScene(sceneBuildIndex);
        }
    }

    // Виклик за НАЗВОЮ сцени
    public void LoadScene(string sceneName)
    {
        if (_isLoading)
        {
            Debug.LogWarning($"[LoadingScreenManager] Завантаження вже триває, ігноруємо повторний виклик для '{sceneName}'.");
            return;
        }

        _isLoading = true;
        Time.timeScale = 1f;
        StartCoroutine(LoadSceneRoutine(sceneName, -1));
    }

    // Виклик за ІНДЕКСОМ сцени
    public void LoadScene(int sceneBuildIndex)
    {
        if (_isLoading)
        {
            Debug.LogWarning($"[LoadingScreenManager] Завантаження вже триває, ігноруємо повторний виклик для індексу {sceneBuildIndex}.");
            return;
        }

        _isLoading = true;
        Time.timeScale = 1f;
        StartCoroutine(LoadSceneRoutine("", sceneBuildIndex));
    }

    // Універсальна корутина
    private IEnumerator LoadSceneRoutine(string sceneName, int sceneIndex)
    {
        if (progressBar != null) progressBar.value = 0f;
        if (progressText != null) progressText.text = "0%";

        // 1. Плавно показуємо чорний екран загрузки
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(0f, 1f, timer / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 1f;
        }

        if (progressBar != null) progressBar.value = 0f;
        if (progressText != null) progressText.text = "0%";

        // 2. Асинхронне завантаження (визначаємо, що саме передали)
        AsyncOperation operation = !string.IsNullOrEmpty(sceneName)
            ? SceneManager.LoadSceneAsync(sceneName)
            : SceneManager.LoadSceneAsync(sceneIndex);

        if (operation == null)
        {
            Debug.LogError($"[LoadingScreenManager] Не вдалося запустити завантаження сцени (name='{sceneName}', index={sceneIndex}). Перевір Build Profiles!");
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
            _isLoading = false;
            yield break;
        }

        operation.allowSceneActivation = false;

        float loadTimer = 0f;

        // 3. Крутимо цикл
        while (!operation.isDone)
        {
            loadTimer += Time.unscaledDeltaTime;
            float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);

            if (progressBar != null) progressBar.value = Mathf.MoveTowards(progressBar.value, targetProgress, Time.unscaledDeltaTime * 2f);
            if (progressText != null)
            {
                float displayValue = progressBar != null ? progressBar.value : targetProgress;
                progressText.text = $"{(int)(displayValue * 100)}%";
            }

            if (operation.progress >= 0.9f && loadTimer >= minLoadTime)
            {
                if (progressBar == null || progressBar.value >= 0.99f)
                {
                    operation.allowSceneActivation = true;
                }
            }
            yield return null;
        }

        // 4. Ховаємо екран
        if (canvasGroup != null)
        {
            float timer = 0f;
            while (timer < fadeDuration)
            {
                timer += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(1f, 0f, timer / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
        }

        _isLoading = false;
    }
}