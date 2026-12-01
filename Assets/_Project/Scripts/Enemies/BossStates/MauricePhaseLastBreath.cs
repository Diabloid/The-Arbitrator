using UnityEngine;

// Фаза 5: Останній подих — підйом у повітря, мега-відкидання, фінальна армія та серійні вибухи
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
        boss.TryTriggerDefeat();
    }
}
