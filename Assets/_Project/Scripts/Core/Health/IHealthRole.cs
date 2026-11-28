// Контракт рольової поведінки здоров'я (Strategy Pattern для відокремлення логіки гравця та ворогів)
public interface IHealthRole
{
    void Initialize(EntityHealth owner);
    void OnStart();
    bool CanTakeDamage();
    void OnDamageApplied(int damage, bool isCritical);
    void OnDeath();
}
