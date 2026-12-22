using UnityEngine;
using UnityEngine.InputSystem;

namespace MoodyBlues.Samples.Dungeon
{
    /// <summary>
    /// All input in one place, read straight from the devices so the sample needs no input asset.
    /// Any device may be missing.
    /// </summary>
    public sealed class DungeonInput
    {
        private const float StickDeadZone = 0.2f;

        public Vector2 Move { get; private set; }
        public bool Attack { get; private set; }
        public bool Dodge { get; private set; }

        /// <summary>E or gamepad A. On the end card it asks for a new seed.</summary>
        public bool Interact { get; private set; }

        /// <summary>Enter or gamepad Start. Works even while the seed field has focus.</summary>
        public bool Confirm { get; private set; }

        /// <summary>R or gamepad Y: the same seed again.</summary>
        public bool Again { get; private set; }

        /// <param name="typing">True while a text field has focus, so letters stay letters.</param>
        public void Read(bool typing)
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            bool attack = false, dodge = false, interact = false, again = false;
            bool confirm = keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame);

            if (keys != null && !typing)
            {
                move.x = Axis(keys.aKey.isPressed || keys.leftArrowKey.isPressed, keys.dKey.isPressed || keys.rightArrowKey.isPressed);
                move.y = Axis(keys.sKey.isPressed || keys.downArrowKey.isPressed, keys.wKey.isPressed || keys.upArrowKey.isPressed);
                attack = keys.jKey.wasPressedThisFrame;
                dodge = keys.spaceKey.wasPressedThisFrame;
                interact = keys.eKey.wasPressedThisFrame;
                again = keys.rKey.wasPressedThisFrame;
            }

            if (mouse != null && !typing) attack |= mouse.leftButton.wasPressedThisFrame;

            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.magnitude > StickDeadZone) move = stick;
                attack |= pad.buttonWest.wasPressedThisFrame;
                dodge |= pad.buttonEast.wasPressedThisFrame;
                interact |= pad.buttonSouth.wasPressedThisFrame;
                again |= pad.buttonNorth.wasPressedThisFrame;
                confirm |= pad.startButton.wasPressedThisFrame;
            }

            Move = Vector2.ClampMagnitude(move, 1f);
            Attack = attack;
            Dodge = dodge;
            Interact = interact;
            Confirm = confirm;
            Again = again;
        }

        private static float Axis(bool negative, bool positive) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
