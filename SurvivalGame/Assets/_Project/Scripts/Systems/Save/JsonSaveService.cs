using System;
using System.IO;
using UnityEngine;

namespace SurvivalGame.Systems.Save
{
    public enum SaveLoadStatus
    {
        NoSaveFound,
        LoadedPrimary,
        RestoredFromBackup,
        BothCorrupted
    }

    /// <summary>
    /// Dịch vụ Pure C# quản lý file lưu chính (survival_save.json) và bản backup mốc 05:00
    /// (survival_save_backup.json) trong Application.persistentDataPath (D-08 / AC-101).
    /// </summary>
    public static class JsonSaveService
    {
        private const string PrimaryFileName = "survival_save.json";
        private const string BackupFileName = "survival_save_backup.json";

        public static string PrimarySavePath => Path.Combine(Application.persistentDataPath, PrimaryFileName);
        public static string BackupSavePath => Path.Combine(Application.persistentDataPath, BackupFileName);

        public static bool Save(GameSaveData data, bool alsoWriteDawnBackup)
        {
            if (data == null) return false;

            data.saveVersion = 1;
            data.savedAtUtc = DateTime.UtcNow.ToString("O");

            string json = JsonUtility.ToJson(data, prettyPrint: true);
            bool primaryOk = WriteFileSafe(PrimarySavePath, json);

            if (alsoWriteDawnBackup && primaryOk)
            {
                WriteFileSafe(BackupSavePath, json);
            }

            return primaryOk;
        }

        public static SaveLoadStatus TryLoad(out GameSaveData data)
        {
            bool primaryExists = File.Exists(PrimarySavePath);
            bool backupExists = File.Exists(BackupSavePath);

            if (!primaryExists && !backupExists)
            {
                data = null;
                return SaveLoadStatus.NoSaveFound;
            }

            // 1. Ưu tiên đọc file chính
            if (primaryExists && TryReadAndValidate(PrimarySavePath, out data))
            {
                return SaveLoadStatus.LoadedPrimary;
            }

            // 2. File chính bị hỏng/thiếu -> tự động khôi phục từ bản backup 05:00 gần nhất (AC-101)
            if (backupExists && TryReadAndValidate(BackupSavePath, out data))
            {
                WriteFileSafe(PrimarySavePath, JsonUtility.ToJson(data, prettyPrint: true));
                Debug.LogWarning("[JsonSaveService] File lưu chính bị lỗi -> đã tự động khôi phục từ bản backup 05:00!");
                return SaveLoadStatus.RestoredFromBackup;
            }

            // 3. Cả 2 file đều hỏng
            data = null;
            Debug.LogError("[JsonSaveService] Cả file lưu chính và bản backup đều bị hỏng!");
            return SaveLoadStatus.BothCorrupted;
        }

        public static bool HasActiveMatchSave()
        {
            SaveLoadStatus status = TryLoad(out GameSaveData data);
            return (status == SaveLoadStatus.LoadedPrimary || status == SaveLoadStatus.RestoredFromBackup)
                && data != null
                && data.hasActiveMatch;
        }

        /// <summary>
        /// Tạo mới file lưu sạch khi cả 2 file lưu bị hỏng (AC-101).
        /// </summary>
        public static GameSaveData CreateCleanSave()
        {
            DeleteFileIfExists(PrimarySavePath);
            DeleteFileIfExists(BackupSavePath);

            GameSaveData clean = new GameSaveData { hasActiveMatch = false };
            Save(clean, alsoWriteDawnBackup: true);
            return clean;
        }

        private static bool TryReadAndValidate(string path, out GameSaveData data)
        {
            data = null;
            try
            {
                string raw = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(raw)) return false;

                GameSaveData parsed = JsonUtility.FromJson<GameSaveData>(raw);
                if (parsed == null || parsed.saveVersion <= 0) return false;

                data = parsed;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Không đọc được file '{path}': {ex.Message}");
                return false;
            }
        }

        private static bool WriteFileSafe(string targetPath, string content)
        {
            try
            {
                string dir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string tempPath = targetPath + ".tmp";
                File.WriteAllText(tempPath, content);

                if (File.Exists(targetPath))
                    File.Delete(targetPath);

                File.Move(tempPath, targetPath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonSaveService] Lỗi ghi file '{targetPath}': {ex.Message}");
                return false;
            }
        }

        private static void DeleteFileIfExists(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Không thể xóa '{path}': {ex.Message}");
            }
        }
    }
}