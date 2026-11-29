using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PulseFactory.Menu
{
    [DisallowMultipleComponent]
    public sealed class PFMenuButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        private PFMenuButtonGroup group;
        private Button button;
        private RectTransform artwork;
        private Vector3 restScale;
        private Tween tween;
        private float target = 1f;
        private bool pressed;

        internal void Bind(PFMenuButtonGroup owner, Button control)
        {
            group = owner;
            button = control;
            artwork = CreateArtwork((Image)button.targetGraphic);
            restScale = artwork.localScale;
            var colors = button.colors;
            colors.pressedColor = new Color(.52f, .96f, .80f);
            colors.fadeDuration = .10f;
            button.colors = colors;
        }

        private RectTransform CreateArtwork(Image hitArea)
        {
            // Keep the original hit area still while the frame, text, and icon animate.
            var contents = new Transform[transform.childCount];
            for (int i = 0; i < contents.Length; i++) contents[i] = transform.GetChild(i);
            var rect = new GameObject("Artwork", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var image = rect.GetComponent<Image>();
            image.sprite = hitArea.sprite;
            image.type = hitArea.type;
            image.color = hitArea.color;
            image.material = hitArea.material;
            image.fillCenter = hitArea.fillCenter;
            image.pixelsPerUnitMultiplier = hitArea.pixelsPerUnitMultiplier;
            image.raycastTarget = false;
            foreach (var child in contents) child.SetParent(rect, false);

            button.targetGraphic = image;
            hitArea.sprite = null;
            hitArea.type = Image.Type.Simple;
            hitArea.color = Color.clear;
            return rect;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (group != null && button.IsInteractable()) group.Hover(this);
        }

        public void OnPointerExit(PointerEventData eventData) => ClearPointer();

        internal void ClearPointer()
        {
            pressed = false;
            group?.Exit(this);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (group == null || !button.IsInteractable() || eventData.button != PointerEventData.InputButton.Left) return;
            pressed = true;
            group.Hover(this);
            group.Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pressed || eventData.button != PointerEventData.InputButton.Left) return;
            pressed = false;
            group?.Refresh();
        }

        internal void AnimateTo(float scale)
        {
            if (artwork == null) return;
            if (pressed) scale = .935f;
            if (Mathf.Approximately(target, scale)) return;
            target = scale;
            tween?.Kill();
            tween = artwork.DOScale(restScale * scale, pressed ? .075f : .17f)
                .SetEase(Ease.OutCubic).SetUpdate(true).OnKill(() => tween = null);
        }

        internal void ResetScale()
        {
            tween?.Kill();
            tween = null;
            pressed = false;
            target = 1f;
            if (artwork != null) artwork.localScale = restScale;
        }

        private void OnDisable()
        {
            ClearPointer();
            ResetScale();
        }
    }
}
