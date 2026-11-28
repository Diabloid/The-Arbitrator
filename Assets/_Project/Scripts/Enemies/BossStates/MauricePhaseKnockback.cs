using UnityEngine;

/// <summary>
/// Фаза 2: Відштовхування — активний бій із системою терпіння до комбо-ударів та відкиданням (99% - 50% HP).
/// </summary>
public class MauricePhaseKnockback : IBossPhaseState
{
    private float _knockbackTimer = 0f;
    private int _comboHits = 0;
    private float _lastHitTime = 0f;

    public void EnterState(MauriceBoss boss)
    {
        _knockbackTimer = 0f;
        _comboHits = 0;
        _lastHitTime = 0f;

        boss.SetExplosionTimer(boss.Phase2ExplosionInterval);
        CastKnockbackWithCooldown(boss);

        if (BossArenaTrigger.Instance != null) BossArenaTrigger.Instance.FlashChandeliers();
        boss.ShowHealthUI();
    }

    public void UpdateState(MauriceBoss boss)
    {
        // Таймер кулдауну відштовхування йде незалежно ні від чого
        if (_knockbackTimer > 0) _knockbackTimer -= Time.deltaTime;

        if (boss.IsActionLocked) return;

        // 1. Вибухи (стають частішими)
        boss.TickExplosionTimer(boss.Phase2ExplosionInterval);

        // 2. Телепорти
        boss.TickTeleportTimer();
    }

    public void ExitState(MauriceBoss boss) { }

    public void OnBossHit(MauriceBoss boss, int damage, bool isCritical)
    {
        EntityHealth health = boss.Health;
        if (health == null) return;

        float hpPercent = (float)health.currentHealth / health.stats.maxHealth;
        if (hpPercent <= 0.5f)
        {
            health.SetHealth(Mathf.RoundToInt(health.stats.maxHealth * 0.5f));
            boss.ChangePhase(MauriceBoss.BossPhase.Shield);
            health.isInvincible = true;
            return;
        }

        // СИСТЕМА ТЕРПІННЯ (По ударах)
        // Якщо Айвен відбіг і не бив більше 2 секунд - бос заспокоюється
        if (Time.time - _lastHitTime > 2.0f) _comboHits = 0;

        _lastHitTime = Time.time;
        _comboHits++;

        // Якщо бос не на кулдауні відкидання
        if (_knockbackTimer <= 0)
        {
            // Ситуація 1: Скелетів немає (Паніка)
            if (boss.AreSkeletonsDead())
            {
                CastKnockbackWithCooldown(boss);
                boss.SpawnSkeletons(boss.Phase2SkeletonsCount);
                _comboHits = 0;
            }
            // Ситуація 2: Скелети є, але Айвен нахабніє (наніс 3 удари)
            else if (_comboHits >= boss.BossPatienceHits)
            {
                CastKnockbackWithCooldown(boss);
                _comboHits = 0;
            }
        }
    }

    private void CastKnockbackWithCooldown(MauriceBoss boss)
    {
        if (_knockbackTimer > 0) return;

        boss.CastKnockback();
        _knockbackTimer = boss.KnockbackCooldown;
    }
}
