// Інтерфейс фази боса Моріса (State Pattern)
public interface IBossPhaseState
{
    void EnterState(MauriceBoss boss);
    void UpdateState(MauriceBoss boss);
    void ExitState(MauriceBoss boss);
    void OnBossHit(MauriceBoss boss, int damage, bool isCritical);
}
