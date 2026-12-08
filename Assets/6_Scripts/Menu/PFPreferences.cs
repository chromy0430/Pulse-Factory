using UnityEngine;
namespace PulseFactory.Menu
{
    [System.Serializable]
    public class PFPreferences
    {
        public float master=.8f, music=.6f, effects=.8f;
        public bool mute, fullscreen, invertWheel;
        public int resolutionWidth, resolutionHeight;
        public float zoom=1;
        public float panSensitivity = 1f, orbitSensitivity = 1f;
        private const string Key="PF.Settings.1";
        private static PFPreferences applied;
        private static bool defaultFullscreen;
        private static Vector2Int defaultResolution;
        public static PFPreferences Defaults()
        {
            var defaults=new PFPreferences {fullscreen=defaultFullscreen};
            var config=Resources.Load<PulseFactory.Audio.PFAudioSettings>("PFAudioSettings");
            if (config)
            {
                defaults.master=config.MasterVolume;
                defaults.music=config.MusicVolume;
                defaults.effects=config.EffectsVolume;
            }
            return defaults;
        }
        public static PFPreferences Current => applied ??= Read();
        private static PFPreferences Read()
        {
            var value=Defaults();
            if (PlayerPrefs.HasKey(Key)) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(Key),value);
            return value;
        }
        public PFPreferences Copy() => (PFPreferences)MemberwiseClone();
        public void Apply()
        {
            applied=Copy();
            ApplyDisplay();
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(applied)); PlayerPrefs.Save();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            defaultFullscreen=Screen.fullScreen;
            defaultResolution = new Vector2Int(Screen.width, Screen.height);
            applied=Read();
            if (PlayerPrefs.HasKey(Key)) applied.ApplyDisplay();
        }
        private void ApplyDisplay()
        {
            var size = resolutionWidth > 0 && resolutionHeight > 0
                ? new Vector2Int(resolutionWidth, resolutionHeight) : defaultResolution;
            if (size.x > 0 && size.y > 0 &&
                (Screen.width != size.x || Screen.height != size.y || Screen.fullScreen != fullscreen))
                Screen.SetResolution(size.x, size.y, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        public static float MusicGain => Current.mute ? 0 : Current.master*Current.music;
        public static float EffectsGain => Current.mute ? 0 : Current.master*Current.effects;
        public static float ZoomFactor => Current.zoom*(Current.invertWheel?-1:1);
    }
}
