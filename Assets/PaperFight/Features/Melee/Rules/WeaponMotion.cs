// ============================================================================
// CHỨC NĂNG: ĐÁNH SONG ĐAO VÀ CHẠM ĐÒN
// ============================================================================

using System;

namespace PaperFight.Realtime
{

    // === AttackMotion ===
    public enum AttackMotion
    {
        Auto = 0,
        HeavyStrike = 3,
        Sweep = 1,
        Thrust = 2,
        Spin = 4,
        Cast = 5
    }


    // === WeaponPose ===
    public struct WeaponPose
    {
        public V2 Hilt, Direction;
        public float Length;
    }


    // === WeaponMotion ===
}
