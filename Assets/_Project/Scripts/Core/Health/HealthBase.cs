using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Базовий абстрактний клас здоров'я (SRP: управління HP, лікуванням, подіями та загальними ефектами).
// Специфічна поведінка гравця або ворога делегується спадкоємцям через шаблонні методи.
public abstract class HealthBase : MonoBehaviour, IDamageable
{
    [Header("Зв'язок зі статами")]
    public CharacterStats stats;

    [Header("Налаштування")]
    public int currentHealth { get; protected set; } // Read-only зовні
    public int MaxHealth => stats != null ? stats.maxHealth : 100;

    [Header("Спец. налаштування")]
    public bool isInvincible = false;
    public bool destroyOnDeath = true;
    public float deathDestroyDelay = 2f;

    public event Action<int, int> OnHealthChanged;
    public event Action OnDeath;
    public event Action<int, bool> OnHit;
    public UnityEvent onDeathEvent;

    [Header("Анімації")]
    public Animator anim;

    [Header("Візуал (Тільки спавн ефектів)")]
    [SerializeField] private GameObject damagePopupPrefab;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color hitColor = Color.red;
    private Color _originalColor;

    [Header("Звуки (Індивідуальні для кожного)")]
    [SerializeField] private AudioClip _hitSound;
    [SerializeField] private AudioClip _deathSound;

    protected virtual void Start()
    {
        int maxHealth = MaxHealth;
        if (currentHealth == 0)
        {
            currentHealth = maxHealth;
        }

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) _originalColor = spriteRenderer.color;

        OnHealthInitialized();

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    protected virtual void OnHealthInitialized() { }

    public void TakeDamage(int damage, bool isCritical = false)
    {
        if (currentHealth <= 0 || isInvincible) return;
        if (!CanAcceptDamage()) return;

        currentHealth -= damage;

        // 1. Сповіщаємо систему
        int maxHealth = MaxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnHit?.Invoke(damage, isCritical);

        // 2. Локальні ефекти
        if (damagePopupPrefab != null) ShowDamagePopup(damage, isCritical);
        if (spriteRenderer != null) StartCoroutine(FlashColor());

        if (AudioManager.Instance != null && _hitSound != null)
        {
            AudioManager.Instance.PlaySFXRandomPitch(_hitSound, 0.7f, 0.85f, 1.15f);
        }

        // Тряска манекена
        HitShake shaker = GetComponentInChildren<HitShake>();
        if (shaker != null)
        {
            shaker.TriggerShake();
        }

        // 3. Рольова реакція на урон (камера гравця, переривання атак ворога, гіперброня тощо)
        OnDamageApplied(damage, isCritical);

        Debug.Log($"{name} отримав {damage}. HP: {currentHealth}");

        if (currentHealth <= 0) Die();
    }

    protected virtual bool CanAcceptDamage() => true;

    protected virtual void OnDamageApplied(int damage, bool isCritical) { }

    protected virtual void Die()
    {
        OnDeath?.Invoke();
        onDeathEvent?.Invoke();
        Debug.Log($"{name} загинув.");

        if (AudioManager.Instance != null && _deathSound != null)
        {
            AudioManager.Instance.PlaySFXRandomPitch(_deathSound, 1.0f, 0.9f, 1.1f);
        }

        if (anim != null) anim.SetTrigger(GameConstants.AnimParams.Death);

        HandlePostDeath();
    }

    protected abstract void HandlePostDeath();

    protected void ShowDamagePopup(int damage, bool isCritical)
    {
        Vector3 spawnPos = transform.position + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 1.5f, 0);
        GameObject popup = Instantiate(damagePopupPrefab, spawnPos, Quaternion.identity);

        DamagePopup popupScript = popup.GetComponent<DamagePopup>();
        if (popupScript != null) popupScript.Setup(damage, isCritical);
    }

    // Метод для завантаження ХП із сейву
    public void LoadSavedHealth(int savedHealth)
    {
        currentHealth = savedHealth;
        int maxHp = MaxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHp);
    }

    public void Heal(int amount)
    {
        int maxHealth = MaxHealth;
        if (currentHealth <= 0 || currentHealth >= maxHealth) return;

        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);

        // Оновлюємо UI
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        Debug.Log($"{name} вилікувався на {amount}. HP: {currentHealth}/{maxHealth}");
    }

    // Метод для примусового встановлення здоров'я
    public void SetHealth(int amount)
    {
        int maxHealth = MaxHealth;
        currentHealth = Mathf.Clamp(amount, 0, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    private IEnumerator FlashColor()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = hitColor;
        yield return new WaitForSeconds(0.1f);
        if (spriteRenderer != null)
        {
            spriteRenderer.color = _originalColor;
        }
    }
}
