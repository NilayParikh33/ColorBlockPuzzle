using PrismBlocks.SaveSystem;
using UnityEngine;

namespace PrismBlocks.Audio
{
    /// <summary>
    /// Plays one-shot sound effects from a small pool of AudioSources (no per-play allocation).
    /// Respects the Sound setting. Gameplay code never touches AudioSources directly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioService : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [Range(1, 8)] [SerializeField] private int voices = 5;

        private AudioSource[] _sources;
        private int _next;
        private SettingsStore _settings;

        public void Init(SettingsStore settings)
        {
            _settings = settings;
            if (_sources != null) return;
            _sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _sources[i] = source;
            }
        }

        public void Play(Sfx sfx, float pitch = 1f, float volume = 1f)
        {
            if (_sources == null || bank == null || (_settings != null && !_settings.SoundOn)) return;
            AudioClip clip = bank.Get(sfx);
            if (clip == null) return;

            AudioSource source = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume * bank.MasterVolume);
        }
    }
}
