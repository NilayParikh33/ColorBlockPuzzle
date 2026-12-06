using UnityEngine;

namespace PrismBlocks.Audio
{
    public enum Sfx
    {
        Click,
        PickUp,
        Place,
        Invalid,
        Clear,
        Spectrum,
        Refraction,
        Charged,
        GameOver,
        NewBest
    }

    /// <summary>All sound effects in one asset, so a sound pack can be swapped like a theme.</summary>
    [CreateAssetMenu(fileName = "SoundBank", menuName = "Prism Blocks/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip pickUp;
        [SerializeField] private AudioClip place;
        [SerializeField] private AudioClip invalid;
        [SerializeField] private AudioClip clear;
        [SerializeField] private AudioClip spectrum;
        [SerializeField] private AudioClip refraction;
        [SerializeField] private AudioClip charged;
        [SerializeField] private AudioClip gameOver;
        [SerializeField] private AudioClip newBest;
        [Range(0f, 1f)] [SerializeField] private float masterVolume = 0.8f;

        public float MasterVolume => masterVolume;

        public AudioClip Get(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Click: return click;
                case Sfx.PickUp: return pickUp;
                case Sfx.Place: return place;
                case Sfx.Invalid: return invalid;
                case Sfx.Clear: return clear;
                case Sfx.Spectrum: return spectrum;
                case Sfx.Refraction: return refraction;
                case Sfx.Charged: return charged;
                case Sfx.GameOver: return gameOver;
                case Sfx.NewBest: return newBest;
                default: return null;
            }
        }

        /// <summary>Used by the editor scene builder to assign generated clips (order = enum order).</summary>
        public void SetClips(AudioClip[] clips)
        {
            click = clips[0];
            pickUp = clips[1];
            place = clips[2];
            invalid = clips[3];
            clear = clips[4];
            spectrum = clips[5];
            refraction = clips[6];
            charged = clips[7];
            gameOver = clips[8];
            newBest = clips[9];
        }
    }
}
