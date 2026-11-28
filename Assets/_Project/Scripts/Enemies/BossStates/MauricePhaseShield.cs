/// <summary>
/// Фаза 3: Щит — бос у центрі арени під неуразливим бар'єром, чекає знищення 4 магічних кристалів.
/// </summary>
public class MauricePhaseShield : IBossPhaseState
{
    public void EnterState(MauriceBoss boss)
    {
        boss.StartPhase3Setup();
    }

    public void UpdateState(MauriceBoss boss)
    {
        if (boss.IsActionLocked) return;

        // 1. Шалений спам вибухами
        boss.TickExplosionTimer(boss.Phase3ExplosionInterval);

        // 2. Перевіряємо умову перемоги в цій фазі
        if (boss.AreCrystalsDead())
        {
            boss.BreakShieldAndStun();
        }
    }

    public void ExitState(MauriceBoss boss) { }

    public void OnBossHit(MauriceBoss boss, int damage, bool isCritical) { }
}
