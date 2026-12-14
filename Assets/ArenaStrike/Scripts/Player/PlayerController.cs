using ArenaStrike.Combat;
using ArenaStrike.Match;
using ArenaStrike.Weapons;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ArenaStrike.Player
{
    /// <summary>
    /// Applies player commands to movement, camera and weapons. The owner simulates its own movement;
    /// other peers only see the replicated transform.
    /// </summary>
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMotor), typeof(WeaponHolder))]
    public class PlayerController : NetworkBehaviour, IRespawnable
    {
        private const float MaxPitch = 85f;

        [SerializeField] private Transform cameraPivot;
        [SerializeField, Tooltip("Visible only to other players.")]
        private GameObject remoteBody;
        [SerializeField, Tooltip("First-person view model, visible only to the owner.")]
        private GameObject viewModel;

        private PlayerInputReader input;
        private PlayerMotor motor;
        private WeaponHolder weapons;
        private Health health;
        private Rigidbody body;
        private CapsuleCollider capsule;
        private float yaw;
        private float pitch;

        /// <summary>The player controlled from this machine, if spawned.</summary>
        public static PlayerController Local { get; private set; }

        /// <summary>True while the cursor is free (Esc or end of match).</summary>
        public bool CursorReleased { get; private set; }

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            motor = GetComponent<PlayerMotor>();
            weapons = GetComponent<WeaponHolder>();
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
        }

        public override void OnNetworkSpawn()
        {
            yaw = transform.eulerAngles.y;
            health.LifeChanged += OnLifeChanged;

            cameraPivot.GetComponent<Camera>().enabled = IsOwner;
            cameraPivot.GetComponent<AudioListener>().enabled = IsOwner;
            viewModel.SetActive(IsOwner);
            remoteBody.SetActive(!IsOwner);
            input.enabled = IsOwner;
            motor.enabled = IsOwner;

            if (IsOwner)
            {
                Local = this;
                SetCursorLocked(true);
            }
            else
            {
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
            }

            if (!health.IsAlive) OnLifeChanged(false);
        }

        public override void OnNetworkDespawn()
        {
            health.LifeChanged -= OnLifeChanged;
            if (Local != this) return;
            Local = null;
            SetCursorLocked(false);
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner) return;

            bool matchOver = !MatchManager.AcceptsFire;
            UpdateCursor(matchOver);
            if (!health.IsAlive) return;

            // A free cursor or a finished match must not steer the character.
            PlayerCommand command = CursorReleased || matchOver ? default : input.Read();
            Apply(command);
        }

        /// <summary>Server side: asks the owner to move itself, as it has authority over its transform.</summary>
        public void Respawn(Vector3 position, Quaternion rotation)
        {
            weapons.RefillAll();
            RespawnRpc(position, rotation);
        }

        private void Apply(in PlayerCommand command)
        {
            Look(command.LookDegrees);
            motor.SetInput(command.Move, command.Jump);

            if (command.WeaponSlot is int slot) weapons.RequestSelect(slot);
            if (command.Reload) weapons.RequestReload();

            bool wantsFire = weapons.Data.automatic ? command.FireHeld : command.FirePressed;
            if (wantsFire) weapons.RequestFire(cameraPivot.position, cameraPivot.forward);
        }

        [Rpc(SendTo.Owner)]
        private void RespawnRpc(Vector3 position, Quaternion rotation)
        {
            body.isKinematic = false;
            body.position = position;
            body.linearVelocity = Vector3.zero;
            GetComponent<NetworkTransform>().Teleport(position, rotation, transform.localScale);
            yaw = rotation.eulerAngles.y;
            pitch = 0f;
            cameraPivot.localRotation = Quaternion.identity;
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

        private void OnLifeChanged(bool alive)
        {
            if (IsOwner)
            {
                if (alive)
                {
                    body.isKinematic = false;
                }
                else
                {
                    motor.Stop();
                    body.isKinematic = true;
                }
            }
            else
            {
                remoteBody.SetActive(alive);
                capsule.enabled = alive;
            }
        }

        private void UpdateCursor(bool matchOver)
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (matchOver || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame))
                SetCursorLocked(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && !IsPointerOverUi())
                SetCursorLocked(true);
        }

        private bool IsPointerOverUi() =>
            CursorReleased && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private void SetCursorLocked(bool locked)
        {
            CursorReleased = !locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
