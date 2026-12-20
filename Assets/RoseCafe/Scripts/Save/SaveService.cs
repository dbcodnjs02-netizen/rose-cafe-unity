using System;
using System.IO;
using UnityEngine;

namespace RoseCafe
{
    /// <summary>세이브 파일 하나를 읽고 쓴다. 쓰다가 앱이 꺼져도 이전 세이브가 남도록 임시 파일을 거친다.</summary>
    public class SaveService
    {
        /// <summary>테스트가 실제 세이브를 건드리지 않도록 경로를 바꿀 때만 쓴다.</summary>
        public static string PathOverride;
        public static string DefaultPath => PathOverride ?? Path.Combine(Application.persistentDataPath, "rosecafe_save.json");

        readonly string path;
        public string FilePath => path;

        public SaveService(string path = null) { this.path = path ?? DefaultPath; }

        /// <summary>세이브가 없거나 읽을 수 없으면 null. 읽을 수 없는 파일은 .broken으로 남겨 둔다.</summary>
        public SaveData Load()
        {
            if (!File.Exists(path)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null || data.version < 1 || data.version > SaveData.CurrentVersion) throw new InvalidDataException("지원하지 않는 세이브 버전");
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"세이브를 읽지 못해 새로 시작합니다. 원본은 {path}.broken에 보관합니다. ({e.Message})");
                try { File.Copy(path, path + ".broken", true); } catch (IOException) { }
                return null;
            }
        }

        public bool Save(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning($"저장하지 못했습니다: {e.Message}");
                return false;
            }
        }

        public void Delete() { if (File.Exists(path)) File.Delete(path); }
    }
}
