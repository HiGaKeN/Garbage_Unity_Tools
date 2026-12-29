// Garbage Unity Tools - AssetDateOrganizer
// アセットをインポートした日時を GUID ごとに記録する。
// v03: 日付だけでなく時刻と追加順の通し番号も記録し、「新しく追加した順」に並べられるようにした。
// 記録先: ProjectSettings/AssetImportDates.json （Assets の外なのでインポート対象にならない）
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GarbageUnityTools.AssetDateOrganizer
{
    [Serializable]
    public class AssetImportDateEntry
    {
        public string guid;
        public string date; // v02以前: yyyy-MM-dd / v03以降: yyyy-MM-dd HH:mm:ss
        public long seq;    // 追加順の通し番号（同じ時刻にまとめて入った分も順番が分かる）
    }

    [Serializable]
    public class AssetImportDateData
    {
        public List<AssetImportDateEntry> entries = new List<AssetImportDateEntry>();
    }

    public static class AssetImportDateStore
    {
        private static string FilePath =>
            Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "ProjectSettings", "AssetImportDates.json");

        private static Dictionary<string, AssetImportDateEntry> _cache;
        private static long _nextSeq = 1;

        public static Dictionary<string, AssetImportDateEntry> Load()
        {
            if (_cache != null) return _cache;
            _cache = new Dictionary<string, AssetImportDateEntry>();
            try
            {
                if (File.Exists(FilePath))
                {
                    var data = JsonUtility.FromJson<AssetImportDateData>(File.ReadAllText(FilePath));
                    if (data?.entries != null)
                        foreach (var e in data.entries)
                            if (!string.IsNullOrEmpty(e.guid))
                            {
                                _cache[e.guid] = e;
                                if (e.seq >= _nextSeq) _nextSeq = e.seq + 1;
                            }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Garbage Unity Tools] 記録の読み込みに失敗: {ex.Message}");
            }
            return _cache;
        }

        public static void Save()
        {
            var data = new AssetImportDateData();
            foreach (var kv in Load()) data.entries.Add(kv.Value);
            data.entries.Sort((a, b) =>
            {
                int c = string.Compare(a.date, b.date, StringComparison.Ordinal);
                return c != 0 ? c : a.seq.CompareTo(b.seq);
            });
            File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        }

        // まだ記録がなければ今の日時で記録する（再インポートでは上書きしない）
        public static bool RecordIfNew(string assetPath)
        {
            if (!assetPath.StartsWith("Assets/")) return false;
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid)) return false;
            var map = Load();
            if (map.ContainsKey(guid)) return false;
            map[guid] = new AssetImportDateEntry
            {
                guid = guid,
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                seq = _nextSeq++
            };
            return true;
        }

        public static AssetImportDateEntry GetEntry(string guid)
        {
            return Load().TryGetValue(guid, out var e) ? e : null;
        }

        // 日付部分だけ（yyyy-MM-dd）。記録がなければ null
        public static string GetDate(string guid)
        {
            var e = GetEntry(guid);
            if (e == null || string.IsNullOrEmpty(e.date)) return null;
            return e.date.Length >= 10 ? e.date.Substring(0, 10) : e.date;
        }

        // 存在しない GUID の記録を掃除する
        public static int Cleanup()
        {
            var map = Load();
            var dead = new List<string>();
            foreach (var guid in map.Keys)
                if (string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid)))
                    dead.Add(guid);
            foreach (var guid in dead) map.Remove(guid);
            if (dead.Count > 0) Save();
            return dead.Count;
        }
    }

    public class AssetImportDateRecorder : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets,
            string[] movedAssets, string[] movedFromAssetPaths)
        {
            bool changed = false;
            foreach (var path in importedAssets)
            {
                // フォルダ自体は対象外
                if (AssetDatabase.IsValidFolder(path)) continue;
                if (AssetImportDateStore.RecordIfNew(path)) changed = true;
            }
            if (changed) AssetImportDateStore.Save();
        }
    }
}
