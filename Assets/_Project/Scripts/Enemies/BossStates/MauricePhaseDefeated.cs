/// <summary>
/// Фінал: Поразка — бос переходить у стан діалогового NPC для вибору долі (помилувати / стратити).
/// </summary>
public class MauricePhaseDefeated : IBossPhaseState
{
    public void EnterState(MauriceBoss boss)
    {
        boss.EnterDefeatedState();
    }

    public void UpdateState(MauriceBoss boss)
    {
        boss.FlipTowardsPlayer();
    }

    public void ExitState(MauriceBoss boss) { }

    public void OnBossHit(MauriceBoss boss, int damage, bool isCritical) { }
}
