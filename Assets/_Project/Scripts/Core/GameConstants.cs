using UnityEngine;

// Централізовані константи тегів, шарів та хешів параметрів Animator (захист від одруківок і пришвидшення викликів)
public static class GameConstants
{
    public static class Tags
    {
        public const string Player = "Player";
        public const string Boss = "Boss";
    }

    public static class Layers
    {
        public const string Ground = "Ground";
        public const string BossPlatforms = "Boss_Platforms";
        public const string Interactable = "Interactable";
        public const string Hazards = "Hazards";
    }

    public static class AnimParams
    {
        // Загальні / Вороги / Бос
        public static readonly int Hit = Animator.StringToHash("Hit");
        public static readonly int Death = Animator.StringToHash("Death");
        public static readonly int IsMoving = Animator.StringToHash("isMoving");
        public static readonly int Attack = Animator.StringToHash("Attack");
        public static readonly int AttackIndex = Animator.StringToHash("AttackIndex");
        public static readonly int IsBlocking = Animator.StringToHash("isBlocking");
        public static readonly int WakeUp = Animator.StringToHash("WakeUp");
        public static readonly int CastSummon = Animator.StringToHash("CastSummon");
        public static readonly int CastAttack = Animator.StringToHash("CastAttack");
        public static readonly int CastCrystal = Animator.StringToHash("CastCrystal");
        public static readonly int Ignite = Animator.StringToHash("Ignite");

        // Гравець
        public static readonly int IsRunning = Animator.StringToHash("IsRunning");
        public static readonly int IsGrounded = Animator.StringToHash("isGrounded");
        public static readonly int VerticalVelocity = Animator.StringToHash("VerticalVelocity");
        public static readonly int IsRolling = Animator.StringToHash("IsRolling");
        public static readonly int Speed = Animator.StringToHash("Speed");
        public static readonly int ComboIndex = Animator.StringToHash("ComboIndex");
        public static readonly int AirAttack = Animator.StringToHash("AirAttack");
        public static readonly int Impact = Animator.StringToHash("Impact");
        public static readonly int Heal = Animator.StringToHash("Heal");
        public static readonly int Die = Animator.StringToHash("Die");
    }

    public static class AnimStates
    {
        public const string Idle = "Idle";
        public const string PlayerIdle = "Player_Idle";
    }
}
