using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BhopGame.Utils
{
    public static class BhopInput
    {
        public static float GetAxisRawHorizontal()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                float val = 0f;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) val -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) val += 1f;
                return val;
            }
#endif
            try { return Input.GetAxisRaw("Horizontal"); } catch { return 0f; }
        }

        public static float GetAxisRawVertical()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                float val = 0f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) val -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) val += 1f;
                return val;
            }
#endif
            try { return Input.GetAxisRaw("Vertical"); } catch { return 0f; }
        }

        public static float GetMouseX()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.delta.x.ReadValue();
            }
#endif
            try { return Input.GetAxisRaw("Mouse X"); } catch { return 0f; }
        }

        public static float GetMouseY()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
            {
                return Mouse.current.delta.y.ReadValue();
            }
#endif
            try { return Input.GetAxisRaw("Mouse Y"); } catch { return 0f; }
        }

        public static bool GetJumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) return true;
#endif
            try { return Input.GetButton("Jump") || Input.GetKey(KeyCode.Space); } catch { return false; }
        }

        public static bool GetJumpDown()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
#endif
            try { return Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.Space); } catch { return false; }
        }

        public static bool GetJumpUp()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasReleasedThisFrame) return true;
#endif
            try { return Input.GetButtonUp("Jump") || Input.GetKeyUp(KeyCode.Space); } catch { return false; }
        }

        public static bool GetCrouchHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed)) return true;
#endif
            try { return Input.GetKey(KeyCode.LeftControl); } catch { return false; }
        }

        public static bool GetKeyRDown()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) return true;
#endif
            try { return Input.GetKeyDown(KeyCode.R); } catch { return false; }
        }

        public static bool GetKeyFDown()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) return true;
#endif
            try { return Input.GetKeyDown(KeyCode.F); } catch { return false; }
        }

        public static bool GetEscapeDown()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) return true;
#endif
            try { return Input.GetKeyDown(KeyCode.Escape); } catch { return false; }
        }

        public static bool GetMouseLeftDown()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
#endif
            try { return Input.GetMouseButtonDown(0); } catch { return false; }
        }

        public static bool GetMouseRightDown()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) return true;
#endif
            try { return Input.GetMouseButtonDown(1); } catch { return false; }
        }
    }
}
