using UnityEngine;

namespace ArenaStrike.Weapons
{
    /// <summary>Draws a short-lived line from the muzzle to each pellet's end point.</summary>
    public class TracerView : MonoBehaviour
    {
        [SerializeField] private WeaponHolder holder;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Material material;
        [SerializeField] private float width = 0.02f;
        [SerializeField] private float lifetime = 0.05f;

        private void OnEnable() => holder.PelletFired += Show;
        private void OnDisable() => holder.PelletFired -= Show;

        private void Show(Vector3 end)
        {
            var line = new GameObject("Tracer").AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.positionCount = 2;
            line.SetPosition(0, muzzle.position);
            line.SetPosition(1, end);
            Destroy(line.gameObject, lifetime);
        }
    }
}
