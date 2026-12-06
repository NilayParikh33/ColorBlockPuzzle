using PrismBlocks.SaveSystem;
using UnityEngine;

namespace PrismBlocks.Feedback
{
    public enum HapticStrength
    {
        Light,
        Medium,
        Heavy
    }

    /// <summary>
    /// Short vibration pulses. On Android 8+ uses VibrationEffect with amplitude (crisp ticks instead of the
    /// long buzz of Handheld.Vibrate). Falls back to Handheld.Vibrate for Heavy only on older devices / iOS.
    /// Referencing Handheld.Vibrate also makes Unity add the VIBRATE permission to the Android manifest.
    /// </summary>
    public sealed class HapticsService
    {
        private readonly SettingsStore _settings;
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private AndroidJavaClass _effectClass;
        private bool _hasAmplitude;
        private bool _initialized;
#endif

        public HapticsService(SettingsStore settings)
        {
            _settings = settings;
        }

        public void Play(HapticStrength strength)
        {
            if (_settings != null && !_settings.HapticsOn) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            PlayAndroid(strength);
#elif UNITY_IOS && !UNITY_EDITOR
            if (strength == HapticStrength.Heavy) Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void PlayAndroid(HapticStrength strength)
        {
            if (!_initialized) InitAndroid();
            if (_vibrator == null) return;

            long ms = strength == HapticStrength.Light ? 12 : strength == HapticStrength.Medium ? 22 : 40;
            int amplitude = strength == HapticStrength.Light ? 60 : strength == HapticStrength.Medium ? 140 : 255;
            if (_hasAmplitude && _effectClass != null)
            {
                using (AndroidJavaObject effect = _effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
                {
                    _vibrator.Call("vibrate", effect);
                }
            }
            else if (strength == HapticStrength.Heavy)
            {
                Handheld.Vibrate();
            }
        }

        private void InitAndroid()
        {
            _initialized = true;
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                    _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    _hasAmplitude = version.GetStatic<int>("SDK_INT") >= 26;
                }
                if (_hasAmplitude) _effectClass = new AndroidJavaClass("android.os.VibrationEffect");
            }
            catch (AndroidJavaException e)
            {
                // Some devices/emulators have no vibrator service: haptics silently disabled.
                Debug.LogWarning($"[PrismBlocks] Haptics unavailable: {e.Message}");
                _vibrator = null;
            }
        }
#endif
    }
}
