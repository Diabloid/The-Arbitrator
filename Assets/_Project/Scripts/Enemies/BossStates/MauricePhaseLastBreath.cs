using UnityEngine;

/// <summary>
/// Фаза 5: Останній подих — підйом у повітря, мега-відкидання, фінальна армія та серійні вибухи.
/// </summary>
public class MauricePhaseLastBreath : IBossPhaseState
{
    public void EnterState(MauriceBoss boss)
    {
        boss.StartRiseToAir();
    }

    public void UpdateState(MauriceBoss boss)
    {
        if (boss.IsActionLocked) return;

        // 1. Телепорт (Повертається звичний режим стрибків)
        boss.TickTeleportTimer();

        // 2. Серійні вибухи (Потрійні)
        boss.TickBurstExplosionTimer();
    }

    public void ExitState(MauriceBoss boss) { }

    public void OnBossHit(MauriceBoss boss, int damage, bool isCritical)
    {
        EntityHealth health = boss.Health;
        if (health == null) return;

        float hpPercent = (float)health.currentHealth / health.stats.maxHealth;

        // ТРЮК З 1%
        if (hpPercent <= 0.02f || health.currentHealth <= 1)
        {
            int onePercent = Mathf.Max(1, Mathf.RoundToInt(health.stats.maxHealth * 0.01f));
            health.SetHealth(onePercent);
            health.isInvincible = true;

            boss.ChangePhase(MauriceBoss.BossPhase.Defeated);
        }
    }
}
