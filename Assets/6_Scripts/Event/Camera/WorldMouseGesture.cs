using PulseFactory.Menu;
using PulseFactory.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

public static class WorldMouseGesture
{
    private enum Button { None, Left, Right }

    private const float DragThresholdSquared = 36f;
    private static Mouse mouse;
    private static Button held;
    private static Vector2 origin, last;
    private static bool dragging;
    private static int frame = -1;
    private static bool primaryClick, secondaryClick;
    private static Vector2 pan;
    private static float orbit;

    public static bool PrimaryClick { get { Sample(); return primaryClick; } }
    public static bool SecondaryClick { get { Sample(); return secondaryClick; } }
    public static Vector2 Pan { get { Sample(); return pan; } }
    public static float Orbit { get { Sample(); return orbit; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        frame = -1;
        held = Button.None;
        mouse = null;
    }

    private static void Sample()
    {
        if (frame == Time.frameCount) return;
        if (frame + 1 != Time.frameCount) held = Button.None;
        frame = Time.frameCount;
        primaryClick = secondaryClick = false;
        pan = Vector2.zero;
        orbit = 0f;
        if (mouse != Mouse.current)
        {
            mouse = Mouse.current;
            held = Button.None;
        }
        if (mouse == null || PFMenuScreen.BlocksGameplay || ProgressionUI.IsOpen)
        {
            held = Button.None;
            return;
        }

        Vector2 point = mouse.position.ReadValue();
        if (held == Button.None)
        {
            bool left = mouse.leftButton.wasPressedThisFrame;
            bool right = mouse.rightButton.wasPressedThisFrame;
            if (left == right || BuildPointer.IsOverUI()) return;
            held = left ? Button.Left : Button.Right;
            origin = last = point;
            dragging = false;
        }

        var button = held == Button.Left ? mouse.leftButton : mouse.rightButton;
        Vector2 from = dragging ? last : origin;
        dragging |= (point - origin).sqrMagnitude >= DragThresholdSquared;
        if (dragging)
        {
            Vector2 delta = point - from;
            if (held == Button.Left) pan = delta;
            else orbit = delta.x;
        }
        last = point;
        if (button.isPressed) return;

        if (!dragging && button.wasReleasedThisFrame && !BuildPointer.IsOverUI())
        {
            primaryClick = held == Button.Left;
            secondaryClick = held == Button.Right;
        }
        held = Button.None;
    }
}
