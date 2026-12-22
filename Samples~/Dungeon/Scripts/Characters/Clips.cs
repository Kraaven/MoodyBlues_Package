using UnityEngine;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// Animator state names, hashed once. Each controller has one state per clip and no transitions:
    /// the code decides what plays.
    /// </summary>
    public static class Clips
    {
        public static readonly int Idle = Animator.StringToHash("Idle");
        public static readonly int Run = Animator.StringToHash("Running_A");
        public static readonly int SliceHorizontal = Animator.StringToHash("1H_Melee_Attack_Slice_Horizontal");
        public static readonly int SliceDiagonal = Animator.StringToHash("1H_Melee_Attack_Slice_Diagonal");
        public static readonly int Stab = Animator.StringToHash("1H_Melee_Attack_Stab");
        public static readonly int Dodge = Animator.StringToHash("Dodge_Forward");
        public static readonly int Hit = Animator.StringToHash("Hit_A");
        public static readonly int Death = Animator.StringToHash("Death_A");
        public static readonly int PickUp = Animator.StringToHash("PickUp");
        public static readonly int Interact = Animator.StringToHash("Interact");
        public static readonly int Cheer = Animator.StringToHash("Cheer");
        public static readonly int Falling = Animator.StringToHash("Jump_Idle");
        public static readonly int Cast = Animator.StringToHash("Spellcast_Raise");

        public static readonly int Pile = Animator.StringToHash("Skeletons_Inactive_Floor_Pose");
        public static readonly int Awaken = Animator.StringToHash("Skeletons_Awaken_Floor");
        public static readonly int CombatIdle = Animator.StringToHash("Idle_Combat");
        public static readonly int SkeletonWalk = Animator.StringToHash("Walking_D_Skeletons");
        public static readonly int Chop = Animator.StringToHash("1H_Melee_Attack_Chop");
        public static readonly int SkeletonDeath = Animator.StringToHash("Death_C_Skeletons");

        /// <summary>Cross-fades to a clip from its beginning.</summary>
        public static void Play(Animator animator, int clip, float speed = 1f)
        {
            animator.speed = speed;
            animator.CrossFadeInFixedTime(clip, 0.1f, 0, 0f);
        }
    }
}
