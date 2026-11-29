using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraMovement : MonoBehaviour
{
    // ============================================================
    // Settings
    // ============================================================

    [Title(
        "Camera Movement",
        "WASD를 사용하여 카메라 Target을 XZ 평면에서 이동합니다.")]

    [BoxGroup("Movement")]
    [LabelText("Move Speed")]
    [SuffixLabel("m/s", Overlay = true)]
    [MinValue(0.1f)]
    [SerializeField]
    private float moveSpeed = 8f;


    // ============================================================
    // Bounds
    // ============================================================

    [BoxGroup("Movement Bounds")]
    [LabelText("Use Bounds")]
    [SerializeField]
    private bool useBounds = true;

    [BoxGroup("Movement Bounds")]
    [ShowIf(nameof(useBounds))]
    [LabelText("Min X")]
    [SerializeField]
    private float minX = -9f;

    [BoxGroup("Movement Bounds")]
    [ShowIf(nameof(useBounds))]
    [LabelText("Max X")]
    [SerializeField]
    private float maxX = 9f;

    [BoxGroup("Movement Bounds")]
    [ShowIf(nameof(useBounds))]
    [LabelText("Min Z")]
    [SerializeField]
    private float minZ = -9f;

    [BoxGroup("Movement Bounds")]
    [ShowIf(nameof(useBounds))]
    [LabelText("Max Z")]
    [SerializeField]
    private float maxZ = 9f;


    // ============================================================
    // Runtime
    // ============================================================

    [BoxGroup("Runtime")]
    [ShowInInspector]
    [ReadOnly]
    [LabelText("Move Input")]
    private Vector2 moveInput;

    [BoxGroup("Runtime")]
    [ShowInInspector]
    [ReadOnly]
    [LabelText("Position")]
    private Vector3 CurrentPosition =>
        transform.position;


    // ============================================================
    // Unity
    // ============================================================

    private Camera mainCamera;

    private void Awake() => mainCamera = Camera.main;

    private void Update()
    {
        if (PulseFactory.Menu.PFMenuScreen.BlocksGameplay) return;
        if (PulseFactory.Progression.ProgressionUI.IsOpen) return;
        ReadInput();
        Move();
    }


    // ============================================================
    // Input
    // ============================================================

    private void ReadInput()
    {
        if (Keyboard.current == null)
        {
            moveInput = Vector2.zero;
            return;
        }

        float horizontal = 0f;
        float vertical = 0f;

        if (Keyboard.current.aKey.isPressed)
            horizontal -= 1f;

        if (Keyboard.current.dKey.isPressed)
            horizontal += 1f;

        if (Keyboard.current.sKey.isPressed)
            vertical -= 1f;

        if (Keyboard.current.wKey.isPressed)
            vertical += 1f;

        moveInput =
            new Vector2(
                horizontal,
                vertical
            ).normalized;
    }


    // ============================================================
    // Movement
    // ============================================================

    [SerializeField] private BuildGrid boardLimits;

    private void Move()
    {
        // Project the right vector to retain the movement frame at a vertical camera angle.
        Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.Cross(right, Vector3.up);
        Vector3 direction = right * moveInput.x + forward * moveInput.y;
        var keyboard = Keyboard.current;
        bool sprint = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        float speed = sprint ? moveSpeed * 2f : moveSpeed;

        Vector3 nextPosition =
            transform.position +
            direction *
            speed *
            Time.deltaTime + DragOffset();

        if (useBounds && boardLimits && boardLimits.IsConfigured)
        {
            Vector3 local = Quaternion.Inverse(boardLimits.Rotation) * (nextPosition - boardLimits.SurfaceCenter);
            Vector2 half = boardLimits.HalfSize;
            local.x = Mathf.Clamp(local.x, -half.x, half.x);
            local.z = Mathf.Clamp(local.z, -half.y, half.y);
            nextPosition = boardLimits.SurfaceCenter + boardLimits.Rotation * local;
        }
        else if (useBounds)
        {
            nextPosition.x =
                Mathf.Clamp(
                    nextPosition.x,
                    minX,
                    maxX
                );

            nextPosition.z =
                Mathf.Clamp(
                    nextPosition.z,
                    minZ,
                    maxZ
                );
        }

        transform.position =
            nextPosition;
    }


    // ============================================================
    // Debug
    // ============================================================

    private Vector3 DragOffset()
    {
        Vector2 delta = WorldMouseGesture.Pan;
        if (delta == Vector2.zero) return Vector3.zero;
        if (!mainCamera) mainCamera = Camera.main;
        if (!mainCamera) return Vector3.zero;

        Vector2 point = Mouse.current.position.ReadValue();
        var plane = new Plane(Vector3.up, transform.position);
        Ray previous = mainCamera.ScreenPointToRay(point - delta);
        Ray current = mainCamera.ScreenPointToRay(point);
        return plane.Raycast(previous, out float from) && plane.Raycast(current, out float to)
            ? (previous.GetPoint(from) - current.GetPoint(to)) * PulseFactory.Menu.PFPreferences.Current.panSensitivity
            : Vector3.zero;
    }

    [BoxGroup("Debug")]
    [Button("Reset Position")]
    private void ResetPosition()
    {
        transform.position =
            Vector3.zero;
    }
}
