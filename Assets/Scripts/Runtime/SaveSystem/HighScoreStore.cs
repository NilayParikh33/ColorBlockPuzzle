using UnityEngine;

namespace PrismBlocks.SaveSystem
{
    public interface IHighScoreStore
    {
        int Load();
        void Save(int best);
    }

    /// <summary>
    /// PlayerPrefs is fine for one integer per mode. When cloud save arrives (Firestore / UGS),
    /// swap the implementation behind the interface — nothing else changes.
    /// Key format "prism.{modeId}.best" keeps the Phase 1 Classic key ("prism.classic.best") valid.
    /// </summary>
    public sealed class PlayerPrefsHighScoreStore : IHighScoreStore
    {
        private readonly string _key;

        public PlayerPrefsHighScoreStore(string modeId = "classic")
        {
            _key = $"prism.{modeId}.best";
        }

        public int Load() => Mathf.Max(0, PlayerPrefs.GetInt(_key, 0));

        public void Save(int best)
        {
            if (best <= Load()) return;
            PlayerPrefs.SetInt(_key, best);
            PlayerPrefs.Save();
        }
    }
}
