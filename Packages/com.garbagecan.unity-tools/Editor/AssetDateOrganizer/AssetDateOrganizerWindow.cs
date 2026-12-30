// Garbage Unity Tools - AssetDateOrganizer
// インポートした日付ごとに、一番上のフォルダ（UnityPackage の最初のフォルダ）でまとめて表示する。
// v03: 「表示順」で新しく追加した順／古く追加した順／名前順に切り替え可能。
//      「グループ化せず一覧表示」で、日付やフォルダで分けずに追加順のまま全件並べられる。
// メニュー: Tools > Garbage Unity Tools > Asset Date Organizer
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GarbageUnityTools.AssetDateOrganizer
{
    public class AssetDateOrganizerWindow : EditorWindow
    {
        private class Item
        {
            public string path;
            public string date;      // yyyy-MM-dd（不明なら null）
            public string timestamp; // yyyy-MM-dd HH:mm:ss（v02以前の記録は日付のみ）
            public long seq;
        }

        private static readonly string[] SortLabels =
            { "新しく追加した順", "古く追加した順", "名前順" };

        private string _search = "";
        private Vector2 _scroll;
        private readonly Dictionary<string, bool> _foldouts = new Dictionary<string, bool>();
        private int _sortMode = 0; // 0=新しい順 1=古い順 2=名前順
        private bool _showUnknown = true;
        private bool _groupByTopFolder = true;
        private bool _flatList = false;

        [MenuItem("Tools/Garbage Unity Tools/Asset Date Organizer")]
        public static void Open()
        {
            GetWindow<AssetDateOrganizerWindow>("Asset Dates");
        }

        // Assets/Foo/Bar/baz.png -> "Foo"、Assets/baz.png -> "(直下)"
        private static string TopFolder(string path)
        {
            var parts = path.Split('/');
            return parts.Length >= 3 ? parts[1] : "(直下)";
        }

        // 追加順の比較。日付不明は常に最後。
        private int CompareByAdded(Item a, Item b)
        {
            if (a.timestamp == null && b.timestamp == null)
                return string.Compare(a.path, b.path, StringComparison.OrdinalIgnoreCase);
            if (a.timestamp == null) return 1;
            if (b.timestamp == null) return -1;
            int c = string.Compare(a.timestamp, b.timestamp, StringComparison.Ordinal);
            if (c == 0) c = a.seq.CompareTo(b.seq);
            if (c == 0) c = string.Compare(a.path, b.path, StringComparison.OrdinalIgnoreCase);
            return _sortMode == 0 ? -c : c; // 新しい順なら逆転
        }

        private void SortItems(List<Item> items)
        {
            if (_sortMode == 2)
                items.Sort((a, b) =>
                    string.Compare(a.path, b.path, StringComparison.OrdinalIgnoreCase));
            else
                items.Sort(CompareByAdded);
        }

        private void DrawItemRow(Item item, bool showTimestamp)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                var icon = AssetDatabase.GetCachedIcon(item.path);
                GUILayout.Label(icon, GUILayout.Width(18), GUILayout.Height(18));
                if (GUILayout.Button(Path.GetFileName(item.path), EditorStyles.label))
                {
                    var obj = AssetDatabase.LoadMainAssetAtPath(item.path);
                    Selection.activeObject = obj;
                    EditorGUIUtility.PingObject(obj);
                }
                GUILayout.FlexibleSpace();
                if (showTimestamp)
                    EditorGUILayout.LabelField(
                        item.timestamp ?? "日付不明",
                        EditorStyles.miniLabel, GUILayout.Width(130));
                EditorGUILayout.LabelField(Path.GetDirectoryName(item.path),
                    EditorStyles.miniLabel, GUILayout.Width(260));
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Asset Date Organizer (Garbage Unity Tools)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "アセットをインポートした日付ごとに、一番上のフォルダでまとめて表示します。導入前からあったアセットは「日付不明」に入ります。",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                _search = EditorGUILayout.TextField("検索", _search);
                if (GUILayout.Button("更新", GUILayout.Width(60))) Repaint();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                _sortMode = EditorGUILayout.Popup("表示順", _sortMode, SortLabels,
                    GUILayout.Width(240));
                _showUnknown = EditorGUILayout.ToggleLeft("日付不明も表示", _showUnknown,
                    GUILayout.Width(140));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                _flatList = EditorGUILayout.ToggleLeft("グループ化せず一覧表示", _flatList,
                    GUILayout.Width(190));
                using (new EditorGUI.DisabledScope(_flatList))
                {
                    _groupByTopFolder = EditorGUILayout.ToggleLeft(
                        "一番上のフォルダでまとめる", _groupByTopFolder, GUILayout.Width(200));
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("消えたアセットの記録を掃除", GUILayout.Width(190)))
                {
                    int removed = AssetImportDateStore.Cleanup();
                    EditorUtility.DisplayDialog("Garbage Unity Tools",
                        $"{removed} 件の古い記録を削除しました。", "OK");
                }
            }

            // 全アセットを集める
            var items = new List<Item>();
            string[] guids = AssetDatabase.FindAssets("", new[] { "Assets" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) continue;
                if (!string.IsNullOrEmpty(_search) &&
                    path.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0) continue;

                var entry = AssetImportDateStore.GetEntry(guid);
                var item = new Item
                {
                    path = path,
                    timestamp = entry?.date,
                    date = AssetImportDateStore.GetDate(guid),
                    seq = entry?.seq ?? 0
                };
                if (item.date == null && !_showUnknown) continue;
                items.Add(item);
            }

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            if (_flatList)
            {
                // グループ化せず、表示順のまま全件並べる
                SortItems(items);
                EditorGUILayout.LabelField($"{items.Count} 件", EditorStyles.miniLabel);
                foreach (var item in items) DrawItemRow(item, true);
                EditorGUILayout.EndScrollView();
                return;
            }

            // 日付 -> 一番上のフォルダ -> アイテム一覧
            var groups = new Dictionary<string, Dictionary<string, List<Item>>>();
            foreach (var item in items)
            {
                string date = item.date ?? "日付不明";
                string folder = _groupByTopFolder ? TopFolder(item.path) : "(すべて)";
                if (!groups.TryGetValue(date, out var byFolder))
                    groups[date] = byFolder = new Dictionary<string, List<Item>>();
                if (!byFolder.TryGetValue(folder, out var list))
                    byFolder[folder] = list = new List<Item>();
                list.Add(item);
            }

            var dates = new List<string>(groups.Keys);
            dates.Sort((a, b) =>
            {
                if (a == "日付不明") return 1;
                if (b == "日付不明") return -1;
                // 古く追加した順のときだけ日付を昇順に、それ以外は新しい日付を上に
                return _sortMode == 1
                    ? string.Compare(a, b, StringComparison.Ordinal)
                    : string.Compare(b, a, StringComparison.Ordinal);
            });

            foreach (string date in dates)
            {
                var byFolder = groups[date];
                int total = 0;
                foreach (var kv in byFolder) total += kv.Value.Count;

                if (!_foldouts.TryGetValue(date, out bool open)) open = true;
                _foldouts[date] = EditorGUILayout.Foldout(open, $"{date}  ({total} 件)", true);
                if (!_foldouts[date]) continue;

                // フォルダの並びも表示順に合わせる
                // （追加順のときは、そのフォルダで一番新しい／古いアセットを基準にする）
                var folders = new List<string>(byFolder.Keys);
                if (_sortMode == 2)
                {
                    folders.Sort(StringComparer.OrdinalIgnoreCase);
                }
                else
                {
                    foreach (var kv in byFolder) SortItems(kv.Value);
                    folders.Sort((x, y) => CompareByAdded(byFolder[x][0], byFolder[y][0]));
                }

                EditorGUI.indentLevel++;
                foreach (string folder in folders)
                {
                    var folderItems = byFolder[folder];
                    if (_sortMode == 2) SortItems(folderItems);
                    string key = date + "/" + folder;
                    if (!_foldouts.TryGetValue(key, out bool folderOpen)) folderOpen = false;

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        _foldouts[key] = EditorGUILayout.Foldout(folderOpen,
                            $"{folder}  ({folderItems.Count} 件)", true);
                        if (folder != "(直下)" && folder != "(すべて)" &&
                            GUILayout.Button("フォルダを表示", GUILayout.Width(100)))
                        {
                            var obj = AssetDatabase.LoadMainAssetAtPath("Assets/" + folder);
                            Selection.activeObject = obj;
                            EditorGUIUtility.PingObject(obj);
                        }
                    }
                    if (!_foldouts[key]) continue;

                    EditorGUI.indentLevel++;
                    foreach (var item in folderItems) DrawItemRow(item, _sortMode != 2);
                    EditorGUI.indentLevel--;
                }
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.EndScrollView();
        }
    }
}
