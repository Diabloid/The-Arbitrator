using BehaviorTree;
using UnityEngine;

// Рольова стратегія здоров'я ворогів та об'єктів: щитовий блок, гіперброня, плаваючий HP-бар, лут і трекінг смертей
public class EnemyHealthRole : IHealthRole
{
    private EntityHealth _owner;
    private EnemyCombat _combat;
    private EnemyTracker _tracker;
    private CloakController _cloak;
    private BTree _behaviorTree;
    private Collider2D _collider;
    private Rigidbody2D _rb;
    private EnemyLoot _loot;
    private HitPunchScale _punchScale;
    private Transform _cachedPlayerTransform;

    public void Initialize(EntityHealth owner)
    {
        _owner = owner;
        _combat = owner.GetComponent<EnemyCombat>();
        _tracker = owner.GetComponent<EnemyTracker>();
        _cloak = owner.GetComponent<CloakController>();
        _behaviorTree = owner.GetComponent<BTree>();
        _collider = owner.GetComponent<Collider2D>();
        _rb = owner.GetComponent<Rigidbody2D>();
        _loot = owner.GetComponent<EnemyLoot>();
        _punchScale = owner.GetComponent<HitPunchScale>();
        if (_punchScale == null)
        {
            _punchScale = owner.gameObject.AddComponent<HitPunchScale>();
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag(GameConstants.Tags.Player);
        if (playerObj != null)
        {
            _cachedPlayerTransform = playerObj.transform;
        }
    }

    public void OnStart()
    {
        if (_owner.healthBarPrefab != null)
        {
            _owner.CreateFloatingHealthBar();
        }
    }

    public bool CanTakeDamage()
    {
        if (_combat == null || !_combat.isBlocking) return true;

        float facingDir = _owner.transform.localScale.x > 0 ? 1 : -1;

        if (_cachedPlayerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag(GameConstants.Tags.Player);
            if (playerObj != null) _cachedPlayerTransform = playerObj.transform;
        }

        float playerDir = _cachedPlayerTransform != null
            ? (_cachedPlayerTransform.position.x - _owner.transform.position.x)
            : facingDir;

        if ((facingDir > 0 && playerDir > 0) || (facingDir < 0 && playerDir < 0))
        {
            if (_owner.BlockSparkPrefab != null)
            {
                Vector3 sparkPos = _owner.transform.position + new Vector3(facingDir * _owner.ShieldSparkOffset.x, _owner.ShieldSparkOffset.y, 0f);
                Object.Instantiate(_owner.BlockSparkPrefab, sparkPos, Quaternion.identity);
            }

            CinemachineShake.Instance?.ShakeCamera(2f, 0.1f);

            Debug.Log($"<color=cyan>БЛОК!</color> {_owner.name} заблокував удар!");
            return false;
        }

        return true;
    }

    public void OnDamageApplied(int damage, bool isCritical)
    {
        if (_owner.currentHealth <= 0) return;

        if (_punchScale != null)
        {
            _punchScale.TriggerPunch(1.08f, 0.92f, 0.08f);
        }

        if (_owner.anim == null) return;

        // Гіперброня для танка
        bool useHyperArmor = _combat != null && _combat.hasSuperArmor && _combat.isAttacking;
        if (useHyperArmor)
        {
            Debug.Log($"<color=orange>ГІПЕРБРОНЯ!</color> {_owner.name} отримав урон, але не зупинив атаку!");
            return;
        }

        _owner.anim.SetTrigger(GameConstants.AnimParams.Hit);

        if (_combat != null)
        {
            _combat.isAttacking = false;
            _combat.EndBlock();
        }
    }

    public void OnDeath()
    {
        if (_tracker != null)
        {
            _tracker.MarkAsDead();
        }

        if (_cloak != null)
        {
            _cloak.OnDeathReveal();
        }

        if (_behaviorTree != null) _behaviorTree.enabled = false;
        if (_combat != null) _combat.enabled = false;
        if (_collider != null) _collider.enabled = false;
        if (_rb != null) _rb.bodyType = RigidbodyType2D.Static;

        _owner.enabled = false;

        if (_loot != null)
        {
            _loot.DropLoot();
        }

        if (_owner.destroyOnDeath)
        {
            Object.Destroy(_owner.gameObject, _owner.deathDestroyDelay);
        }
    }
}
