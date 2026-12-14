using UnityEngine;
using UnityEngine.InputSystem;

namespace ArenaStrike.Player
{
    /// <summary>Turns Input System devices into <see cref="PlayerCommand"/>s.</summary>
    public class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private float mouseDegreesPerPixel = 0.1f;
        [SerializeField] private float stickDegreesPerSecond = 180f;

        private InputActionMap map;
        private InputAction move, mouseLook, stickLook, jump, fire, reload, weapon1, weapon2;

        private void Awake()
        {
            map = new InputActionMap("Player");

            move = map.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            mouseLook = map.AddAction("MouseLook", InputActionType.Value, "<Mouse>/delta");
            stickLook = map.AddAction("StickLook", InputActionType.Value, "<Gamepad>/rightStick");
            jump = AddButton("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            fire = AddButton("Fire", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            reload = AddButton("Reload", "<Keyboard>/r", "<Gamepad>/buttonWest");
            weapon1 = AddButton("Weapon1", "<Keyboard>/1", "<Gamepad>/dpad/left");
            weapon2 = AddButton("Weapon2", "<Keyboard>/2", "<Gamepad>/dpad/right");
        }

        private void OnEnable() => map.Enable();
        private void OnDisable() => map.Disable();
        private void OnDestroy() => map.Dispose();

        public PlayerCommand Read()
        {
            Vector2 look = mouseLook.ReadValue<Vector2>() * mouseDegreesPerPixel
                           + stickLook.ReadValue<Vector2>() * (stickDegreesPerSecond * Time.deltaTime);

            return new PlayerCommand
            {
                Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f),
                LookDegrees = look,
                Jump = jump.WasPressedThisFrame(),
                FirePressed = fire.WasPressedThisFrame(),
                FireHeld = fire.IsPressed(),
                Reload = reload.WasPressedThisFrame(),
                WeaponSlot = weapon1.WasPressedThisFrame() ? 0
                    : weapon2.WasPressedThisFrame() ? 1 : (int?)null
            };
        }

        private InputAction AddButton(string actionName, string keyboardPath, string gamepadPath)
        {
            InputAction action = map.AddAction(actionName, InputActionType.Button, keyboardPath);
            action.AddBinding(gamepadPath);
            return action;
        }
    }
}
