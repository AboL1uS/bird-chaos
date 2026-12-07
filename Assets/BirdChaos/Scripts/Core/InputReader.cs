using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BirdChaos
{
    /// <summary>
    /// МОДУЛЬ «ВВОД». Единая точка чтения клавиатуры и мыши.
    /// Работает и с новой Input System (по умолчанию в Unity 6), и со старым Input Manager.
    /// </summary>
    public static class InputReader
    {
        public static float MouseSensitivity = 1f;

        public static Vector2 Move
        {
            get
            {
                float x = 0, y = 0;
                if (Key(KeyCode.A) || Key(KeyCode.LeftArrow)) x -= 1;
                if (Key(KeyCode.D) || Key(KeyCode.RightArrow)) x += 1;
                if (Key(KeyCode.S) || Key(KeyCode.DownArrow)) y -= 1;
                if (Key(KeyCode.W) || Key(KeyCode.UpArrow)) y += 1;
                return new Vector2(x, y);
            }
        }

        public static bool Flap => Key(KeyCode.Space);
        public static bool Descend => Key(KeyCode.LeftControl) || Key(KeyCode.C);
        public static bool Boost => Key(KeyCode.LeftShift);
        public static bool InteractPressed => KeyDown(KeyCode.E);
        public static bool PoopPressed => MouseDown(0) || KeyDown(KeyCode.F);
        public static bool AbilityPressed => KeyDown(KeyCode.Q);
        public static bool HelpPressed => KeyDown(KeyCode.H);
        public static bool PausePressed => KeyDown(KeyCode.Escape);
        public static bool ConfirmPressed => KeyDown(KeyCode.Return) || KeyDown(KeyCode.KeypadEnter);
        public static bool RestartPressed => KeyDown(KeyCode.F5);

        /// <summary>Смещение мыши за кадр в «условных единицах» (как старый Input.GetAxis("Mouse X/Y")).</summary>
        public static Vector2 MouseDelta
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                if (Mouse.current == null) return Vector2.zero;
                return Mouse.current.delta.ReadValue() * 0.08f * MouseSensitivity;
#else
                return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * MouseSensitivity;
#endif
            }
        }

        public static float Scroll
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                if (Mouse.current == null) return 0f;
                return Mouse.current.scroll.ReadValue().y / 120f;
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        public static bool Key(KeyCode k)
        {
#if ENABLE_INPUT_SYSTEM
            var c = ToControl(k);
            return c != null && c.isPressed;
#else
            return Input.GetKey(k);
#endif
        }

        public static bool KeyDown(KeyCode k)
        {
#if ENABLE_INPUT_SYSTEM
            var c = ToControl(k);
            return c != null && c.wasPressedThisFrame;
#else
            return Input.GetKeyDown(k);
#endif
        }

        public static bool MouseDown(int button)
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current == null) return false;
            switch (button)
            {
                case 0: return Mouse.current.leftButton.wasPressedThisFrame;
                case 1: return Mouse.current.rightButton.wasPressedThisFrame;
                default: return Mouse.current.middleButton.wasPressedThisFrame;
            }
#else
            return Input.GetMouseButtonDown(button);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static UnityEngine.InputSystem.Controls.ButtonControl ToControl(KeyCode k)
        {
            var kb = Keyboard.current;
            if (kb == null) return null;
            switch (k)
            {
                case KeyCode.A: return kb.aKey;
                case KeyCode.C: return kb.cKey;
                case KeyCode.D: return kb.dKey;
                case KeyCode.E: return kb.eKey;
                case KeyCode.F: return kb.fKey;
                case KeyCode.H: return kb.hKey;
                case KeyCode.Q: return kb.qKey;
                case KeyCode.S: return kb.sKey;
                case KeyCode.W: return kb.wKey;
                case KeyCode.Space: return kb.spaceKey;
                case KeyCode.LeftShift: return kb.leftShiftKey;
                case KeyCode.LeftControl: return kb.leftCtrlKey;
                case KeyCode.Escape: return kb.escapeKey;
                case KeyCode.Return: return kb.enterKey;
                case KeyCode.KeypadEnter: return kb.numpadEnterKey;
                case KeyCode.F5: return kb.f5Key;
                case KeyCode.LeftArrow: return kb.leftArrowKey;
                case KeyCode.RightArrow: return kb.rightArrowKey;
                case KeyCode.UpArrow: return kb.upArrowKey;
                case KeyCode.DownArrow: return kb.downArrowKey;
                case KeyCode.Alpha1: return kb.digit1Key;
                case KeyCode.Alpha2: return kb.digit2Key;
                case KeyCode.Alpha3: return kb.digit3Key;
                case KeyCode.Alpha4: return kb.digit4Key;
                case KeyCode.Alpha5: return kb.digit5Key;
                case KeyCode.Alpha6: return kb.digit6Key;
                default: return null;
            }
        }
#endif
    }
}
