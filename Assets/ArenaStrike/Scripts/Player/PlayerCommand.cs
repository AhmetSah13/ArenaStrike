using UnityEngine;

namespace ArenaStrike.Player
{
    /// <summary>One frame of player intent, independent of where it came from (device or network).</summary>
    public struct PlayerCommand
    {
        public Vector2 Move;
        public Vector2 LookDegrees;
        public bool Jump;
        public bool FirePressed;
        public bool FireHeld;
        public bool Reload;
        public int? WeaponSlot;
    }
}
