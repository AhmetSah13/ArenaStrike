using UnityEngine;

namespace ArenaStrike.Match
{
    public interface IRespawnable
    {
        void Respawn(Vector3 position, Quaternion rotation);
    }
}
