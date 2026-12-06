using System;
using UnityEngine;

namespace PrismBlocks.SaveSystem
{
    /// <summary>Player settings persisted in PlayerPrefs. Raises <see cref="Changed"/> so services react live.</summary>
    public sealed class SettingsStore
    {
        private const string SoundKey = "prism.settings.sound";
        private const string HapticsKey = "prism.settings.haptics";

        public event Action Changed;

        public bool SoundOn { get; private set; }
        public bool HapticsOn { get; private set; }

        public SettingsStore()
        {
            SoundOn = PlayerPrefs.GetInt(SoundKey, 1) == 1;
            HapticsOn = PlayerPrefs.GetInt(HapticsKey, 1) == 1;
        }

        public void SetSound(bool on)
        {
            SoundOn = on;
            PlayerPrefs.SetInt(SoundKey, on ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public void SetHaptics(bool on)
        {
            HapticsOn = on;
            PlayerPrefs.SetInt(HapticsKey, on ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
