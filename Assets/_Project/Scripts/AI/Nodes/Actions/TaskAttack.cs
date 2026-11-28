using UnityEngine;
using BehaviorTree;

public class TaskAttack : Node
{
    private Animator _animator;
    private Rigidbody2D _rb;
    private EnemyCombat _combat;
    private Transform _lastTarget;

    private float _cooldownTime;
    private float _lastAttackTime;
    private int _attackVariations;
    private float _firstAttackDelay;
    private bool _hasAttackedOnce = false;
    private float _timeInAttackRange = 0f;

    public TaskAttack(Transform transform, CharacterStats stats, Animator animator, float cooldownTime, int attackVariations = 1, float firstAttackDelay = 0.4f)
    {
        _animator = animator;
        if (_animator != null)
        {
            _rb = _animator.GetComponent<Rigidbody2D>();
            _combat = _animator.GetComponent<EnemyCombat>();
        }
        _cooldownTime = cooldownTime;
        _attackVariations = attackVariations;
        _firstAttackDelay = firstAttackDelay;
        _lastAttackTime = -999f;
    }

    public override NodeState Evaluate()
    {
        if (_rb != null)
        {
            if (_rb.gravityScale == 0)
                _rb.linearVelocity = Vector2.zero;
            else
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        }

        if (_animator != null)
        {
            _animator.SetBool(GameConstants.AnimParams.IsMoving, false);
        }

        object t = GetData("target");
        if (t == null)
        {
            state = NodeState.FAILURE;
            return state;
        }

        Transform target = (Transform)t;
        _lastTarget = target;

        // РОЗВОРОТ
        float direction = target.position.x - _animator.transform.position.x;
        if ((direction > 0 && _animator.transform.localScale.x < 0) ||
            (direction < 0 && _animator.transform.localScale.x > 0))
        {
            Vector3 scaler = _animator.transform.localScale;
            scaler.x *= -1;
            _animator.transform.localScale = scaler;
        }

        // Логіка перезарядки
        if (!_hasAttackedOnce)
        {
            // Для першого удару перевіряємо, чи достатньо часу моб "подумав"
            _timeInAttackRange += Time.deltaTime;
            if (_timeInAttackRange >= _firstAttackDelay)
            {
                ExecuteAttack();
            }
        }
        else
        {
            // Для наступних ударів перевіряємо глобальний кулдаун
            if (Time.time >= _lastAttackTime + _cooldownTime)
            {
                ExecuteAttack();
            }
        }

        state = NodeState.RUNNING;
        return state;
    }

    private void ExecuteAttack()
    {
        _hasAttackedOnce = true;
        _lastAttackTime = Time.time;

        if (_animator != null)
        {
            if (_attackVariations > 1)
            {
                int randomAttack = Random.Range(1, _attackVariations + 1);
                _animator.SetInteger(GameConstants.AnimParams.AttackIndex, randomAttack);
            }

            _animator.ResetTrigger(GameConstants.AnimParams.Attack);
            _animator.SetTrigger(GameConstants.AnimParams.Attack);

            if (_combat != null)
            {
                _combat.StartAttackWithFailsafe();
            }
        }
    }
}