using PulseFactory.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PulseFactory.Menu
{
    internal sealed class PFLoadingBackdrop : MonoBehaviour
    {
        private const float TravelSeconds = .7f;
        private const float ArtWidth = 640f;
        private const float ArtHeight = 360f;
        private static readonly Vector2[] Route =
        {
            new(90, 250), new(90, 286), new(174, 286), new(192, 304),
            new(448, 304), new(467, 285), new(547, 285), new(547, 250)
        };

        private RectTransform artwork;
        private Image illumination;
        private Image spark;
        private float startTime;
        private float completedAt = float.PositiveInfinity;
        private float routeLength;

        internal static PFLoadingBackdrop Attach(RectTransform parent)
        {
            var art = PFUI.Rect("Board Artwork", parent, Vector2.zero, Vector2.zero);
            art.pivot = Vector2.one * .5f;
            var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = ArtWidth / ArtHeight;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            var backdrop = art.gameObject.AddComponent<PFLoadingBackdrop>();
            backdrop.artwork = art;

            var board = art.gameObject.AddComponent<Image>();
            board.sprite = Resources.Load<Sprite>("PFLoadingBoard");
            board.raycastTarget = false;

            var light = PFUI.Rect("Circuit Illumination", art, Vector2.zero, Vector2.zero);
            PFUI.Stretch(light, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            backdrop.illumination = light.gameObject.AddComponent<Image>();
            backdrop.illumination.sprite = Resources.Load<Sprite>("PFLoadingBoardLit");
            backdrop.illumination.color = Color.clear;
            backdrop.illumination.raycastTarget = false;

            var spark = PFUI.Rect("Board Pulse", art, Vector2.zero, Vector2.zero);
            spark.pivot = Vector2.one * .5f;
            backdrop.spark = spark.gameObject.AddComponent<Image>();
            backdrop.spark.sprite = Resources.Load<Sprite>("PFLoadingPulse");
            backdrop.spark.raycastTarget = false;
            backdrop.spark.color = Color.clear;
            for (int i = 1; i < Route.Length; i++)
                backdrop.routeLength += Vector2.Distance(Route[i - 1], Route[i]);
            backdrop.startTime = Time.unscaledTime;
            return backdrop;
        }

        internal void LightUp()
        {
            completedAt = Time.unscaledTime;
            illumination.color = new Color(1f, 1f, 1f, .9f);
        }

        private void Update()
        {
            float travel = Mathf.Clamp01((Time.unscaledTime - startTime) / TravelSeconds);
            spark.enabled = travel < 1f;
            if (spark.enabled)
            {
                Vector2 pixel = AlongRoute(travel * routeLength);
                var rect = spark.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(pixel.x / ArtWidth, 1f - pixel.y / ArtHeight);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = Vector2.one * (artwork.rect.width * 40f / ArtWidth);
                spark.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Sin(travel * Mathf.PI) * 2f));
            }
            if (Time.unscaledTime >= completedAt)
            {
                float fade = Mathf.Clamp01((Time.unscaledTime - completedAt) / .44f);
                illumination.color = new Color(1f, 1f, 1f, Mathf.Lerp(.9f, .28f, fade));
            }
        }

        private static Vector2 AlongRoute(float distance)
        {
            for (int i = 1; i < Route.Length; i++)
            {
                float length = Vector2.Distance(Route[i - 1], Route[i]);
                if (distance <= length)
                    return Vector2.LerpUnclamped(Route[i - 1], Route[i], distance / length);
                distance -= length;
            }
            return Route[Route.Length - 1];
        }
    }
}
