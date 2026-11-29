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
        private TextMeshProUGUI stageLabel;
        private Image progressFill;
        private PFLoadingBackdrop board;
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
            SetStage(loadSave ? "저장 파일 읽는 중" : "공장 준비 중");
            yield return null;
            Exception error = null;
            if (loadSave)
            {
                var restoration = PFLocalSave.RestoreWithProgress(ShowRestoreProgress);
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
            SetStage("준비 완료");
            board.LightUp();
            yield return new WaitForSecondsRealtime(.45f);
            Destroy(gameObject);
        }

        private void ShowRestoreProgress(PFLocalSave.RestoreStage stage, float value)
        {
            SetStage(stage switch
            {
                PFLocalSave.RestoreStage.ReadFile => "저장 파일 읽는 중",
                PFLocalSave.RestoreStage.Validate => "저장 데이터 확인 중",
                _ => "건물·전선 복원 중"
            });
            ShowProgress(Mathf.Lerp(SceneWeight, .99f, value));
        }

        private void SetStage(string text)
        {
            if (stageLabel.text != text) stageLabel.text = text;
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
            board = PFLoadingBackdrop.Attach(backdrop);
            var panel = PFUI.Rect("Panel", backdrop, Vector2.zero, new Vector2(354, 169));
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * .5f;
            panel.anchoredPosition = Vector2.zero;
            PFUI.Box(panel, raycast: false);

            gear = PFUI.Icon("Gear", panel, "Core", new Vector2(93, 20), 62).rectTransform;
            gear.GetComponent<Image>().sprite = Resources.Load<Sprite>("PFLoadingGear");
            gear.pivot = Vector2.one * .5f;
            gear.anchoredPosition += new Vector2(31, -31);
            percent = PFUI.Text("Progress", panel, "", new Vector2(168, 20), new Vector2(112, 62), 39);
            percent.textWrappingMode = TextWrappingModes.NoWrap;

            var track = PFUI.Rect("Progress Track", panel, new Vector2(35, 96), new Vector2(284, 8));
            var trackImage = track.gameObject.AddComponent<Image>();
            trackImage.color = new Color32(19, 38, 47, 255);
            trackImage.raycastTarget = false;
            var fill = PFUI.Rect("Fill", track, Vector2.zero, Vector2.zero);
            PFUI.Stretch(fill, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            progressFill = fill.gameObject.AddComponent<Image>();
            progressFill.sprite = Resources.Load<Sprite>("PFLoadingBarFill");
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.color = PFUI.Theme ? PFUI.Theme.mint : Color.cyan;
            progressFill.raycastTarget = false;

            stageLabel = PFUI.Text("Stage", panel, "", new Vector2(20, 114), new Vector2(314, 32), 18);
            stageLabel.alignment = TextAlignmentOptions.Center;
            stageLabel.textWrappingMode = TextWrappingModes.NoWrap;
            SetStage("씬 불러오는 중");
            ShowProgress(0f);
        }

        private void ShowProgress(float value)
        {
            progressFill.fillAmount = value;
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
