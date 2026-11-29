using UnityEngine;
using UnityEngine.UI;

namespace PulseFactory.Menu
{
    public sealed class PFMenuButtonGroup : MonoBehaviour
    {
        [SerializeField] private Button[] buttons = System.Array.Empty<Button>();
        private PFMenuButtonMotion[] motions;
        private PFMenuButtonMotion hovered;

        private void Awake()
        {
            motions = new PFMenuButtonMotion[buttons.Length];
            for (int i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                if (button == null || !(button.targetGraphic is Image)) continue;
                var motion = button.gameObject.AddComponent<PFMenuButtonMotion>();
                motion.Bind(this, button);
                motions[i] = motion;
            }
        }

        internal void Hover(PFMenuButtonMotion motion)
        {
            if (!isActiveAndEnabled || hovered == motion) return;
            hovered = motion;
            Refresh();
        }

        internal void Exit(PFMenuButtonMotion motion)
        {
            if (hovered == motion) Hover(null);
        }

        internal void Refresh()
        {
            if (motions == null) return;
            foreach (var motion in motions)
            {
                if (motion == null || !motion.isActiveAndEnabled) continue;
                float scale = hovered == null ? 1f : hovered == motion ? 1.065f : .955f;
                motion.AnimateTo(scale);
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && hovered != null) hovered.ClearPointer();
        }

        private void OnDisable()
        {
            hovered = null;
            if (motions == null) return;
            foreach (var motion in motions)
                if (motion != null) motion.ResetScale();
        }
    }
}
