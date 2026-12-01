using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;

public class PlayerCombat : MonoBehaviour
{
    [Header("Дані Персонажа")]
    public PlayerStats stats;

    [Header("Налаштування сцени")]
    [SerializeField] private Animator anim;             // Посилання на аніматор
    [SerializeField] private Transform attackPoint;     // Точка атаки
    [SerializeField] public Vector2 attackBoxSize = new Vector2(2f, 1.5f);
    [SerializeField] private LayerMask enemyLayers;     // Шар ворогів
    [SerializeField] private LayerMask obstacleLayer;   // Шар перешкод

    [Header("Ефекти оточення (VFX)")]
    [SerializeField] private GameObject wallSparkPrefab;
    [SerializeField] private LayerMask environmentLayer;

    // Внутрішні змінні
    private float nextAttackTime = 0f;      // Час наступної атаки
    private float lastAirAttackTime = -10f; // Час останньої атаки з повітря
    private bool isPlunging = false;        // Чи зараз ми в стані ривка вниз
    private int comboCount = 0;             // Лічильник комбо
    private int hitCombo = 0;               // Лічильник влучань
    private float lastAttackTime;           // Час останньої атаки
    private int _cachedDamage;
    private float comboResetTime = 1f;

    private PlayerController player;
    private Rigidbody2D _playerRb;
    private PlayerMovementVFX _movementVFX;
    private SpriteRenderer _spriteRenderer;
    private Light2D _playerBackLight;
    private Color _defaultLightColor = Color.white;
    private float _defaultLightIntensity = 3f;
    private bool _isAirAttackOnCooldown = false;
    private Coroutine _plungeReadyCueCoroutine;
    private readonly Collider2D[] _hitEnemiesBuffer = new Collider2D[32];
    private readonly List<Collider2D> _validEnemies = new List<Collider2D>(32);

    void Start()
    {
        player = GetComponent<PlayerController>();
        _playerRb = GetComponent<Rigidbody2D>();
        _movementVFX = GetComponent<PlayerMovementVFX>();
        if (_movementVFX == null) _movementVFX = gameObject.AddComponent<PlayerMovementVFX>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _playerBackLight = GetComponentInChildren<Light2D>();

        if (_playerBackLight != null)
        {
            _defaultLightColor = _playerBackLight.color;
            _defaultLightIntensity = _playerBackLight.intensity;
        }

        if (stats == null)
        {
            Debug.LogError("НЕМАЄ СТАТІВ!");
            stats = ScriptableObject.CreateInstance<PlayerStats>();
        }
    }

    void OnDisable()
    {
        if (_plungeReadyCueCoroutine != null)
        {
            StopCoroutine(_plungeReadyCueCoroutine);
            _plungeReadyCueCoroutine = null;
            RestorePlungeVisualCue(true);
        }
    }

    void Update()
    {
        if (_isAirAttackOnCooldown && Time.time >= lastAirAttackTime + stats.airAttackCooldown)
        {
            _isAirAttackOnCooldown = false;
            if (_plungeReadyCueCoroutine != null) StopCoroutine(_plungeReadyCueCoroutine);
            _plungeReadyCueCoroutine = StartCoroutine(PlungeReadyVisualCue());
        }

        if (player == null || !player.CanControl || player.IsRolling) return;

        // Таймер скидання комбо
        if (Time.time - lastAttackTime > comboResetTime)
        {
            comboCount = 0;
            hitCombo = 0;

            if (player != null)
            {
                player.SetAttackingState(false);
            }
        }

        // Перевірка атаки
        if (Time.time >= nextAttackTime)
        {
            if (Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                Attack();
                nextAttackTime = Time.time + 1f / stats.attackRate;
            }
        }
    }

