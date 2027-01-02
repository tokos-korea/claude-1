using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Dawn
{
    public sealed class PlayerInput : IGameInput
    {
        private bool _usingPad;

        public Vector2 Move { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool DashPressed { get; private set; }
        public bool BurstPressed { get; private set; }
        public bool ParryPressed { get; private set; }
        public int MagicPressed { get; private set; } = -1;
        public bool PausePressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public int ChoicePressed { get; private set; } = -1;

        public void Tick(float dt)
        {
            Keyboard key = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;

            Vector2 move = Vector2.zero;
            AttackHeld = AttackPressed = DashPressed = BurstPressed = ParryPressed = PausePressed = ConfirmPressed = false;
            ChoicePressed = MagicPressed = -1;
            if (Game.Ui.Chat.Busy)
            {
                Move = Vector2.zero;
                return;
            }

            if (key != null)
            {
                move.x = Held(key.dKey, key.rightArrowKey) - Held(key.aKey, key.leftArrowKey);
                move.y = Held(key.wKey, key.upArrowKey) - Held(key.sKey, key.downArrowKey);
                AttackHeld |= key.jKey.isPressed;
                AttackPressed |= key.jKey.wasPressedThisFrame;
                DashPressed |= key.spaceKey.wasPressedThisFrame || key.leftShiftKey.wasPressedThisFrame;
                BurstPressed |= key.kKey.wasPressedThisFrame;
                ParryPressed |= key.fKey.wasPressedThisFrame;
                if (key.qKey.wasPressedThisFrame) MagicPressed = 0;
                if (key.eKey.wasPressedThisFrame) MagicPressed = 1;
                if (key.rKey.wasPressedThisFrame) MagicPressed = 2;
                PausePressed |= key.escapeKey.wasPressedThisFrame;
                ConfirmPressed |= key.spaceKey.wasPressedThisFrame;
                if (key.digit1Key.wasPressedThisFrame || key.numpad1Key.wasPressedThisFrame) ChoicePressed = 0;
                if (key.digit2Key.wasPressedThisFrame || key.numpad2Key.wasPressedThisFrame) ChoicePressed = 1;
                if (key.digit3Key.wasPressedThisFrame || key.numpad3Key.wasPressedThisFrame) ChoicePressed = 2;
                if (key.anyKey.wasPressedThisFrame && !key.jKey.wasPressedThisFrame) _usingPad = false;
            }
            if (mouse != null)
            {
                AttackHeld |= mouse.leftButton.isPressed;
                AttackPressed |= mouse.leftButton.wasPressedThisFrame;
                BurstPressed |= mouse.rightButton.wasPressedThisFrame;
                if (mouse.delta.ReadValue().sqrMagnitude > 4 || mouse.leftButton.isPressed) _usingPad = false;
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    move = stick;
                    _usingPad = true;
                }
                AttackHeld |= pad.buttonWest.isPressed;
                AttackPressed |= pad.buttonWest.wasPressedThisFrame;
                DashPressed |= pad.buttonSouth.wasPressedThisFrame;
                BurstPressed |= pad.buttonNorth.wasPressedThisFrame;
                ParryPressed |= pad.rightTrigger.wasPressedThisFrame;
                if (pad.leftShoulder.wasPressedThisFrame) MagicPressed = 0;
                if (pad.rightShoulder.wasPressedThisFrame) MagicPressed = 1;
                if (pad.buttonEast.wasPressedThisFrame) MagicPressed = 2;
                PausePressed |= pad.startButton.wasPressedThisFrame;
                ConfirmPressed |= pad.buttonSouth.wasPressedThisFrame;
                if (pad.dpad.left.wasPressedThisFrame) ChoicePressed = 0;
                if (pad.dpad.up.wasPressedThisFrame) ChoicePressed = 1;
                if (pad.dpad.right.wasPressedThisFrame) ChoicePressed = 2;
                if (pad.buttonWest.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame) _usingPad = true;
            }
            Move = Vector2.ClampMagnitude(move, 1);
        }

        public bool TryGetAim(out Vector3 worldPoint)
        {
            worldPoint = default;
            Mouse mouse = Mouse.current;
            if (_usingPad || mouse == null) return false;
            Ray ray = Game.Camera.Camera.ScreenPointToRay(mouse.position.ReadValue());
            if (ray.direction.y > -0.01f) return false;
            worldPoint = ray.GetPoint(-ray.origin.y / ray.direction.y);
            return true;
        }

        private static float Held(KeyControl a, KeyControl b) => a.isPressed || b.isPressed ? 1 : 0;
    }
}
