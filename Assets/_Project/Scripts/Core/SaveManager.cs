using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System.Collections;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("Посилання на дані")]
    public PlayerStats playerStats;

    [Header("База всіх справ")]
    public MissionData[] allMissionsDatabase;

    [Header("Налаштування Нової Гри")]
    public string newGameScene = "Hub_Castle";

    [Header("UI Збереження")]
    public CanvasGroup saveNotification;

    public static List<string> SessionDeadEnemies = new List<string>();

    private string saveFilePath;
    private string backupFilePath;
    private int _loadedHealth = -1;

    // Пам'ять для телепортації
    private Vector3 _loadedPosition;
    private bool _shouldLoadPosition = false;
    private Coroutine _saveCoroutine;

    private string SaveFilePath => !string.IsNullOrEmpty(saveFilePath) ? saveFilePath : (saveFilePath = Path.Combine(Application.persistentDataPath, "save.json"));
    private string BackupFilePath => !string.IsNullOrEmpty(backupFilePath) ? backupFilePath : (backupFilePath = Path.Combine(Application.persistentDataPath, "save.json.bak"));

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            saveFilePath = Path.Combine(Application.persistentDataPath, "save.json");
            backupFilePath = Path.Combine(Application.persistentDataPath, "save.json.bak");
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // 1. Основний метод збереження
    public void SaveGame()
    {
        try
        {
            PlayerData data = new PlayerData();
            data.deadEnemies = SessionDeadEnemies != null ? new List<string>(SessionDeadEnemies) : new List<string>();

            // 1. Пакуємо стати
            if (playerStats != null)
            {
                data.currency = playerStats.currentCurrency;
                data.healGems = playerStats.currentHealGems;
                data.baseDamage = playerStats.RuntimeBaseDamage;
                data.lawPoints = playerStats.lawPoints;
                data.chaosPoints = playerStats.chaosPoints;
            }

            // 2. Пакуємо поточний квест (якщо він є)
            if (MissionManager.Instance != null && MissionManager.Instance.currentMission != null)
            {
                data.activeMissionID = MissionManager.Instance.currentMission.missionID;
            }
            else
            {
                data.activeMissionID = "";
            }

            // 3. Пакуємо локацію та координати + ХП
            data.currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            GameObject player = GameObject.FindGameObjectWithTag(GameConstants.Tags.Player);

            if (player != null)
            {
                data.posX = player.transform.position.x;
                data.posY = player.transform.position.y;
                data.posZ = player.transform.position.z;

                EntityHealth hpScript = player.GetComponent<EntityHealth>();
                data.currentHealth = hpScript != null ? hpScript.currentHealth : 100;
            }
            else
            {
                // Якщо ми зберігаємось в меню або без об'єкта гравця
                data.posX = 0f;
                data.posY = 0f;
                data.posZ = 0f;
                data.currentHealth = 100;
            }

            // 4. Створюємо резервну копію попереднього робочого збереження (.bak)
            if (File.Exists(SaveFilePath))
            {
                try
                {
                    File.Copy(SaveFilePath, BackupFilePath, true);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[SaveManager] Не вдалося оновити .bak резервну копію: {ex.Message}");
                }
            }

            // 5. Конвертуємо в JSON і зберігаємо в файл
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);

            if (saveNotification != null)
            {
                if (_saveCoroutine != null) StopCoroutine(_saveCoroutine);
                _saveCoroutine = StartCoroutine(ShowSaveNotification());
            }

            Debug.Log($"[SaveManager] Гру збережено успішно! Файл: {SaveFilePath}");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[SaveManager] Критична помилка збереження гри: {ex.Message}\n{ex.StackTrace}");
        }
    }

    // 2. Основний метод завантаження
    public void LoadGame()
    {
        PlayerData data = null;
        bool loaded = false;

        // Спроба 1: читання основного файлу save.json
        if (File.Exists(SaveFilePath))
        {
            try
            {
                string json = File.ReadAllText(SaveFilePath);
                data = JsonUtility.FromJson<PlayerData>(json);
                if (data != null)
                {
                    loaded = true;
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Основний сейв пошкоджено або недоступний: {ex.Message}. Спроба завантажити резервну копію...");
            }
        }

        // Спроба 2: читання резервної копії save.json.bak
        if (!loaded && File.Exists(BackupFilePath))
        {
            try
            {
                string json = File.ReadAllText(BackupFilePath);
                data = JsonUtility.FromJson<PlayerData>(json);
                if (data != null)
                {
                    loaded = true;
                    Debug.Log("[SaveManager] Успішно відновлено гру з резервного файлу (.bak)!");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[SaveManager] Резервна копія також пошкоджена або недоступна: {ex.Message}");
            }
        }

        if (loaded && data != null)
        {
            ApplyLoadedData(data);
        }
        else
        {
            Debug.Log("[SaveManager] Файли збереження не знайдені або пошкоджені. Буде розпочато нову гру.");
        }
    }

    private void ApplyLoadedData(PlayerData data)
    {
        SessionDeadEnemies = data.deadEnemies != null ? new List<string>(data.deadEnemies) : new List<string>();

        // 1. Відновлюємо стати
        if (playerStats != null)
        {
            playerStats.currentCurrency = data.currency;
            playerStats.currentHealGems = data.healGems;
            playerStats.RuntimeBaseDamage = data.baseDamage;
            playerStats.lawPoints = data.lawPoints;
            playerStats.chaosPoints = data.chaosPoints;
        }

        // 2. Відновлюємо справу
        if (MissionManager.Instance != null)
        {
            if (!string.IsNullOrEmpty(data.activeMissionID) && allMissionsDatabase != null)
            {
                bool missionFound = false;
                foreach (var mission in allMissionsDatabase)
                {
                    if (mission != null && mission.missionID == data.activeMissionID)
                    {
                        MissionManager.Instance.currentMission = mission;
                        Debug.Log($"[SaveManager] Справу відновлено: {mission.missionTitle}");
                        missionFound = true;
                        break;
                    }
                }

                if (!missionFound)
                {
                    Debug.LogWarning($"[SaveManager] Справу з ID {data.activeMissionID} не знайдено в базі!");
                    MissionManager.Instance.ClearMission();
                }
            }
            else
            {
                MissionManager.Instance.ClearMission();
            }
        }

        // 3. Відновлюємо координати + ХП
        PlayerController player = FindAnyObjectByType<PlayerController>();
        if (player != null)
        {
            player.ResetStateAfterDeath();
        }

        _loadedPosition = new Vector3(data.posX, data.posY, data.posZ);
        _loadedHealth = data.currentHealth;
        _shouldLoadPosition = true;

        Debug.Log($"[SaveManager] Дані завантажено! Чекаємо переходу в сцену {data.currentScene}, щоб поставити Айвена на {_loadedPosition}");
    }

    // 3. Для кнопки "Грати" в головному меню
    public void OnPlayButtonClicked()
    {
        string targetScene = newGameScene;

        try
        {
            string fileToRead = File.Exists(SaveFilePath) ? SaveFilePath : (File.Exists(BackupFilePath) ? BackupFilePath : null);
            if (fileToRead != null)
            {
                string json = File.ReadAllText(fileToRead);
                PlayerData data = JsonUtility.FromJson<PlayerData>(json);

                if (data != null && !string.IsNullOrEmpty(data.currentScene))
                {
                    targetScene = data.currentScene;
                }

                LoadGame();
                Debug.Log($"[SaveManager] Завантажуємо збережену гру. Сцена: {targetScene}");
            }
            else
            {
                Debug.Log("[SaveManager] Збережень немає. Починаємо нову гру!");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[SaveManager] Помилка запуску гри за збереженням: {ex.Message}. Завантажуємо нову гру.");
            targetScene = newGameScene;
        }

        if (LoadingScreenManager.Instance != null)
        {
            LoadingScreenManager.Instance.LoadScene(targetScene);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(targetScene);
        }
    }

    // 4. Для кнопки "Повторити" на екрані смерті
    public void OnRetryDeathClicked()
    {
        OnPlayButtonClicked();
    }

    // Підписуємося на подію "Сцена завантажена"
    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Відписуємося
    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // 5. Телепортуємо Айвена на збережену позицію після завантаження сцени
    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (_shouldLoadPosition)
        {
            GameObject player = GameObject.FindGameObjectWithTag(GameConstants.Tags.Player);

            if (player != null)
            {
                player.transform.position = _loadedPosition;

                EntityHealth hpScript = player.GetComponent<EntityHealth>();
                if (hpScript != null && _loadedHealth > 0)
                {
                    hpScript.LoadSavedHealth(_loadedHealth);
                }

                Debug.Log("[SaveManager] Айвена успішно телепортовано на збережену позицію з відновленим ХП!");
            }
            else
            {
                Debug.LogWarning("[SaveManager] Сцена завантажилась, але Айвена з тегом 'Player' не знайдено!");
            }

            _shouldLoadPosition = false;
        }
    }

    // Цей тег створює кнопку прямо в меню скрипта в Інспекторі!
    [ContextMenu("Знищити Сейв")]
    public void DeleteSaveFile()
    {
        try
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }
            if (File.Exists(BackupFilePath))
            {
                File.Delete(BackupFilePath);
            }
            Debug.LogWarning("[SaveManager] Файли збереження знищено! Наступний запуск буде як уперше.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[SaveManager] Помилка видалення файлів збереження: {ex.Message}");
        }

        if (playerStats != null)
        {
            playerStats.currentCurrency = 0;
            playerStats.currentHealGems = 0;
            playerStats.lawPoints = 0;
            playerStats.chaosPoints = 0;
        }

        if (SessionDeadEnemies != null)
        {
            SessionDeadEnemies.Clear();
        }

        if (Application.isPlaying && MissionManager.Instance != null)
        {
            MissionManager.Instance.ClearMission();
        }
    }

    private IEnumerator ShowSaveNotification()
    {
        if (saveNotification == null) yield break;

        float fadeTime = 0.5f;
        float showTime = 2.3f;
        float timer = 0f;

        // 1. Плавна поява
        while (timer < fadeTime)
        {
            timer += Time.unscaledDeltaTime;
            saveNotification.alpha = Mathf.Lerp(0f, 1f, timer / fadeTime);
            yield return null;
        }
        saveNotification.alpha = 1f;

        // 2. Висимо на екрані і крутимо годинник
        yield return new WaitForSecondsRealtime(showTime);

        // 3. Плавне зникнення
        timer = 0f;
        while (timer < fadeTime)
        {
            timer += Time.unscaledDeltaTime;
            saveNotification.alpha = Mathf.Lerp(1f, 0f, timer / fadeTime);
            yield return null;
        }
        saveNotification.alpha = 0f;

        _saveCoroutine = null;
    }
}
