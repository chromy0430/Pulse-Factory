using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PulseFactory.Audio;
namespace PulseFactory.Menu
{
    public sealed class PFOptionsPanel : MonoBehaviour
    {
        public Button[] tabs;
        public GameObject[] pages;
        public Slider master,music,effects,zoom;
        public Slider panSensitivity, orbitSensitivity;
        public TMP_Text[] values;
        public Toggle mute,fullscreen,invert;
        public Button apply,defaults;
        public TMP_Text feedback;
        private PFPreferences draft;
        private readonly System.Collections.Generic.List<Vector2Int> resolutions = new();
        private TMP_Text resolutionValue;
        private int resolutionIndex;
        private void Awake()
        {
            for(int i=0;i<tabs.Length;i++){int k=i;GameSounds.Bind(tabs[i]);tabs[i].onClick.AddListener(()=>Tab(k));}
            CreateResolutionControls();
            GameSounds.Bind(apply);GameSounds.Bind(defaults);
            apply.onClick.AddListener(Apply);defaults.onClick.AddListener(()=>Display(PFPreferences.Defaults()));
            master.onValueChanged.AddListener(_=>Labels());music.onValueChanged.AddListener(_=>Labels());
            effects.onValueChanged.AddListener(_=>Labels());zoom.onValueChanged.AddListener(_=>Labels());
            if (panSensitivity) panSensitivity.onValueChanged.AddListener(_ => Labels());
            if (orbitSensitivity) orbitSensitivity.onValueChanged.AddListener(_ => Labels());
        }
        public void BeginEdit(){Display(PFPreferences.Current.Copy());Tab(0); Feedback("");}
        public void Tab(int index)
        {
            for(int i=0;i<pages.Length;i++)
            {
                pages[i].SetActive(i==index);
                PulseFactory.UI.PFUI.State(tabs[i].targetGraphic as Image,i==index);
            }
        }
        private void Display(PFPreferences value)
        {
            draft=value;master.value=value.master;music.value=value.music;effects.value=value.effects;
            zoom.value=value.zoom;mute.isOn=value.mute;fullscreen.isOn=value.fullscreen;invert.isOn=value.invertWheel;
            if (panSensitivity) panSensitivity.value = value.panSensitivity;
            if (orbitSensitivity) orbitSensitivity.value = value.orbitSensitivity;
            RefreshResolutions();
            Labels();
        }

        private void CreateResolutionControls()
        {
            var page = pages[1].transform;
            UI.PFUI.Text("ResolutionLabel", page, "해상도", new Vector2(0, 71), new Vector2(180, 42), 22);
            UI.PFUI.Button("PreviousResolution", page, "‹", new Vector2(198, 71), new Vector2(44, 42), () => StepResolution(-1));
            resolutionValue = UI.PFUI.Text("ResolutionValue", page, "", new Vector2(250, 71), new Vector2(243, 42), 21);
            resolutionValue.alignment = TextAlignmentOptions.Center;
            UI.PFUI.Button("NextResolution", page, "›", new Vector2(501, 71), new Vector2(44, 42), () => StepResolution(1));
        }

        private void RefreshResolutions()
        {
            resolutions.Clear();
            var native = Screen.currentResolution;
            foreach (var mode in Screen.resolutions)
                AddResolution(new Vector2Int(mode.width, mode.height));
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080) })
                if (size.x <= native.width && size.y <= native.height) AddResolution(size);
            AddResolution(new Vector2Int(draft.resolutionWidth, draft.resolutionHeight));
            resolutions.Sort((left, right) => left.x != right.x ? left.x.CompareTo(right.x) : left.y.CompareTo(right.y));
            resolutions.Insert(0, Vector2Int.zero);
            resolutionIndex = resolutions.IndexOf(new Vector2Int(draft.resolutionWidth, draft.resolutionHeight));
            if (resolutionIndex < 0) resolutionIndex = 0;
            ShowResolution();
        }

        private void AddResolution(Vector2Int size)
        {
            if (size.x > 0 && size.y > 0 && !resolutions.Contains(size))
                resolutions.Add(size);
        }

        private void StepResolution(int direction)
        {
            resolutionIndex = (resolutionIndex + direction + resolutions.Count) % resolutions.Count;
            ShowResolution();
        }

        private void ShowResolution()
        {
            var size = resolutions[resolutionIndex];
            resolutionValue.text = size == Vector2Int.zero
                ? "기본 해상도" : $"{size.x} × {size.y}";
        }

        private void Labels()
        {
            values[0].text=master.value.ToString("P0");values[1].text=music.value.ToString("P0");
            values[2].text=effects.value.ToString("P0");values[3].text=zoom.value.ToString("0.0")+"×";
            if (values.Length > 4 && panSensitivity) values[4].text = panSensitivity.value.ToString("0.0") + "×";
            if (values.Length > 5 && orbitSensitivity) values[5].text = orbitSensitivity.value.ToString("0.0") + "×";
        }
        private void Apply()
        {
            draft.master=master.value;draft.music=music.value;draft.effects=effects.value;draft.mute=mute.isOn;
            draft.fullscreen=fullscreen.isOn;draft.zoom=zoom.value;draft.invertWheel=invert.isOn;
            if (panSensitivity) draft.panSensitivity = panSensitivity.value;
            if (orbitSensitivity) draft.orbitSensitivity = orbitSensitivity.value;
            var size = resolutions[resolutionIndex];
            draft.resolutionWidth = size.x;
            draft.resolutionHeight = size.y;
            draft.Apply();Feedback("설정을 적용했습니다");
        }
        public void Feedback(string value)=>feedback.text=value;
    }
}
