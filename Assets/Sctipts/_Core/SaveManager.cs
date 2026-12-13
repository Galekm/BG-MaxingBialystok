using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace OneHundredDays.Core
{
    [Serializable]
    public class PlayerProfile
    {
        public List<string> unlockedEndings = new List<string>();
        public List<string> discoveredEchoIds = new List<string>();
        public string lastNotebookEntryForNGPlus = "";
    }

    public static class SaveManager
    {
        private const string SaveFileName = "save.json";
        private const string TempSaveFileName = "save.tmp";
        private const string ProfileFileName = "profile.json";

        private static string GetPath(string fileName) =>
            Path.Combine(Application.persistentDataPath, fileName);

        // --- Zapis i odczyt bieżącej rozgrywki (save.json) ---

        public static bool HasSave() => File.Exists(GetPath(SaveFileName));

        public static void SaveGame(GameState state)
        {
            if (state == null) return;

            try
            {
                state.PrepareForSerialization();
                string json = JsonUtility.ToJson(state, prettyPrint: true);

                string tempPath = GetPath(TempSaveFileName);
                string finalPath = GetPath(SaveFileName);

                File.WriteAllText(tempPath, json);
                File.Copy(tempPath, finalPath, overwrite: true);
                File.Delete(tempPath);

                Debug.Log($"[SaveManager] Zapisano stan gry (Dzień {state.day}) w: {finalPath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Błąd podczas zapisu gry: {ex.Message}");
            }
        }

        public static GameState LoadGame()
        {
            string path = GetPath(SaveFileName);
            if (!File.Exists(path)) return null;

            try
            {
                string json = File.ReadAllText(path);
                GameState loadedState = JsonUtility.FromJson<GameState>(json);
                loadedState?.OnAfterDeserialization();
                return loadedState;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Błąd podczas odczytu zapisu: {ex.Message}");
                return null;
            }
        }

        public static void DeleteSave()
        {
            string path = GetPath(SaveFileName);
            if (File.Exists(path))
                File.Delete(path);
        }

        // --- Zapis i odczyt profilu między przejściami (profile.json) ---

        public static PlayerProfile LoadProfile()
        {
            string path = GetPath(ProfileFileName);
            if (!File.Exists(path))
                return new PlayerProfile();

            try
            {
                string json = File.ReadAllText(path);
                return JsonUtility.FromJson<PlayerProfile>(json) ?? new PlayerProfile();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Błąd podczas odczytu profilu: {ex.Message}");
                return new PlayerProfile();
            }
        }

        public static void SaveProfile(PlayerProfile profile)
        {
            if (profile == null) return;

            try
            {
                string json = JsonUtility.ToJson(profile, prettyPrint: true);
                File.WriteAllText(GetPath(ProfileFileName), json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Błąd podczas zapisu profilu: {ex.Message}");
            }
        }
    }
}
