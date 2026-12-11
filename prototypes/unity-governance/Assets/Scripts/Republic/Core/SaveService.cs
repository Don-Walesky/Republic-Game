using System;
using System.IO;
using UnityEngine;
using Republic.Model;

namespace Republic.Core
{
    /// <summary>
    /// Handles local-file persistence of the game to Application.persistentDataPath.
    /// This is the real save layer (the "cloud sync" in RepublicGameManager remains a
    /// cosmetic mock on top of this).
    /// </summary>
    public static class SaveService
    {
        private const string FileName = "republic_save.json";

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSave()
        {
            return File.Exists(FilePath);
        }

        public static bool Save(SaveState state)
        {
            try
            {
                string json = state.ToJson();
                File.WriteAllText(FilePath, json);
                Debug.Log($"[SAVE] Wrote save to disk: {FilePath} ({json.Length} bytes)");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SAVE] Failed to write save: {e.Message}");
                return false;
            }
        }

        public static SaveState Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    Debug.LogWarning("[SAVE] No save file found to load.");
                    return null;
                }

                string json = File.ReadAllText(FilePath);
                SaveState state = SaveState.FromJson(json);
                Debug.Log($"[SAVE] Loaded save from disk: {FilePath}");
                return state;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SAVE] Failed to load save: {e.Message}");
                return null;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                    Debug.Log("[SAVE] Deleted save file.");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[SAVE] Failed to delete save: {e.Message}");
            }
        }
    }
}
