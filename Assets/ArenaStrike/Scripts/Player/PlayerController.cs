using ArenaStrike.Combat;
using ArenaStrike.Match;
using ArenaStrike.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaStrike.Player
{
    /// <summary>Applies player commands to movement, camera and weapons.</summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMotor), typeof(WeaponHolder))]
    public class PlayerController : MonoBehaviour, IRespawnable
    {
        private const float MaxPitch = 85f;

        [SerializeField] private Transform cameraPivot;

        private PlayerInputReader input;
        private PlayerMotor motor;
        private WeaponHolder weapons;
        private Health health;
        private Rigidbody body;
        private float yaw;
        private float pitch;
        private bool cursorReleased;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            motor = GetComponent<PlayerMotor>();
            weapons = GetComponent<WeaponHolder>();
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody>();
            yaw = transform.eulerAngles.y;
        }

        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void Start() => SetCursorLocked(true);

        private void Update()
        {
            UpdateCursor();
            if (!health.IsAlive) return;

            // While the cursor is free (Esc), device input must not steer the character.
            PlayerCommand command = cursorReleased ? default : input.Read();
            Look(command.LookDegrees);
            motor.SetInput(command.Move, command.Jump);

            if (command.WeaponSlot is int slot) weapons.Select(slot);
            if (command.Reload) weapons.Reload();

            bool wantsFire = weapons.Current.Data.automatic ? command.FireHeld : command.FirePressed;
            if (wantsFire) weapons.TryFire(cameraPivot.position, cameraPivot.forward);
        }

        public void Respawn(Vector3 position, Quaternion rotation)
        {
            body.isKinematic = false;
            body.position = position;
            body.linearVelocity = Vector3.zero;
            transform.SetPositionAndRotation(position, rotation);
            yaw = rotation.eulerAngles.y;
            pitch = 0f;
            cameraPivot.localRotation = Quaternion.identity;
            weapons.RefillAll();
        }

        private void Look(Vector2 degrees)
        {
            yaw += degrees.x;
            pitch = Mathf.Clamp(pitch - degrees.y, -MaxPitch, MaxPitch);
            // Written to both so interpolation does not overwrite the new facing.
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            body.rotation = facing;
            transform.rotation = facing;
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void OnDied(DamageInfo _)
        {
            motor.Stop();
            body.isKinematic = true;
        }

        private void UpdateCursor()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame) SetCursorLocked(true);
        }

        private void SetCursorLocked(bool locked)
        {
            cursorReleased = !locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
