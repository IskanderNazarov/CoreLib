using System;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Services._Saving {
    /// <summary>
    /// Локальное сохранение данных в JSON-файлы в Application.persistentDataPath для мобильных платформ.
    /// </summary>
    public class DataSaver_Mobile : IDataSaver {
        private readonly string _saveFolder;

        public DataSaver_Mobile() {
            _saveFolder = Path.Combine(Application.persistentDataPath, "Saves");
            if (!Directory.Exists(_saveFolder)) {
                Directory.CreateDirectory(_saveFolder);
            }
        }

        public UniTask<string> Load(string key) {
            var path = GetSavePath(key);
            var json = string.Empty;

            try {
                if (File.Exists(path)) {
                    json = File.ReadAllText(path);
                }
            }
            catch (Exception ex) {
                Debug.LogError($"[DataSaver_Mobile] Failed to load '{key}' from '{path}': {ex.Message}");
            }

            return UniTask.FromResult(json);
        }

        public void Save(string key, string json) {
            var path = GetSavePath(key);
            try {
                if (!Directory.Exists(_saveFolder)) {
                    Directory.CreateDirectory(_saveFolder);
                }
                File.WriteAllText(path, json);
            }
            catch (Exception ex) {
                Debug.LogError($"[DataSaver_Mobile] Failed to save '{key}' to '{path}': {ex.Message}");
            }
        }

        public void Delete(string key) {
            var path = GetSavePath(key);
            try {
                if (File.Exists(path)) {
                    File.Delete(path);
                }
            }
            catch (Exception ex) {
                Debug.LogError($"[DataSaver_Mobile] Failed to delete '{key}' at '{path}': {ex.Message}");
            }
        }

        private string GetSavePath(string key) {
            return Path.Combine(_saveFolder, $"{key}.json");
        }
    }
}
