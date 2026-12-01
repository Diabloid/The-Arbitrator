using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class MauriceBoss : MonoBehaviour
{
    // Всі фази боса
    public enum BossPhase
    {
        Scout = 0,       // Фаза 1: Розвідка (100% ХП)
        Knockback = 1,   // Фаза 2: Відштовхування (99% - 50% ХП)
        Shield = 2,      // Фаза 3: Щит (50% ХП)
        Stunned = 3,     // Фаза 4: Оглушення (Кристали знищено)
        LastBreath = 4,  // Фаза 5: Останній подих (Після оглушення)
        Defeated = 5     // Чекає на діалог (1% ХП)
    }

    [Header("Левітація Боса")]
    [SerializeField] private float floatAmplitude = 0.3f;
    [SerializeField] private float floatSpeed = 2f;
    private float _baseYPos;

    [Header("Поточний стан")]
    public BossPhase currentPhase = BossPhase.Scout;
    [SerializeField] private BossHealthUI bossHealthUI;

    [Header("Фаза 1: Розвідка")]
    [SerializeField] private GameObject skeletonPrefab;      // Префаб звичайного скелета
    [SerializeField] private GameObject explosionPrefab;     // Префаб вибуху
    [SerializeField] private AudioClip teleportSound;        // Звук телепортації
    [SerializeField] private Transform[] bossTeleportPoints; // Точки телепорту боса
    [SerializeField] private Transform[] skeletonSpawnPoints;// Точки спавну скелетів
    [SerializeField] private float teleportInterval = 3.5f;  // Як часто стрибає
    [SerializeField] private float explosionInterval = 2.5f; // Як часто спамить вибухи
    [SerializeField] private int initialSkeletonsCount = 2;  // Скільки скелетів на старті
    [SerializeField] private float explosionYOffset = 0.5f;  // Зміщення для вибуху
    [SerializeField] private GameObject teleportVFXPrefab;   // Префаб ефекту телепортації
    [SerializeField] private float startDelay = 1.5f;        // Затримка перед початком бою

    [Header("Фаза 2: Відштовхування")]
    [SerializeField] private float phase2ExplosionInterval = 2.0f;
    [SerializeField] private float knockbackRadius = 3.5f;         // Радіус вибухової хвилі
    [SerializeField] private int knockbackDamage = 15;             // Урон від хвилі
    [SerializeField] private float knockbackForce = 12f;           // Сила відкидання
    [SerializeField] private float knockbackCooldown = 4.0f;       // Захист від спаму відкиданням
    [SerializeField] private GameObject knockbackVFXPrefab;        // Візуал вибухової хвилі навколо боса
    [SerializeField] private int phase2SkeletonsCount = 3;         // Скільки скелетів спавнити після відштовхування
    [SerializeField] private int bossPatienceHits = 3;             // Скільки ударів терпить бос
    [SerializeField] private string flightLayerName = "PlayerFlight"; // Шар для польоту

    [Header("Фаза 3: Щит")]
    [SerializeField] private Transform phase3CenterPoint;    // Точка, де він зупиняється
    [SerializeField] private GameObject shieldVFX;           // Візуал щита
    [SerializeField] private GameObject crystalPrefab;       // Префаб кристала
    [SerializeField] private Transform[] crystalSpawnPoints; // 4 точки для кристалів
    [SerializeField] private float phase3ExplosionInterval = 1.5f;

    [Header("Фаза 4: Оглушення")]
    [SerializeField] private float stunDuration = 6f;        // Скільки секунд бос в стані оглушення
    [SerializeField] private LayerMask groundLayer;          // Вкажемо шар землі
    [SerializeField] private float fallSpeed = 8f;           // Швидкість падіння

    [Header("Фаза 5: Останній подих")]
    [SerializeField] private float phase5ExplosionInterval = 2.5f; // Час між серіями вибухів
    [SerializeField] private int burstExplosionCount = 3;          // Скільки вибухів у серії
    [SerializeField] private float burstExplosionDelay = 0.5f;     // Інтервал між вибухами в серії
    [SerializeField] private float phase5KnockbackForce = 25f;     // Сила фінального мега-відкидання
    [SerializeField] private float phase5KnockbackRadius = 5f;     // Радіус мега-відкидання
    [SerializeField] private GameObject tankSkeletonPrefab;        // Префаб скелета танка
    [SerializeField] private int phase5NormalSkeletons = 3;        // Скільки звичайних скелетів

    [Header("Фінал (Діалог)")]
    [SerializeField] private Transform defeatTeleportPoint;        // Точка, куди він телепортується для діалогу
    [SerializeField] private NPCInteract interactComponent;        // Компонент діалогу
    [SerializeField] private PlayerStats playerStats;              // Посилання на стати гравця для оновлення

    private EntityHealth _health;
    private Transform _playerTransform;

    // Внутрішні змінні
    private float _teleportTimer;
    private float _explosionTimer;
    private bool _isActionLocked = false;
    private Coroutine _startFightCoroutine;
    private Coroutine _currentTeleportCoroutine;
    private Coroutine _phase3SetupCoroutine;
    private Coroutine _fallCoroutine;
    private Coroutine _riseCoroutine;
    private Coroutine _delayedExplosionCoroutine;
    private Coroutine _burstExplosionCoroutine;
    private readonly List<Coroutine> _spawnCoroutines = new List<Coroutine>();
    private Coroutine _playerStunCoroutine;
    private int _cachedPlayerOriginalLayer = -1;
    private PlayerController _stunnedPlayerController;
    private EntityHealth _stunnedPlayerHealth;
    private bool _isFightStarted = false;
    private SpriteRenderer _bossSprite;
    private bool _isLevitating = true;
    private float _originalBaseY;

    private readonly List<EntityHealth> _activeMinions = new List<EntityHealth>();
    private readonly List<EntityHealth> _activeCrystals = new List<EntityHealth>();

    private Dictionary<BossPhase, IBossPhaseState> _states;
    private IBossPhaseState _currentState;

    // Публічні властивості для класів фаз (IBossPhaseState)
    public EntityHealth Health => _health;
    public bool IsActionLocked => _isActionLocked;
    public float ExplosionInterval => explosionInterval;
    public float Phase2ExplosionInterval => phase2ExplosionInterval;
    public float KnockbackCooldown => knockbackCooldown;
    public int Phase2SkeletonsCount => phase2SkeletonsCount;
    public int BossPatienceHits => bossPatienceHits;
    public float Phase3ExplosionInterval => phase3ExplosionInterval;
    public float StunDuration => stunDuration;

    private void Awake()
    {
        _states = new Dictionary<BossPhase, IBossPhaseState>
        {
            { BossPhase.Scout, new MauricePhaseScout() },
            { BossPhase.Knockback, new MauricePhaseKnockback() },
            { BossPhase.Shield, new MauricePhaseShield() },
            { BossPhase.Stunned, new MauricePhaseStunned() },
            { BossPhase.LastBreath, new MauricePhaseLastBreath() },
            { BossPhase.Defeated, new MauricePhaseDefeated() }
        };
    }

    private void Start()
    {
        _baseYPos = transform.position.y;
        _health = GetComponent<EntityHealth>();

        GameObject playerObj = GameObject.FindGameObjectWithTag(GameConstants.Tags.Player);
        if (playerObj != null) _playerTransform = playerObj.transform;

        if (_health != null)
        {
            _health.OnHit += HandleHit;
        }

        if (interactComponent != null) interactComponent.enabled = false;

        _currentState = _states.TryGetValue(currentPhase, out IBossPhaseState initialState)
            ? initialState
            : _states[BossPhase.Scout];

        _startFightCoroutine = StartCoroutine(StartFightRoutine());
    }

    private void Update()
    {
        if (!_isFightStarted) return;
        if (_health != null && _health.currentHealth <= 0) return;

        if (!_isActionLocked && _isLevitating)
        {
            float newY = _baseYPos + Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
            transform.position = new Vector3(transform.position.x, newY, transform.position.z);
        }

        // МАШИНА СТАНІВ (State Pattern)
        _currentState?.UpdateState(this);
    }

    private IEnumerator StartFightRoutine()
    {
        yield return new WaitForSeconds(startDelay);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (BossArenaTrigger.Instance != null)
        {
            BossArenaTrigger.Instance.IgnitePhaseSkull((int)currentPhase);
        }

        _teleportTimer = teleportInterval;
        _explosionTimer = explosionInterval;
        SpawnSkeletons(initialSkeletonsCount);

        _isFightStarted = true;
    }

    // ЗАГАЛЬНІ ДОПОМІЖНІ МЕТОДИ ДЛЯ СТАНІВ
    public void SetExplosionTimer(float interval)
    {
        _explosionTimer = interval;
    }

    public void TickExplosionTimer(float resetInterval)
    {
        _explosionTimer -= Time.deltaTime;
        if (_explosionTimer <= 0)
        {
            SpawnExplosionUnderPlayer();
            _explosionTimer = resetInterval;
        }
    }

    public void TickTeleportTimer()
    {
        _teleportTimer -= Time.deltaTime;
        if (_teleportTimer <= 0)
        {
            StopManagedCoroutine(ref _currentTeleportCoroutine);
            _currentTeleportCoroutine = StartCoroutine(TeleportRoutine());
            _teleportTimer = teleportInterval;
        }
    }

    public void TickBurstExplosionTimer()
    {
        _explosionTimer -= Time.deltaTime;
        if (_explosionTimer <= 0)
        {
            StopManagedCoroutine(ref _burstExplosionCoroutine);
            _burstExplosionCoroutine = StartCoroutine(BurstExplosionRoutine());
            _explosionTimer = phase5ExplosionInterval;
        }
    }

    public void ShowHealthUI()
    {
        if (bossHealthUI != null) bossHealthUI.ShowUI();
    }

    // ЛОГІКА СПАВНУ ТА ТЕЛЕПОРТІВ
    public void SpawnSkeletons(int count)
    {
        if (currentPhase == BossPhase.Defeated) return;

        Debug.Log($"<color=orange>Моріс призиває {count} міньйонів!</color>");

        if (_health.anim != null) _health.anim.SetTrigger(GameConstants.AnimParams.CastSummon);

        List<Transform> availablePoints = new List<Transform>(skeletonSpawnPoints);

        for (int i = 0; i < count; i++)
        {
            if (availablePoints.Count > 0 && skeletonPrefab != null)
            {
                int randIndex = Random.Range(0, availablePoints.Count);
                Transform chosenPoint = availablePoints[randIndex];
                availablePoints.RemoveAt(randIndex);

                _spawnCoroutines.Add(StartCoroutine(SpawnSkeletonRoutine(chosenPoint.position)));
            }
        }
    }

    private IEnumerator SpawnSkeletonRoutine(Vector3 spawnPos)
    {
        // Затримка під анімацію Моріса
        yield return new WaitForSeconds(0.5f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (teleportVFXPrefab != null)
        {
            Vector3 vfxPos = spawnPos - new Vector3(0, 0.8f, 0);
            GameObject vfx = Instantiate(teleportVFXPrefab, vfxPos, Quaternion.identity);
            vfx.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        }

        yield return new WaitForSeconds(0.4f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (skeletonPrefab != null)
        {
            GameObject minion = Instantiate(skeletonPrefab, spawnPos, Quaternion.identity);
            EntityHealth minionHealth = minion.GetComponent<EntityHealth>();
            if (minionHealth != null) _activeMinions.Add(minionHealth);
        }
    }

    private void SpawnExplosionUnderPlayer()
    {
        if (currentPhase == BossPhase.Defeated || _playerTransform == null || explosionPrefab == null) return;

        if (_health.anim != null) _health.anim.SetTrigger(GameConstants.AnimParams.CastAttack);

        StopManagedCoroutine(ref _delayedExplosionCoroutine);
        _delayedExplosionCoroutine = StartCoroutine(DelayedExplosionSpawn());
    }

    private IEnumerator DelayedExplosionSpawn()
    {
        // Чекаємо 0.4 секунд (поки Моріс замахується)
        yield return new WaitForSeconds(0.4f);

        if (_playerTransform == null || currentPhase == BossPhase.Defeated) yield break;

        Vector3 spawnPos = _playerTransform.position + new Vector3(0, explosionYOffset, 0);
        Instantiate(explosionPrefab, spawnPos, Quaternion.identity);
        _delayedExplosionCoroutine = null;
    }

    private IEnumerator TeleportRoutine()
    {
        _isActionLocked = true; // Блокуємо всі дії

        PlayTeleportEffect(transform.position);
        if (_bossSprite != null) _bossSprite.enabled = false;

        yield return new WaitForSeconds(0.5f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (bossTeleportPoints.Length > 0)
        {
            Transform targetPoint = bossTeleportPoints[Random.Range(0, bossTeleportPoints.Length)];
            int attempts = 0;
            while (Vector2.Distance(transform.position, targetPoint.position) < 1f && attempts < 10)
            {
                targetPoint = bossTeleportPoints[Random.Range(0, bossTeleportPoints.Length)];
                attempts++;
            }

            transform.position = targetPoint.position;
            _baseYPos = transform.position.y;
            FlipTowardsPlayer();
        }

        PlayTeleportEffect(transform.position);

        // Чекаємо, поки програється поява
        yield return new WaitForSeconds(0.5f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (_bossSprite != null) _bossSprite.enabled = true;

        _explosionTimer = Mathf.Max(_explosionTimer, 1.0f);
        _teleportTimer = teleportInterval;

        _isActionLocked = false; // Розблоковуємо Моріса
        _currentTeleportCoroutine = null;
    }

    // ФАЗА 2: ВІДШТОВХУВАННЯ
    public void CastKnockback()
    {
        Debug.Log("<color=cyan>Моріс кастує ВІДШТОВХУВАННЯ!</color>");

        if (_health.anim != null) _health.anim.SetTrigger(GameConstants.AnimParams.CastSummon);
        if (knockbackVFXPrefab != null) Instantiate(knockbackVFXPrefab, transform.position, Quaternion.identity);
        CinemachineShake.Instance?.ShakeCamera(3.0f, 0.18f);

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, knockbackRadius);
        foreach (var hit in hits)
        {
            if (hit.CompareTag(GameConstants.Tags.Player))
            {
                ApplyKnockbackToPlayer(hit, knockbackDamage, knockbackForce, 1.5f, true);
            }
        }
    }

    private void ApplyKnockbackToPlayer(Collider2D playerCollider, int damage, float force, float stunDuration, bool switchToFlightLayer)
    {
        EntityHealth playerHealth = playerCollider.GetComponent<EntityHealth>();
        if (playerHealth != null)
        {
            playerHealth.TakeDamage(damage);
            if (playerHealth.currentHealth <= 0) return;
        }

        Rigidbody2D rb = playerCollider.GetComponent<Rigidbody2D>();
        PlayerController pc = playerCollider.GetComponent<PlayerController>();
        if (rb == null || pc == null) return;

        if (rb.bodyType != RigidbodyType2D.Static)
        {
            rb.linearVelocity = Vector2.zero;
            float pushDirX = playerCollider.transform.position.x > transform.position.x ? 1f : -1f;
            rb.AddForce(new Vector2(pushDirX, 0f) * force, ForceMode2D.Impulse);
        }

        // Кешуємо реальний початковий шар гравця лише якщо він ще не в стані оглушення
        if (_cachedPlayerOriginalLayer == -1)
        {
            _cachedPlayerOriginalLayer = playerCollider.gameObject.layer;
        }

        if (switchToFlightLayer)
        {
            int flightLayerIndex = LayerMask.NameToLayer(flightLayerName);
            if (flightLayerIndex != -1)
            {
                playerCollider.gameObject.layer = flightLayerIndex;
            }
        }

        StopManagedCoroutine(ref _playerStunCoroutine);
        _playerStunCoroutine = StartCoroutine(StunPlayerRoutine(pc, playerHealth, stunDuration));
    }

    private IEnumerator StunPlayerRoutine(PlayerController pc, EntityHealth pHealth, float duration)
    {
        _stunnedPlayerController = pc;
        _stunnedPlayerHealth = pHealth;

        pc.canMove = false;
        if (pHealth != null) pHealth.isInvincible = true;

        yield return new WaitForSeconds(duration);

        RestoreStunnedPlayer();
        _playerStunCoroutine = null;
    }

    private void RestoreStunnedPlayer()
    {
        if (_stunnedPlayerController != null)
        {
            if (_cachedPlayerOriginalLayer != -1)
            {
                _stunnedPlayerController.gameObject.layer = _cachedPlayerOriginalLayer;
            }

            if (_stunnedPlayerHealth == null || _stunnedPlayerHealth.currentHealth > 0)
            {
                _stunnedPlayerController.canMove = true;
            }
        }

        if (_stunnedPlayerHealth != null)
        {
            _stunnedPlayerHealth.isInvincible = false;
        }

        _cachedPlayerOriginalLayer = -1;
        _stunnedPlayerController = null;
        _stunnedPlayerHealth = null;
    }

    // ФАЗА 3: ЩИТ
    public void StartPhase3Setup()
    {
        StopManagedCoroutine(ref _phase3SetupCoroutine);
        _phase3SetupCoroutine = StartCoroutine(Phase3SetupRoutine());
    }

    private IEnumerator Phase3SetupRoutine()
    {
        _isActionLocked = true;

        // 1. Телепорт у центр
        PlayTeleportEffect(transform.position);
        if (_bossSprite != null) _bossSprite.enabled = false;

        yield return new WaitForSeconds(0.5f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (phase3CenterPoint != null)
        {
            transform.position = phase3CenterPoint.position;
            _baseYPos = transform.position.y;
            FlipTowardsPlayer();
        }

        PlayTeleportEffect(transform.position);
        yield return new WaitForSeconds(0.5f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (_bossSprite != null) _bossSprite.enabled = true;

        Rigidbody2D rb2 = GetComponent<Rigidbody2D>();
        if (rb2 != null) rb2.constraints = RigidbodyConstraints2D.FreezeAll;

        // 2. Вмикаємо щит
        if (shieldVFX != null) shieldVFX.SetActive(true);
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 3.5f);
        foreach (var hit in hits)
        {
            if (hit.CompareTag(GameConstants.Tags.Player))
            {
                Rigidbody2D rb = hit.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    float pushDirX = hit.transform.position.x > transform.position.x ? 1f : -1f;
                    Vector2 pushVector = new Vector2(pushDirX, 0.5f).normalized;

                    rb.linearVelocity = Vector2.zero;
                    rb.AddForce(pushVector * 15f, ForceMode2D.Impulse);
                }
            }
        }

        // 3. Анімація касту та спавн кристалів
        Debug.Log("<color=cyan>Моріс піднімає АБСОЛЮТНИЙ ЩИТ!</color>");
        if (_health.anim != null) _health.anim.SetTrigger(GameConstants.AnimParams.CastCrystal);

        _activeCrystals.Clear();
        foreach (Transform pt in crystalSpawnPoints)
        {
            PlayTeleportEffect(pt.position);
            if (crystalPrefab != null)
            {
                GameObject crystal = Instantiate(crystalPrefab, pt.position, Quaternion.identity);
                EntityHealth crystalHealth = crystal.GetComponent<EntityHealth>();
                if (crystalHealth != null) _activeCrystals.Add(crystalHealth);
            }
        }

        _explosionTimer = phase3ExplosionInterval;
        _isActionLocked = false;
    }

    public bool AreCrystalsDead()
    {
        for (int i = _activeCrystals.Count - 1; i >= 0; i--)
        {
            EntityHealth crystal = _activeCrystals[i];
            if (crystal == null || crystal.currentHealth <= 0)
            {
                _activeCrystals.RemoveAt(i);
            }
        }

        return _activeCrystals.Count == 0;
    }

    public void BreakShieldAndStun()
    {
        if (shieldVFX != null) shieldVFX.SetActive(false);
        _health.isInvincible = false;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        ChangePhase(BossPhase.Stunned);
    }

    // ФАЗА 4: ОГЛУШЕННЯ
    public void StartFallToGround()
    {
        StopManagedCoroutine(ref _riseCoroutine);
        StopManagedCoroutine(ref _fallCoroutine);
        _fallCoroutine = StartCoroutine(FallToGroundRoutine());
    }

    private IEnumerator FallToGroundRoutine()
    {
        _isLevitating = false;
        _originalBaseY = _baseYPos;
        Collider2D col = GetComponent<Collider2D>();

        while (col != null && !col.IsTouchingLayers(groundLayer) && currentPhase != BossPhase.Defeated)
        {
            transform.Translate(Vector3.down * fallSpeed * Time.deltaTime);
            yield return null;
        }

        _fallCoroutine = null;
    }

    // ФАЗА 5: ОСТАННІЙ ПОДИХ
    public void StartRiseToAir()
    {
        StopManagedCoroutine(ref _fallCoroutine);
        StopManagedCoroutine(ref _riseCoroutine);
        _riseCoroutine = StartCoroutine(RiseToAirRoutine());
    }

    private IEnumerator RiseToAirRoutine()
    {
        while (transform.position.y < _originalBaseY && currentPhase != BossPhase.Defeated)
        {
            transform.Translate(Vector3.up * fallSpeed * Time.deltaTime);
            yield return null;
        }

        if (currentPhase == BossPhase.Defeated) yield break;

        transform.position = new Vector3(transform.position.x, _originalBaseY, transform.position.z);
        _baseYPos = _originalBaseY;
        _isLevitating = true;

        // СТАРТ ФАЗИ 5
        CastMegaKnockback();
        SpawnFinalArmy();
        _explosionTimer = phase5ExplosionInterval;
        _teleportTimer = teleportInterval;
        _riseCoroutine = null;
    }

    private void CastMegaKnockback()
    {
        Debug.Log("<color=red>Моріс лютує! МЕГА-ВІДШТОВХУВАННЯ!</color>");

        if (_health.anim != null) _health.anim.SetTrigger(GameConstants.AnimParams.CastSummon);

        if (knockbackVFXPrefab != null)
        {
            GameObject vfx = Instantiate(knockbackVFXPrefab, transform.position, Quaternion.identity);
            vfx.transform.localScale = new Vector3(2f, 2f, 1f);
        }
        CinemachineShake.Instance?.ShakeCamera(5.5f, 0.28f);

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, phase5KnockbackRadius);
        foreach (var hit in hits)
        {
            if (hit.CompareTag(GameConstants.Tags.Player))
            {
                ApplyKnockbackToPlayer(hit, knockbackDamage * 2, phase5KnockbackForce, 2f, false);
            }
        }
    }

    private void SpawnFinalArmy()
    {
        if (currentPhase == BossPhase.Defeated) return;

        SpawnSkeletons(phase5NormalSkeletons);

        if (tankSkeletonPrefab != null && skeletonSpawnPoints.Length > 0)
        {
            Transform spawnPoint = skeletonSpawnPoints[Random.Range(0, skeletonSpawnPoints.Length)];
            _spawnCoroutines.Add(StartCoroutine(SpawnSingleEntityRoutine(tankSkeletonPrefab, spawnPoint.position)));
        }
    }

    private IEnumerator SpawnSingleEntityRoutine(GameObject prefab, Vector3 spawnPos)
    {
        yield return new WaitForSeconds(0.5f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (teleportVFXPrefab != null) Instantiate(teleportVFXPrefab, spawnPos - new Vector3(0, 0.8f, 0), Quaternion.identity);
        yield return new WaitForSeconds(0.4f);
        if (currentPhase == BossPhase.Defeated) yield break;

        if (prefab != null)
        {
            GameObject spawnedEntity = Instantiate(prefab, spawnPos, Quaternion.identity);
            EntityHealth entityHealth = spawnedEntity.GetComponent<EntityHealth>();
            if (entityHealth != null) _activeMinions.Add(entityHealth);
        }
    }

    private IEnumerator BurstExplosionRoutine()
    {
        if (currentPhase == BossPhase.Defeated) yield break;

        if (_health.anim != null) _health.anim.SetTrigger(GameConstants.AnimParams.CastAttack);
        yield return new WaitForSeconds(0.4f);

        for (int i = 0; i < burstExplosionCount; i++)
        {
            if (_playerTransform == null || currentPhase == BossPhase.Defeated) yield break;

            Vector3 spawnPos = _playerTransform.position + new Vector3(0, explosionYOffset, 0);
            Instantiate(explosionPrefab, spawnPos, Quaternion.identity);

            yield return new WaitForSeconds(burstExplosionDelay);
        }

        _burstExplosionCoroutine = null;
    }

    // ФІНАЛ: ПОРАЗКА
    public void EnterDefeatedState()
    {
        _isActionLocked = true;
        _isLevitating = false;

        KillAllSkeletons();

        if (BossArenaTrigger.Instance != null) BossArenaTrigger.Instance.RestoreArenaAfterFight();

        if (defeatTeleportPoint != null)
        {
            transform.position = defeatTeleportPoint.position;
        }

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        gameObject.layer = LayerMask.NameToLayer(GameConstants.Layers.Interactable);
        if (interactComponent != null) interactComponent.enabled = true;
    }

    // ДОПОМІЖНІ МЕТОДИ
    public void FlipTowardsPlayer()
    {
        if (_playerTransform == null) return;

        float facingDir = _playerTransform.position.x > transform.position.x ? 1 : -1;
        Vector3 newScale = transform.localScale;
        newScale.x = Mathf.Abs(newScale.x) * facingDir;
        transform.localScale = newScale;
    }

    public void KillAllSkeletons()
    {
        for (int i = _activeMinions.Count - 1; i >= 0; i--)
        {
            EntityHealth minion = _activeMinions[i];
            if (minion != null && minion.currentHealth > 0)
            {
                minion.TakeDamage(9999);
            }
        }
        _activeMinions.Clear();
    }

    public bool AreSkeletonsDead()
    {
        for (int i = _activeMinions.Count - 1; i >= 0; i--)
        {
            EntityHealth minion = _activeMinions[i];
            if (minion == null || minion.currentHealth <= 0)
            {
                _activeMinions.RemoveAt(i);
            }
        }

        return _activeMinions.Count == 0;
    }

    private void PlayTeleportEffect(Vector3 spawnPosition)
    {
        if (teleportVFXPrefab != null)
        {
            Instantiate(teleportVFXPrefab, spawnPosition, Quaternion.identity);
        }
    }

    // ОБРОБКА УРОНУ ТА ЗМІНА ФАЗ
    private void HandleHit(int damage, bool isCritical)
    {
        if (_health == null) return;
        _currentState?.OnBossHit(this, damage, isCritical);
    }

    // Спільна перевірка порогу 1% HP для станів, у яких бос вразливий до фінального удару
    public bool TryTriggerDefeat()
    {
        if (_health == null || currentPhase == BossPhase.Defeated) return false;

        int maxHp = _health.MaxHealth;
        float hpPercent = (float)_health.currentHealth / maxHp;

        // ТРЮК З 1%: перехоплюємо летальний урон і переводимо в діалогову фазу
        if (hpPercent <= 0.02f || _health.currentHealth <= 1)
        {
            int onePercent = Mathf.Max(1, Mathf.RoundToInt(maxHp * 0.01f));
            _health.SetHealth(onePercent);
            _health.isInvincible = true;

            ChangePhase(BossPhase.Defeated);
            return true;
        }

        return false;
    }

    public void ChangePhase(BossPhase newPhase)
    {
        if (currentPhase == newPhase) return;

        _currentState?.ExitState(this);

        StopManagedCoroutine(ref _currentTeleportCoroutine);
        if (newPhase == BossPhase.Defeated)
        {
            StopCombatCoroutines();
        }

        _isActionLocked = false;

        currentPhase = newPhase;
        Debug.Log($"<color=orange>Моріс переходить у фазу: {newPhase}!</color>");

        if (BossArenaTrigger.Instance != null)
        {
            BossArenaTrigger.Instance.IgnitePhaseSkull((int)newPhase);
        }

        _currentState = _states[newPhase];
        _currentState.EnterState(this);
    }

    private void StopCombatCoroutines()
    {
        StopManagedCoroutine(ref _startFightCoroutine);
        StopManagedCoroutine(ref _phase3SetupCoroutine);
        StopManagedCoroutine(ref _fallCoroutine);
        StopManagedCoroutine(ref _riseCoroutine);
        StopManagedCoroutine(ref _delayedExplosionCoroutine);
        StopManagedCoroutine(ref _burstExplosionCoroutine);

        for (int i = 0; i < _spawnCoroutines.Count; i++)
        {
            if (_spawnCoroutines[i] != null)
            {
                StopCoroutine(_spawnCoroutines[i]);
            }
        }
        _spawnCoroutines.Clear();
    }

    private void StopManagedCoroutine(ref Coroutine coroutineRef)
    {
        if (coroutineRef != null)
        {
            StopCoroutine(coroutineRef);
            coroutineRef = null;
        }
    }

    // МЕТОДИ ДЛЯ ФІНАЛЬНОГО ДІАЛОГУ (ВИБОРИ)
    public void SpareBoss()
    {
        Debug.Log("<color=green>Гравець обрав: ПОМИЛУВАТИ.</color>");
        if (playerStats != null) playerStats.AddChaosPoints(1);
        StartCoroutine(SpareRoutine());
    }

    private IEnumerator SpareRoutine()
    {
        PlayTeleportEffect(transform.position);

        if (_bossSprite != null) _bossSprite.enabled = false;
        if (interactComponent != null) interactComponent.enabled = false;

        if (bossHealthUI != null) bossHealthUI.HideUI();

        yield return new WaitForSeconds(0.5f);

        if (BossArenaTrigger.Instance != null) BossArenaTrigger.Instance.UnlockArenaWalls();

        Destroy(gameObject, 1f);
    }

    public void ExecuteBoss()
    {
        Debug.Log("<color=red>Гравець обрав: ВБИТИ.</color>");
        if (playerStats != null) playerStats.AddLawPoints(1);

        _health.isInvincible = false;
        _health.TakeDamage(9999);

        if (bossHealthUI != null) bossHealthUI.HideUI();
        if (interactComponent != null) interactComponent.enabled = false;

        if (BossArenaTrigger.Instance != null) BossArenaTrigger.Instance.UnlockArenaWalls();
    }

    // СИСТЕМА ДІАЛОГІВ (ПІДПИСКА НА ПОДІЇ)
    private void OnEnable()
    {
        DialogueManager.OnDialogueActionTriggered += HandleDialogueAction;
    }

    private void OnDisable()
    {
        DialogueManager.OnDialogueActionTriggered -= HandleDialogueAction;
    }

    private void HandleDialogueAction(string actionId)
    {
        if (actionId == "SpareBoss")
        {
            SpareBoss();
        }
        else if (actionId == "KillBoss")
        {
            ExecuteBoss();
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0, 1, 1, 0.3f);
        Gizmos.DrawWireSphere(transform.position, knockbackRadius);
    }

    private void OnDestroy()
    {
        RestoreStunnedPlayer();

        if (_health != null)
        {
            _health.OnHit -= HandleHit;
        }
    }
}
