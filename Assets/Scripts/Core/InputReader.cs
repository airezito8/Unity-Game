#if !ENABLE_LEGACY_INPUT_MANAGER && ENABLE_INPUT_SYSTEM
#define FB_NEW_INPUT
#endif
using UnityEngine;
#if FB_NEW_INPUT
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Camada única de input. Funciona tanto com o Input Manager antigo quanto com o
/// Input System novo (basta um dos backends estar ativo nas Player Settings).
/// </summary>
public static class InputReader
{
    public static Vector2 Move
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            if (kb == null) return Vector2.zero;
            float x = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
            return new Vector2(x, y);
#else
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float y = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            return new Vector2(x, y);
#endif
        }
    }

    /// <summary>Delta do mouse em "unidades de eixo" (pixels * 0.1), igual nos dois backends.</summary>
    public static Vector2 Look
    {
        get
        {
#if FB_NEW_INPUT
            var mouse = Mouse.current;
            if (mouse == null) return Vector2.zero;
            Vector2 d = mouse.delta.ReadValue();
            return new Vector2(d.x, d.y) * 0.1f;
#else
            return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
        }
    }

    public static bool Sprint
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.leftShiftKey.isPressed;
#else
            return Input.GetKey(KeyCode.LeftShift);
#endif
        }
    }

    public static bool Crouch
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
#else
            return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
#endif
        }
    }

    public static bool LeanLeftHeld
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.qKey.isPressed;
#else
            return Input.GetKey(KeyCode.Q);
#endif
        }
    }

    public static bool LeanRightHeld
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.eKey.isPressed;
#else
            return Input.GetKey(KeyCode.E);
#endif
        }
    }

    public static bool JumpPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }

    public static bool FireHeld
    {
        get
        {
#if FB_NEW_INPUT
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.isPressed;
#else
            return Input.GetMouseButton(0);
#endif
        }
    }

    public static bool FireDown
    {
        get
        {
#if FB_NEW_INPUT
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }
    }

    public static bool AdsHeld
    {
        get
        {
#if FB_NEW_INPUT
            var mouse = Mouse.current;
            return mouse != null && mouse.rightButton.isPressed;
#else
            return Input.GetMouseButton(1);
#endif
        }
    }

    public static bool GrenadePressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.gKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.G);
#endif
        }
    }

    public static bool ReloadPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.rKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }
    }

    public static bool PausePressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }

    public static bool ConfirmPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }

    public static bool QuitPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && kb.qKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }
    }

    /// <summary>0 = nenhuma, 1..3 = slot de arma.</summary>
    public static int WeaponSlotPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            if (kb == null) return 0;
            if (kb.digit1Key.wasPressedThisFrame) return 1;
            if (kb.digit2Key.wasPressedThisFrame) return 2;
            if (kb.digit3Key.wasPressedThisFrame) return 3;
            if (kb.digit4Key.wasPressedThisFrame) return 4;
            return 0;
#else
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 2;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 3;
            if (Input.GetKeyDown(KeyCode.Alpha4)) return 4;
            return 0;
#endif
        }
    }

    // ------------------------------------------------------------ navegação de menus

    public static bool MenuUpPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
#endif
        }
    }

    public static bool MenuDownPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow);
#endif
        }
    }

    public static bool MenuLeftPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
#endif
        }
    }

    public static bool MenuRightPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
#endif
        }
    }

    public static bool MenuConfirmPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }

    public static bool MenuBackPressed
    {
        get
        {
#if FB_NEW_INPUT
            var kb = Keyboard.current;
            return kb != null && (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
#endif
        }
    }

    /// <summary>Scroll do mouse: -1, 0 ou +1.</summary>
    public static int ScrollStep
    {
        get
        {
#if FB_NEW_INPUT
            var mouse = Mouse.current;
            if (mouse == null) return 0;
            float y = mouse.scroll.ReadValue().y;
            if (y > 0.01f) return 1;
            if (y < -0.01f) return -1;
            return 0;
#else
            float y = Input.mouseScrollDelta.y;
            if (y > 0.01f) return 1;
            if (y < -0.01f) return -1;
            return 0;
#endif
        }
    }
}
