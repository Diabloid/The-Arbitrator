using UnityEngine;

/// <summary>
/// Фасад здоров'я сутності на сцені та префабах (зберігає серіалізовані поля і GUID).
/// Делегує специфічну поведінку ролі гравця (PlayerHealthRole) або ворога (EnemyHealthRole).
/// </summary>
public class EntityHealth : HealthBase
{
    [Header("Візуал Блоку (Вороги)")]
    [SerializeField] private GameObject blockSparkPrefab;
    [SerializeField] private Vector2 shieldSparkOffset = new Vector2(0.3f, 0.5f);

    [Header("UI Ворогів (Авто-створення)")]
    public GameObject healthBarPrefab;
    public float healthBarOffset = 1.5f;

    public GameObject BlockSparkPrefab => blockSparkPrefab;
    public Vector2 ShieldSparkOffset => shieldSparkOffset;

    private IHealthRole _role;

    private void Awake()
    {
        EnsureRoleInitialized();
    }

    protected override void OnHealthInitialized()
    {
        EnsureRoleInitialized();
        _role.OnStart();
    }

    protected override bool CanAcceptDamage()
    {
        EnsureRoleInitialized();
        return _role.CanTakeDamage();
    }

    protected override void OnDamageApplied(int damage, bool isCritical)
    {
        _role.OnDamageApplied(damage, isCritical);
    }

    protected override void HandlePostDeath()
    {
        _role.OnDeath();
    }

    private void EnsureRoleInitialized()
    {
        if (_role != null) return;

        PlayerController playerController = GetComponent<PlayerController>();
        _role = playerController != null
            ? (IHealthRole)new PlayerHealthRole(playerController)
            : new EnemyHealthRole();

        _role.Initialize(this);
    }

    // Створення UI для ворогів
    public void CreateFloatingHealthBar()
    {
        GameObject barObj = Instantiate(healthBarPrefab, transform.position, Quaternion.identity);
        barObj.transform.SetParent(transform);
        barObj.transform.localPosition = new Vector3(0, healthBarOffset, 0);

        // Знаходимо компонент і даємо йому посилання на себе
        HealthBar barScript = barObj.GetComponentInChildren<HealthBar>();
        if (barScript != null)
        {
            // Dependency Injection
            barScript.Initialize(this);
        }
    }
}