    void Attack()
    {
        lastAttackTime = Time.time; // Оновлюємо час останньої атаки

        if (player != null)
        {
            player.AutoTurnToEnemy(enemyLayers);
        }

        int currentDamage = stats.RuntimeBaseDamage; // Змінна для фінального урону

        // 1. Логіка атак на землі
        if (player.IsGrounded())
        {
            player.SetAttackingState(true);

            comboCount++;
            if (comboCount > 3) comboCount = 1;

            _cachedDamage = stats.RuntimeBaseDamage;

            anim.SetTrigger(GameConstants.AnimParams.Attack);
            anim.SetInteger(GameConstants.AnimParams.ComboIndex, comboCount);
        }
        // 2. Логіка атак в повітрі
        else
        {
            // Перевіряємо S + ЛКМ
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                // Перевіряємо кулдаун
                if (Time.time >= lastAirAttackTime + stats.airAttackCooldown)
                {
                    StartPlungeAttack();
                }
                else
                {
                    Debug.Log("Атака перезаряджається!");
                    return;
                }
            }
            else
            {
                return;
            }
        }
    }

    // Обробка зіткнення при падінні
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isPlunging) return;

        bool isEnemy = (enemyLayers.value & (1 << collision.gameObject.layer)) > 0;

        if (collision.gameObject.layer == LayerMask.NameToLayer(GameConstants.Layers.Ground) || collision.gameObject.layer == LayerMask.NameToLayer(GameConstants.Layers.BossPlatforms) || isEnemy)
        {
            isPlunging = false;
            StartCoroutine(DoPlungeImpact());
        }
    }

    void StartPlungeAttack()
    {
        anim.SetTrigger(GameConstants.AnimParams.AirAttack);

        player.canMove = false;
        player.SetAttackingState(true);

        // Штовхаємо вниз
        if (_playerRb != null)
        {
            _playerRb.linearVelocity = Vector2.down * stats.plungeSpeed;
        }

        isPlunging = true;
        _isAirAttackOnCooldown = true;
        lastAirAttackTime = Time.time;
        comboCount = 0;
    }

    // Обробка приземлення після ривка вниз
    IEnumerator DoPlungeImpact()
    {
        anim.SetTrigger(GameConstants.AnimParams.Impact);
        isPlunging = false;

        if (_playerRb != null)
        {
            _playerRb.linearVelocity = Vector2.zero;
        }

        Debug.Log("BOOM! Приземлення!");
        if (_movementVFX != null) _movementVFX.EmitPlungeImpactBurst();
        DealDamage(stats.airAttackDamage, new Vector2(stats.plungeRadius * 2.5f, 1f), true);

        yield return new WaitForSeconds(stats.impactRecoveryTime);

        player.canMove = true;
        player.SetAttackingState(false);
    }

    void DealDamage(int damage, Vector2 boxSize, bool isPlunge = false)
    {
        // Центр удару: для Plunge симетрично від ніг гравця, для звичайної атаки — в AttackPoint
        Vector2 point = (isPlunge || attackPoint == null) ? (Vector2)transform.position : (Vector2)attackPoint.position;

        Collider2D wallHit = Physics2D.OverlapBox(point, boxSize, 0f, environmentLayer);
        if (wallHit != null && wallSparkPrefab != null)
        {
            Vector2 sparkPoint = wallHit.ClosestPoint(point);

            Instantiate(wallSparkPrefab, sparkPoint, Quaternion.identity);

            CinemachineShake.Instance?.ShakeCamera(1f, 0.1f);
        }

        ContactFilter2D enemyFilter = new ContactFilter2D
        {
            useLayerMask = true,
            layerMask = enemyLayers,
            useTriggers = Physics2D.queriesHitTriggers
        };
        int hitCount = Physics2D.OverlapBox(point, boxSize, 0f, enemyFilter, _hitEnemiesBuffer);

        // 1. Фільтруємо ворогів за стінами
        _validEnemies.Clear();

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D enemy = _hitEnemiesBuffer[i];
            Vector2 playerPos = (Vector2)transform.position + Vector2.up * 0.5f;
            Vector2 enemyPos = (Vector2)enemy.transform.position + Vector2.up * 0.5f;

            // Пускаємо промінь від гравця до ворога
            RaycastHit2D lineHit = Physics2D.Linecast(playerPos, enemyPos, obstacleLayer);

            if (lineHit.collider != null)
            {
                Debug.DrawLine(playerPos, lineHit.point, Color.red, 2f);
                Debug.Log($"Стіна заблокувала удар по {enemy.name}!");
                continue; // Пропускаємо цього ворога
            }

            // Додаємо в список
            Debug.DrawLine(playerPos, enemyPos, Color.green, 2f);
            _validEnemies.Add(enemy);
        }

        // 2. Логіка комбо та критів
        int finalBaseDamage = damage;

        if (_validEnemies.Count > 0)
        {
            if (player.isLunging) player.StopLunge();
            hitCombo++;

            int bonusDamage = 0;
            if (hitCombo <= 3)
            {
                bonusDamage = (hitCombo - 1) * 5;
            }
            else
            {
                bonusDamage = 10 + (hitCombo - 3) * 1;
            }

            if (bonusDamage < 0) bonusDamage = 0;
            finalBaseDamage += bonusDamage;

            Debug.Log($"Влучання! HitCombo: {hitCombo}, Бонус: +{bonusDamage}");
        }
        else
        {
            hitCombo = 0;
            Debug.Log("Промах! Комбо скинуто.");
        }

        // 3. Наносимо урон
        for (int i = 0; i < _validEnemies.Count; i++)
        {
            Collider2D enemy = _validEnemies[i];
            IDamageable damageable = enemy.GetComponent<IDamageable>();
            if (damageable != null)
            {
                int finalDamage = finalBaseDamage;
                bool isCrit = false;

                if (Random.Range(0f, 100f) <= stats.critChance)
                {
                    finalDamage = Mathf.RoundToInt(finalBaseDamage * stats.critMultiplier);
                    isCrit = true;
                    Debug.Log($"<color=orange>CRITICAL HIT! {finalDamage}</color>");
                }

                damageable.TakeDamage(finalDamage, isCrit);
            }
        }

        if (isPlunge)
        {
            CinemachineShake.Instance?.ShakeCamera(2.5f, 0.14f);
        }

        _validEnemies.Clear();
    }

    // Беззвучний візуальний сигнал готовності Plunge Attack (м'який крижаний спалах світла й спрайта)
    private IEnumerator PlungeReadyVisualCue()
    {
        const float cueDuration = 0.22f;
        Color glintColor = new Color(0.55f, 0.92f, 1f, 1f);
        float peakIntensity = _defaultLightIntensity + 2.5f;

        bool canTintSprite = _spriteRenderer != null && _spriteRenderer.color.r > 0.9f && _spriteRenderer.color.g > 0.9f;
        float elapsed = 0f;

        while (elapsed < cueDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / cueDuration);
            float pulse = Mathf.Sin(t * Mathf.PI);

            if (_playerBackLight != null)
            {
                _playerBackLight.color = Color.Lerp(_defaultLightColor, glintColor, pulse);
                _playerBackLight.intensity = Mathf.Lerp(_defaultLightIntensity, peakIntensity, pulse);
            }

            if (canTintSprite && _spriteRenderer != null)
            {
                if (_spriteRenderer.color.r > 0.9f && _spriteRenderer.color.g < 0.2f)
                {
                    canTintSprite = false;
                }
                else
                {
                    _spriteRenderer.color = Color.Lerp(Color.white, glintColor, pulse);
                }
            }

            yield return null;
        }

        RestorePlungeVisualCue(canTintSprite);
        _plungeReadyCueCoroutine = null;
    }

    private void RestorePlungeVisualCue(bool restoreSprite)
    {
        if (_playerBackLight != null)
        {
            _playerBackLight.color = _defaultLightColor;
            _playerBackLight.intensity = _defaultLightIntensity;
        }

        if (restoreSprite && _spriteRenderer != null)
        {
            if (!(_spriteRenderer.color.r > 0.9f && _spriteRenderer.color.g < 0.2f))
            {
                _spriteRenderer.color = Color.white;
            }
        }
    }

    public void AnimationEvent_EndAttack()
    {
        player.SetAttackingState(false);
    }

    public void AnimationEvent_Strike()
    {
        DealDamage(_cachedDamage, attackBoxSize);
    }

    public void AnimationEvent_Lunge(float dashForce)
    {
        player.StartLunge(dashForce, 0.2f);
    }

    // Візуалізація зони атаки в редакторі
    void OnDrawGizmosSelected()
    {
        // Малюємо радіус атаки (червоним)
        if (attackPoint == null || stats == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(attackPoint.position, attackBoxSize);

        // Малюємо радіус Plunge (синім)
        Gizmos.color = Color.blue;
        Gizmos.DrawWireCube(transform.position, new Vector3(3f, 1f, 0f));
    }
}