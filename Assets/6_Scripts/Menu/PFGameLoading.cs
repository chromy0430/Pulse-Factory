using System;
using System.Collections;
using PulseFactory.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PulseFactory.Menu
{
    internal sealed class PFGameLoading : MonoBehaviour
    {
        private static PFGameLoading active;
        internal static bool IsLoading => active != null;

        private RectTransform gear;
        private TextMeshProUGUI percent;
        private int displayedPercent = -1;
        private float previousTimeScale;
        private const float SceneWeight = .80f;

        internal static void Begin(bool loadSave)
        {
            if (IsLoading) return;
            var root = new GameObject("Game Loading", typeof(RectTransform));
            var loading = root.AddComponent<PFGameLoading>();
            active = loading;
            DontDestroyOnLoad(root);
            loading.previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            loading.CreateView();
            loading.StartCoroutine(loading.EnterGame(loadSave));
        }

        private IEnumerator EnterGame(bool loadSave)
        {
            // Present the overlay before beginning scene activation.
            yield return new WaitForSecondsRealtime(.12f);
            var operation = SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            while (!operation.isDone)
            {
                ShowProgress(SceneWeight * Mathf.Clamp01(operation.progress / .9f));
                yield return null;
            }
            ShowProgress(SceneWeight);

            // Let the Main scene initialize its gameplay services before restoring them.
            yield return null;
            Exception error = null;
            if (loadSave)
            {
                var restoration = PFLocalSave.RestoreWithProgress(value =>
                    ShowProgress(SceneWeight + (.99f - SceneWeight) * value));
                using (restoration)
                {
                    while (Advance(restoration, out error))
                        yield return restoration.Current;
                }
            }

            if (error != null)
            {
                Debug.LogWarning("저장 데이터 로드 실패 · " + error.Message);
                PFMenuScreen.ReportLoadFailure(error.Message);
                yield return SceneManager.LoadSceneAsync("Menu", LoadSceneMode.Single);
                Destroy(gameObject);
                yield break;
            }

            ShowProgress(1f);
            yield return new WaitForSecondsRealtime(.45f);
            Destroy(gameObject);
        }

        private static bool Advance(IEnumerator steps, out Exception error)
        {
            try
            {
                error = null;
                return steps.MoveNext();
            }
            catch (Exception ex)
            {
                error = ex;
                return false;
            }
        }

        private void CreateView()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();

            var backdrop = PFUI.Rect("Backdrop", transform, Vector2.zero, Vector2.zero);
            PFUI.Stretch(backdrop, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            backdrop.gameObject.AddComponent<Image>().color = new Color32(7, 16, 25, 255);
            var panel = PFUI.Rect("Panel", backdrop, Vector2.zero, new Vector2(284, 112));
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            panel.anchoredPosition = Vector2.zero;
            PFUI.Box(panel, raycast: false);

            gear = PFUI.Icon("Gear", panel, "Core", new Vector2(48, 24), 64).rectTransform;
            gear.GetComponent<Image>().sprite = Resources.Load<Sprite>("PFLoadingGear");
            gear.pivot = Vector2.one * .5f;
            gear.anchoredPosition += new Vector2(32, -32);
            percent = PFUI.Text("Progress", panel, "", new Vector2(133, 24), new Vector2(120, 64), 38);
            percent.textWrappingMode = TextWrappingModes.NoWrap;
            ShowProgress(0f);
        }

        private void ShowProgress(float value)
        {
            int next = Mathf.FloorToInt(value * 100f);
            if (next == displayedPercent) return;
            displayedPercent = next;
            percent.text = next + "%";
        }

        private void Update()
        {
            gear.Rotate(0f, 0f, -180f * Time.unscaledDeltaTime);
        }

        private void OnDestroy()
        {
            if (active != this) return;
            active = null;
            Time.timeScale = previousTimeScale;
        }
    }
}
