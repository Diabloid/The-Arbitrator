using System.Collections;
using UnityEngine;

/// <summary>
/// Рольова стратегія здоров'я гравця: i-frames перекату, шейк камери, стан болю та Game Over.
/// </summary>
public class PlayerHealthRole : IHealthRole
{
    private readonly PlayerController _playerController;
    private EntityHealth _owner;

    public PlayerHealthRole(PlayerController playerController)
    {
        _playerController = playerController;
    }

    public void Initialize(EntityHealth owner)
    {
        _owner = owner;
    }

    public void OnStart() { }

    public bool CanTakeDamage()
    {
        return _playerController == null || !_playerController.isInvincible;
    }

    public void OnDamageApplied(int damage, bool isCritical)
    {
        CinemachineShake.Instance?.ShakeCamera(5f, 0.1f);

        if (_owner.currentHealth > 0 && _owner.anim != null)
        {
            _owner.anim.SetTrigger(GameConstants.AnimParams.Hit);

            if (_playerController != null)
            {
                _playerController.OnTakeDamage();
            }
        }
    }

    public void OnDeath()
    {
        if (_playerController != null)
        {
            _playerController.OnDeath();
        }

        _owner.StartCoroutine(PlayerDeathRoutine());
    }

    private IEnumerator PlayerDeathRoutine()
    {
        // Даємо гравцю час впасти і програти анімацію смерті
        yield return new WaitForSeconds(1.5f);

        if (GameOverController.Instance != null)
        {
            GameOverController.Instance.TriggerGameOver();
        }
        else
        {
            Debug.LogError("GameOverController не знайдено на сцені!");
        }
    }
}
