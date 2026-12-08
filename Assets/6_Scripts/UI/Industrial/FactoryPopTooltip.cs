using PulseFactory.Audio;
using PulseFactory.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PulseFactory.UI
{
    public sealed class FactoryPopTooltip : MonoBehaviour
    {
        private readonly Image[] choices = new Image[6];
        private RectTransform root;
        private RectTransform panel;
        private BuildController build;
        private BuildingRuntime factory;
        private Camera view;
        private Vector3 pickedLocal;
        private TextMeshProUGUI factoryName, readings;
        private int revision, inputs, outputs;
        private CapacitorCharge charge;
        private CapacitorEffectSO capacitor;

        public void Initialize(RectTransform canvas, BuildController controller)
        {
            root = canvas;
            build = controller;
            view = Camera.main;
            panel = PFUI.Rect("FactoryPopPanel", root, Vector2.zero, new Vector2(328, 263));
            panel.pivot = new Vector2(0, 1);
            PFUI.Box(panel);
            PFUI.Text("Title", panel, "공장 상태", new Vector2(14, 8), new Vector2(245, 33), 21);
            PFUI.Button("Close", panel, "×", new Vector2(278, 8), new Vector2(38, 32), Close);
            factoryName = PFUI.Text("Route", panel, "", new Vector2(14, 45), new Vector2(300, 28), 16);
            factoryName.textWrappingMode = TextWrappingModes.NoWrap;
            factoryName.overflowMode = TextOverflowModes.Ellipsis;
            readings = PFUI.Text("Readings", panel, "", new Vector2(14, 75), new Vector2(301, 107), 16);
            readings.alignment = TextAlignmentOptions.TopLeft;
            PFUI.Text("PopLabel", panel, "POP 효과음", new Vector2(14, 182), new Vector2(300, 26), 16);
            for (int i = 0; i < choices.Length; i++)
            {
                int number = i;
                float x = i == 0 ? 12 : 83 + (i - 1) * 47;
                var button = PFUI.Button("Pop" + i, panel, i == 0 ? "자동" : i.ToString(),
                    new Vector2(x, 212), new Vector2(i == 0 ? 65 : 43, 37), () => Choose(number));
                choices[i] = button.GetComponent<Image>();
            }
            Close();
        }

        private void Update()
        {
            if (PulseFactory.Menu.PFMenuScreen.BlocksGameplay) return;
            var mouse = Mouse.current;
            if (!panel || mouse == null) return;
            if (!view) view = Camera.main;
            if (!view || !build || build.PlacedThisFrame || build.BuildMode != "Idle" || ProgressionUI.IsOpen ||
                (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                WorldMouseGesture.SecondaryClick)
            {
                Close();
                return;
            }

            Vector2 pointer = mouse.position.ReadValue();
            bool overPanel = panel.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(panel, pointer);
            if (WorldMouseGesture.PrimaryClick && !overPanel) OpenAt(pointer);
            if (!panel.gameObject.activeSelf) return;
            if (!factory || !factory.isActiveAndEnabled)
            {
                Close();
                return;
            }

            UpdateReadings();
            Vector3 screen = view.WorldToScreenPoint(factory.transform.TransformPoint(pickedLocal));
            if (screen.z < view.nearClipPlane || !view.pixelRect.Contains(screen)) { Close(); return; }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local);
            var bounds = root.rect;
            float x = Mathf.Clamp(local.x - bounds.xMin + 12, 0, Mathf.Max(0, bounds.width - panel.rect.width));
            float y = Mathf.Clamp(bounds.yMax - local.y + 10, 0, Mathf.Max(0, bounds.height - panel.rect.height));
            panel.anchoredPosition = new Vector2(x, -y);
        }

        private void OpenAt(Vector2 pointer)
        {
            if (!view.pixelRect.Contains(pointer) ||
                !Physics.Raycast(view.ScreenPointToRay(pointer), out var hit, view.farClipPlane,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Close();
                return;
            }

            factory = hit.collider.GetComponentInParent<BuildingRuntime>();
            if (!factory || !factory.isActiveAndEnabled) { Close(); return; }
            pickedLocal = factory.transform.InverseTransformPoint(hit.point);
            factoryName.text = factory.DisplayName;
            charge = factory.GetComponent<CapacitorCharge>();
            capacitor = null;
            if (factory.BuildingData)
                foreach (var effect in factory.BuildingData.Effects)
                    if (effect is CapacitorEffectSO storage) { capacitor = storage; break; }
            revision = -1;
            UpdateReadings();
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            RefreshSelection();
        }

        private void UpdateReadings()
        {
            if (revision == factory.StatusRevision && inputs == factory.CurrentInputs && outputs == factory.CurrentOutputs) return;
            revision = factory.StatusRevision;
            inputs = factory.CurrentInputs; outputs = factory.CurrentOutputs;
            string text = $"입력  {inputs}/{factory.MaxInputs}     출력  {outputs}/{factory.MaxOutputs}";
            if (revision == 0) text += "\n첫 펄스 대기 중";
            else
            {
                string output = factory.HeldPulse ? "충전 중" : $"{factory.LastOutput:0.##}";
                text += $"\n최근 전력   수신 {factory.LastReceived:0.##}  →  송출 {output}";
                text += $"\n이번 생산   {factory.LastCredits:N0} 크레딧  ·  {factory.LastResearch:N0} RP";
            }
            if (charge && capacitor)
                text += $"\n축전   {charge.StoredCount}/{capacitor.PulsesPerRelease}회  ·  저장 전력 {charge.StoredPower:0.##}";
            readings.text = text;
        }

        private void Choose(int number)
        {
            if (!factory || !factory.isActiveAndEnabled) { Close(); return; }
            factory.PopNumber = number;
            GameSounds.Pop(factory);
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            for (int i = 0; i < choices.Length; i++) PFUI.State(choices[i], factory.PopNumber == i);
        }

        private void Close()
        {
            factory = null;
            if (panel && panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
        }

        private void OnDisable() => Close();
    }
}
