#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
#define GQ_NEW_INPUT
#endif
using UnityEngine;
#if GQ_NEW_INPUT
using UnityEngine.InputSystem;
#endif

// Единая обёртка над вводом: работает и со старым Input Manager, и с новым Input System.
public static class In
{
    // WASD или стрелки вверх/вниз: x = вправо/влево, y = вперёд/назад
    public static Vector2 Move()
    {
#if GQ_NEW_INPUT
        Keyboard k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = (k.dKey.isPressed ? 1f : 0f) - (k.aKey.isPressed ? 1f : 0f);
        float y = ((k.wKey.isPressed || k.upArrowKey.isPressed) ? 1f : 0f) - ((k.sKey.isPressed || k.downArrowKey.isPressed) ? 1f : 0f);
        return new Vector2(x, y);
#else
        float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
        float y = ((Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ? 1f : 0f)
                - ((Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) ? 1f : 0f);
        return new Vector2(x, y);
#endif
    }

    // Стрелки влево/вправо: поворот камеры (-1, 0, 1)
    public static float CamTurn()
    {
#if GQ_NEW_INPUT
        Keyboard k = Keyboard.current;
        if (k == null) return 0f;
        return (k.rightArrowKey.isPressed ? 1f : 0f) - (k.leftArrowKey.isPressed ? 1f : 0f);
#else
        return (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
#endif
    }

    public static bool InteractDown()
    {
#if GQ_NEW_INPUT
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    // Пробел, Enter или левая кнопка мыши: листать реплики
    public static bool AdvanceDown()
    {
#if GQ_NEW_INPUT
        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        return (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame))
            || (m != null && m.leftButton.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)
            || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetMouseButtonDown(0);
#endif
    }

    // Пробел или Enter (без мыши): начать игру в меню
    public static bool ConfirmKeyDown()
    {
#if GQ_NEW_INPUT
        Keyboard k = Keyboard.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }

    public static bool EscapeDown()
    {
#if GQ_NEW_INPUT
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    public static bool RestartDown()
    {
#if GQ_NEW_INPUT
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    // Shift: бежать быстрее
    public static bool SprintHeld()
    {
#if GQ_NEW_INPUT
        Keyboard k = Keyboard.current;
        return k != null && (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
#else
        return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
    }

    // Танцы: дорожка 0 - влево (←, A), 1 - вниз (↓, S), 2 - вверх (↑, W), 3 - вправо (→, D). Нажатие в этом кадре.
    public static bool LanePressed(int lane)
    {
#if GQ_NEW_INPUT
        Keyboard k = Keyboard.current;
        if (k == null) return false;
        switch (lane)
        {
            case 0: return k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame;
            case 1: return k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame;
            case 2: return k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame;
            default: return k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame;
        }
#else
        switch (lane)
        {
            case 0: return Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A);
            case 1: return Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            case 2: return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            default: return Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D);
        }
#endif
    }

    // F10: пропустить допрос (для проверки игры)
    public static bool SkipDown()
    {
#if GQ_NEW_INPUT
        return Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F10);
#endif
    }

    // F9: экономный режим (30 кадров/с, меньше света) - если ноутбук сильно греется
    public static bool EcoDown()
    {
#if GQ_NEW_INPUT
        return Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.F9);
#endif
    }

    public static bool RightMouse()
    {
#if GQ_NEW_INPUT
        return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
        return Input.GetMouseButton(1);
#endif
    }

    // Сдвиг мыши за кадр примерно в пикселях
    public static Vector2 LookDelta()
    {
#if GQ_NEW_INPUT
        return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#endif
    }

    public static float Scroll()
    {
#if GQ_NEW_INPUT
        return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
        return Input.mouseScrollDelta.y;
#endif
    }
}
