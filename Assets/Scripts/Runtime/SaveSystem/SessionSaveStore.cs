using System;
using System.IO;
using PrismBlocks.Core;
using UnityEngine;

namespace PrismBlocks.SaveSystem
{
    /// <summary>
    /// Persists the in-progress Classic game as JSON in persistentDataPath.
    /// Writes go to a temp file first so a crash mid-write never leaves a truncated save behind.
    /// </summary>
    public sealed class SessionSaveStore
    {
        private readonly string _path;
        private readonly string _tempPath;

        /// <summary>One save file per mode: "{modeId}_session.json" (Classic keeps its Phase 1 file name).</summary>
        public SessionSaveStore(string modeId = "classic")
        {
            _path = Path.Combine(Application.persistentDataPath, modeId + "_session.json");
            _tempPath = _path + ".tmp";
        }

        /// <summary>True if a resumable game exists (used by the menu to show "Continue").</summary>
        public bool HasSave => File.Exists(_path) || File.Exists(_tempPath);

        public void Save(GameSnapshot snapshot)
        {
            if (snapshot == null) return;
            try
            {
                File.WriteAllText(_tempPath, JsonUtility.ToJson(snapshot));
                if (File.Exists(_path)) File.Delete(_path);
                File.Move(_tempPath, _path);
            }
            catch (IOException e)
            {
                // Disk full / storage revoked: the game keeps running, we just lose resume for this move.
                Debug.LogWarning($"[PrismBlocks] Could not save session: {e.Message}");
            }
            catch (UnauthorizedAccessException e)
            {
                Debug.LogWarning($"[PrismBlocks] Could not save session: {e.Message}");
            }
        }

        /// <summary>Returns the saved snapshot, or null if there is none or it is unreadable.</summary>
        public GameSnapshot Load()
        {
            // If the app died between Delete and Move, the complete temp file is the newest save.
            string source = File.Exists(_path) ? _path : File.Exists(_tempPath) ? _tempPath : null;
            if (source == null) return null;

            try
            {
                return JsonUtility.FromJson<GameSnapshot>(File.ReadAllText(source));
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"[PrismBlocks] Discarding corrupt session save: {e.Message}");
                Delete();
                return null;
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[PrismBlocks] Could not read session save: {e.Message}");
                return null;
            }
        }

        public void Delete()
        {
            try
            {
                if (File.Exists(_path)) File.Delete(_path);
                if (File.Exists(_tempPath)) File.Delete(_tempPath);
            }
            catch (IOException e)
            {
                Debug.LogWarning($"[PrismBlocks] Could not delete session save: {e.Message}");
            }
        }
    }
}
