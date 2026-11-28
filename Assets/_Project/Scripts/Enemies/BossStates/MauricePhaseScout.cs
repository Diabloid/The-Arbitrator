/// <summary>
/// Фаза 1: Розвідка — бос левітує, телепортується й спавнить початкових скелетів до першого удару.
/// </summary>
public class MauricePhaseScout : IBossPhaseState
{
    public void EnterState(MauriceBoss boss) { }

    public void UpdateState(MauriceBoss boss)
    {
        if (boss.IsActionLocked) return;

        boss.TickExplosionTimer(boss.ExplosionInterval);
        boss.TickTeleportTimer();
    }

    public void ExitState(MauriceBoss boss) { }

    public void OnBossHit(MauriceBoss boss, int damage, bool isCritical)
    {
        EntityHealth health = boss.Health;
        if (health == null) return;

        // ТРЮК З 99%
        health.SetHealth(UnityEngine.Mathf.RoundToInt(health.stats.maxHealth * 0.99f));
        boss.ChangePhase(MauriceBoss.BossPhase.Knockback);
    }
}
