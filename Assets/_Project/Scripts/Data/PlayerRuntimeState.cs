using System;

// Динамічний рантайм-стан гравця (ізольований від ScriptableObject, щоб не змінювати .asset на диску в Play Mode)
[Serializable]
public class PlayerRuntimeState
{
    public int Currency;
    public int LawPoints;
    public int ChaosPoints;
    public int HealGems;
    public int BaseDamage;

    public void ResetFromConfig(int startCurrency, int startLawPoints, int startChaosPoints, int startHealGems, int startBaseDamage)
    {
        Currency = startCurrency;
        LawPoints = startLawPoints;
        ChaosPoints = startChaosPoints;
        HealGems = startHealGems;
        BaseDamage = startBaseDamage;
    }
}
