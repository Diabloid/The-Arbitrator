using UnityEngine;
using BehaviorTree;

public class TaskStandStill : Node
{
    private Animator _animator;
    private Transform _transform;
    private Rigidbody2D _rb;

    public TaskStandStill(Transform transform, Animator animator)
    {
        _transform = transform;
        _rb = transform != null ? transform.GetComponent<Rigidbody2D>() : null;
        _animator = animator;
    }

    public override NodeState Evaluate()
    {
        if (_rb != null)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        }

        if (_animator != null)
        {
            _animator.SetBool(GameConstants.AnimParams.IsMoving, false);
        }

        state = NodeState.RUNNING;
        return state;
    }
}