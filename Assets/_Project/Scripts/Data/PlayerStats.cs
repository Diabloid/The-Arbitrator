using UnityEngine;
using UnityEngine.Serialization;
using System;

[CreateAssetMenu(fileName = "NewPlayerStats", menuName = "Stats/Player Data")]
public class PlayerStats : CharacterStats
{
    [Header("Економіка (Стартове значення конфігу)")]
    [FormerlySerializedAs("currentCurrency")]
    [SerializeField] private int initialCurrency = 0;

    [Header("Мораль (Стартові значення конфігу)")]
    [FormerlySerializedAs("lawPoints")]
    [SerializeField] private int initialLawPoints = 0;
    [FormerlySerializedAs("chaosPoints")]
    [SerializeField] private int initialChaosPoints = 0;

    [Header("Інвентар (Стартове значення конфігу)")]
    [FormerlySerializedAs("currentHealGems")]
    [SerializeField] private int initialHealGems = 2;
    public int maxHealGems = 3;
    public int healAmount = 20;

    [Header("Звуки UI / Інвентарю")]
    [SerializeField] private AudioClip _inventoryFullSound;

    [Header("Рух")]
    public float jumpForce = 16f;

    [Header("Критичний удар")]
    public float critChance = 20f;
    public float critMultiplier = 2f;

    [Header("Атака з повітря (Plunge)")]
    public int airAttackDamage = 40;
    public float airAttackCooldown = 3f;
    public float plungeSpeed = 25f;
    public float plungeRadius = 1.5f;
    public float impactRecoveryTime = 0.5f;

    [NonSerialized] private PlayerRuntimeState _runtimeState;

    public PlayerRuntimeState RuntimeState
    {
        get
        {
            if (_runtimeState == null)
            {
                _runtimeState = new PlayerRuntimeState();
                _runtimeState.ResetFromConfig(initialCurrency, initialLawPoints, initialChaosPoints, initialHealGems, baseDamage);
            }
            return _runtimeState;
        }
    }

    // Рантайм-обгортки для повної зворотної сумісності без мутації ScriptableObject на диску
    public int currentCurrency
    {
        get => RuntimeState.Currency;
        set => RuntimeState.Currency = value;
    }

    public int lawPoints
    {
        get => RuntimeState.LawPoints;
        set => RuntimeState.LawPoints = value;
    }

    public int chaosPoints
    {
        get => RuntimeState.ChaosPoints;
        set => RuntimeState.ChaosPoints = value;
    }

    public int currentHealGems
    {
        get => RuntimeState.HealGems;
        set => RuntimeState.HealGems = value;
    }

    public int RuntimeBaseDamage
    {
        get => RuntimeState.BaseDamage;
        set => RuntimeState.BaseDamage = value;
    }

    public event Action OnCurrencyChanged;
    public event Action OnHealGemsChanged;
    public event Action OnHealGemFull;
    public event Action OnMoralityChanged;

    private void OnEnable()
    {
        _runtimeState = null;
    }

    // Повертає рантайм-стати до початкових значень конфігу (для нової гри / скидання сейву)
    public void ResetRuntimeState()
    {
        RuntimeState.ResetFromConfig(initialCurrency, initialLawPoints, initialChaosPoints, initialHealGems, baseDamage);

        if (Application.isPlaying)
        {
            OnCurrencyChanged?.Invoke();
            OnHealGemsChanged?.Invoke();
            OnMoralityChanged?.Invoke();
        }
    }

    public void AddCurrency(int amount)
    {
        RuntimeState.Currency += amount;
        if (RuntimeState.Currency < 0) RuntimeState.Currency = 0;
        OnCurrencyChanged?.Invoke();
        Debug.Log($"Гаманець: {RuntimeState.Currency} (+{amount})");
    }

    public void ResetCurrency()
    {
        RuntimeState.Currency = 0;
        OnCurrencyChanged?.Invoke();
    }

    public bool AddHealGem(int amount)
    {
        if (RuntimeState.HealGems >= maxHealGems)
        {
            Debug.Log("Інвентар повний!");
            return false;
        }

        RuntimeState.HealGems = Mathf.Min(RuntimeState.HealGems + amount, maxHealGems);
        OnHealGemsChanged?.Invoke();
        Debug.Log($"Камнів Зцілення: {RuntimeState.HealGems}/{maxHealGems}");
        return true;
    }

    public void TriggerHealGemFull()
    {
        OnHealGemFull?.Invoke();

        if (AudioManager.Instance != null && _inventoryFullSound != null)
        {
            AudioManager.Instance.PlaySFXRandomPitch(_inventoryFullSound, 0.8f, 0.95f, 1.05f);
        }
    }

    public bool UseHealGem()
    {
        if (RuntimeState.HealGems > 0)
        {
            RuntimeState.HealGems--;
            OnHealGemsChanged?.Invoke();
            return true;
        }
        return false;
    }

    public void AddLawPoints(int amount)
    {
        RuntimeState.LawPoints += amount;
        OnMoralityChanged?.Invoke();
        Debug.Log($"<color=blue>[ЛОЯЛЬНІСТЬ]</color> Отримано Порядок: +{amount}. Загалом: {RuntimeState.LawPoints}");
    }

    public void AddChaosPoints(int amount)
    {
        RuntimeState.ChaosPoints += amount;
        OnMoralityChanged?.Invoke();
        Debug.Log($"<color=magenta>[ЗРАДА]</color> Отримано Хаос: +{amount}. Загалом: {RuntimeState.ChaosPoints}");
    }
}
