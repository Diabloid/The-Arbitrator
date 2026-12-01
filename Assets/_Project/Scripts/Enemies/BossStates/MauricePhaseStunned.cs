using UnityEngine;

// Фаза 4: Оглушення — щит знято, бос падає на землю і вразливий протягом stunDuration секунд
public class MauricePhaseStunned : IBossPhaseState
{
    private float _stunTimer;

    public void EnterState(MauriceBoss boss)
    {
        _stunTimer = boss.StunDuration;
        boss.KillAllSkeletons();
        boss.StartFallToGround();
        BossArenaTrigger.Instance?.FocusBossStunned();
    }

    public void UpdateState(MauriceBoss boss)
    {
        _stunTimer -= Time.deltaTime;

        if (_stunTimer <= 0)
        {
            boss.ChangePhase(MauriceBoss.BossPhase.LastBreath);
        }
    }

    public void ExitState(MauriceBoss boss)
    {
        BossArenaTrigger.Instance?.ResetBossCameraZoom();
    }

    public void OnBossHit(MauriceBoss boss, int damage, bool isCritical)
    {
        boss.TryTriggerDefeat();
    }
}
