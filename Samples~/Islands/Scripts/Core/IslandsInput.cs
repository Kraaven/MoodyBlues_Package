using UnityEngine;
using UnityEngine.InputSystem;

namespace MoodyBlues.Samples.Islands
{
    /// <summary>
    /// Every key, mouse button and stick the sample reads. Devices are read directly so that no
    /// .inputactions asset is needed; any of them may be missing.
    /// </summary>
    public static class IslandsInput
    {
        private const float MouseDegreesPerPixel = 0.12f;
        private const float StickDegreesPerSecond = 140f;

        /// <summary>WASD, arrows or left stick, never longer than 1.</summary>
        public static Vector2 Move
        {
            get
            {
                Vector2 move = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
                var keys = Keyboard.current;
                if (keys != null)
                {
                    if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1f;
                    if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1f;
                    if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1f;
                    if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1f;
                }
                return Vector2.ClampMagnitude(move, 1f);
            }
        }

        /// <summary>Camera turn for this frame, in degrees. The mouse only counts while the cursor is locked.</summary>
        public static Vector2 Look
        {
            get
            {
                Vector2 look = Vector2.zero;
                if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked)
                    look = Mouse.current.delta.ReadValue() * MouseDegreesPerPixel;
                if (Gamepad.current != null)
                    look += Gamepad.current.rightStick.ReadValue() * (StickDegreesPerSecond * Time.deltaTime);
                return look;
            }
        }

        public static bool InteractPressed =>
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool PutDownPressed =>
            (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        /// <summary>Use or throw. The click that captures the cursor does not count.</summary>
        public static bool UsePressed =>
            (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

        public static bool JumpPressed =>
            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        public static bool RunHeld =>
            (Keyboard.current != null && Keyboard.current.shiftKey.isPressed) ||
            (Gamepad.current != null && Gamepad.current.leftStickButton.isPressed);

        /// <summary>Locks the cursor on a click, as browsers and games do; Escape releases it.</summary>
        public static void CaptureCursorOnClick()
        {
            if (Mouse.current != null && Cursor.lockState != CursorLockMode.Locked && Mouse.current.leftButton.wasReleasedThisFrame)
                Cursor.lockState = CursorLockMode.Locked;
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Cursor.lockState = CursorLockMode.None;
        }
    }
}
