using Sirenix.OdinInspector;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraZoom : MonoBehaviour
{
    // ============================================================
    // References
    // ============================================================

    [Title(
        "Camera Zoom",
        "마우스 휠로 카메라를 확대 / 축소합니다.")]

    [BoxGroup("References")]
    [Required]
    [SerializeField]
    private CinemachineFollow cinemachineFollow;


    // ============================================================
    // Zoom Settings
    // ============================================================

    [BoxGroup("Zoom Settings")]
    [LabelText("Minimum Distance")]
    [MinValue(0.1f)]
    [SerializeField]
    private float minDistance = 8f;

    [BoxGroup("Zoom Settings")]
    [LabelText("Maximum Distance")]
    [MinValue(0.1f)]
    [SerializeField]
    private float maxDistance = 28f;

    [BoxGroup("Zoom Settings")]
    [LabelText("Zoom Step")]
    [MinValue(0.1f)]
    [SerializeField]
    private float zoomStep = 2f;

    [BoxGroup("Zoom Settings")]
    [LabelText("Zoom Smooth Time")]
    [SuffixLabel("sec", Overlay = true)]
    [PropertyRange(0.01f, 1f)]
    [SerializeField]
    private float zoomSmoothTime = 0.12f;

    [BoxGroup("Zoom Settings"), Range(0f, 1f), SerializeField]
    private float overviewFogMultiplier = 1f;

    private float baseFogDensity;
    private bool fogAdjusted;


    // ============================================================
    // Runtime
    // ============================================================

    [BoxGroup("Runtime")]
    [ShowInInspector]
    [ReadOnly]
    [LabelText("Current Distance")]
    private float currentDistance;

    [BoxGroup("Runtime")]
    [ShowInInspector]
    [ReadOnly]
    [LabelText("Target Distance")]
    private float targetDistance;

    [BoxGroup("Runtime")]
    [ShowInInspector]
    [ReadOnly]
    [LabelText("Default Distance")]
    private float defaultDistance;


    [BoxGroup("Orbit"), MinValue(1f), SerializeField]
    private float orbitSpeed = 90f;

    private Transform viewTarget;
    private Vector3 focusOffset;
    private float basePitch;
    private float yaw;

    private float zoomVelocity;


    // ============================================================
    // Unity
    // ============================================================

    private void Reset()
    {
        cinemachineFollow =
            GetComponent<CinemachineFollow>();
    }


    private void Awake()
    {
        if (cinemachineFollow == null)
        {
            cinemachineFollow =
                GetComponent<CinemachineFollow>();
        }

        if (cinemachineFollow == null)
        {
            Debug.LogError(
                "[CameraZoom] CinemachineFollow를 찾을 수 없습니다.",
                this);

            enabled = false;
            return;
        }

        Vector3 initialOffset =
            cinemachineFollow.FollowOffset;

        viewTarget = cinemachineFollow.FollowTarget;
        if (!viewTarget || viewTarget.forward.y >= -0.001f || initialOffset.y <= 0f)
        {
            Debug.LogError(
                "[CameraZoom] 지면을 향하는 Follow Target과 양수 높이의 Follow Offset이 필요합니다.",
                this);
            enabled = false;
            return;
        }

        // Orbit the point already at the center of the authored camera view.
        Vector3 forward = viewTarget.forward;
        float groundDistance = -initialOffset.y / forward.y;
        focusOffset = initialOffset + forward * groundDistance;
        basePitch = Mathf.Asin(-forward.y) * Mathf.Rad2Deg;
        yaw = viewTarget.eulerAngles.y;
        defaultDistance = Mathf.Clamp(groundDistance, minDistance, maxDistance);

        currentDistance =
            defaultDistance;

        targetDistance =
            defaultDistance;
    }


    private void OnEnable() => baseFogDensity = RenderSettings.fogDensity;

    private void OnDisable()
    {
        if (fogAdjusted && gameObject.scene == UnityEngine.SceneManagement.SceneManager.GetActiveScene())
            RenderSettings.fogDensity = baseFogDensity;
        fogAdjusted = false;
    }

    private void Update()
    {
        if (PulseFactory.Menu.PFMenuScreen.BlocksGameplay || PulseFactory.Progression.ProgressionUI.IsOpen)
            return;
        ReadOrbitInput();
        ReadZoomInput();
        UpdateZoom();
    }


    // ============================================================
    // Input
    // ============================================================

    private void ReadOrbitInput()
    {
        float drag = WorldMouseGesture.Orbit;
        if (drag == 0f) return;
        float turn = drag * (2f * orbitSpeed / Mathf.Max(1, Screen.height));
        yaw = Mathf.Repeat(yaw + turn * PulseFactory.Menu.PFPreferences.Current.orbitSensitivity, 360f);
    }

    private void ReadZoomInput()
    {
        if (BuildPointer.IsOverUI()) return;
        if (Mouse.current == null)
            return;

        float scroll =
            Mouse.current.scroll
                .ReadValue()
                .y;

        scroll *= PulseFactory.Menu.PFPreferences.ZoomFactor;
        if (Mathf.Abs(scroll) < 0.01f)
            return;

        // 휠 위
        // → 카메라 가까이
        // → Zoom In
        if (scroll > 0f)
        {
            targetDistance -=
                zoomStep;
        }

        // 휠 아래
        // → 카메라 멀리
        // → Zoom Out
        else
        {
            targetDistance +=
                zoomStep;
        }

        targetDistance =
            Mathf.Clamp(
                targetDistance,
                minDistance,
                maxDistance);
    }


    // ============================================================
    // Zoom
    // ============================================================

    private void UpdateZoom()
    {
        currentDistance =
            Mathf.SmoothDamp(
                currentDistance,
                targetDistance,
                ref zoomVelocity,
                zoomSmoothTime);

        if (Mathf.Abs(currentDistance - targetDistance) < .005f)
        {
            currentDistance = targetDistance;
            zoomVelocity = 0f;
        }

        float overview = Mathf.InverseLerp(defaultDistance, maxDistance, currentDistance);
        if (overviewFogMultiplier < 1f && RenderSettings.fog)
        {
            float fogBlend = Mathf.InverseLerp(.35f, 1f, overview);
            float density = baseFogDensity * Mathf.SmoothStep(1f, overviewFogMultiplier, fogBlend);
            if (!Mathf.Approximately(RenderSettings.fogDensity, density))
            {
                RenderSettings.fogDensity = density;
                fogAdjusted = true;
            }
        }
        float pitch = Mathf.SmoothStep(basePitch, 90f, overview);
        var orientation = Quaternion.Euler(pitch, yaw, 0f);
        viewTarget.rotation = orientation;
        cinemachineFollow.FollowOffset = focusOffset - (orientation * Vector3.forward) * currentDistance;
    }


    // ============================================================
    // Debug
    // ============================================================

    [BoxGroup("Debug")]
    [Button(
        "Reset Zoom",
        ButtonSizes.Medium)]
    private void ResetZoom()
    {
        targetDistance =
            Mathf.Clamp(
                defaultDistance,
                minDistance,
                maxDistance);
    }


    [BoxGroup("Debug")]
    [Button("Zoom In")]
    private void DebugZoomIn()
    {
        targetDistance =
            Mathf.Clamp(
                targetDistance - zoomStep,
                minDistance,
                maxDistance);
    }


    [BoxGroup("Debug")]
    [Button("Zoom Out")]
    private void DebugZoomOut()
    {
        targetDistance =
            Mathf.Clamp(
                targetDistance + zoomStep,
                minDistance,
                maxDistance);
    }
}
