// Garbage Unity Tools - PackageBatchImporter
// フォルダ内の .unitypackage をまとめて順番にインポートする。
// メニュー: Tools > Garbage Unity Tools > Package Batch Importer
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GarbageUnityTools.PackageBatchImporter
{
    public class PackageBatchImporterWindow : EditorWindow
    {
        private string _folder = "";
        private bool _includeSubfolders = true;
        private Vector2 _scroll;
        private List<string> _packages = new List<string>();
        private readonly HashSet<string> _selected = new HashSet<string>();

        [MenuItem("Tools/Garbage Unity Tools/Package Batch Importer")]
        public static void Open()
        {
            GetWindow<PackageBatchImporterWindow>("Package Importer");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Package Batch Importer (Garbage Unity Tools)", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "フォルダを選ぶと中の .unitypackage を一覧表示します。チェックしたものを上から順に、確認ダイアログなしでインポートします。",
                MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                _folder = EditorGUILayout.TextField("フォルダ", _folder);
                if (GUILayout.Button("選ぶ", GUILayout.Width(60)))
                {
                    string picked = EditorUtility.OpenFolderPanel("unitypackage のあるフォルダ", _folder, "");
                    if (!string.IsNullOrEmpty(picked))
                    {
                        _folder = picked;
                        RefreshList();
                    }
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                _includeSubfolders = EditorGUILayout.ToggleLeft("サブフォルダも含める", _includeSubfolders, GUILayout.Width(160));
                if (GUILayout.Button("一覧を更新", GUILayout.Width(90))) RefreshList();
                if (GUILayout.Button("全部チェック", GUILayout.Width(90)))
                    foreach (var p in _packages) _selected.Add(p);
                if (GUILayout.Button("全部外す", GUILayout.Width(80)))
                    _selected.Clear();
            }

            EditorGUILayout.LabelField($"{_packages.Count} 件中 {_selected.Count} 件を選択中");

            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            foreach (string path in _packages)
            {
                bool on = _selected.Contains(path);
                bool now = EditorGUILayout.ToggleLeft(
                    Path.GetFileName(path) + "   (" + Path.GetDirectoryName(path) + ")", on);
                if (now != on)
                {
                    if (now) _selected.Add(path);
                    else _selected.Remove(path);
                }
            }
            EditorGUILayout.EndScrollView();

            GUI.enabled = _selected.Count > 0;
            if (GUILayout.Button($"選択した {_selected.Count} 件をインポート", GUILayout.Height(30)))
            {
                if (EditorUtility.DisplayDialog("Package Batch Importer",
                    $"{_selected.Count} 件の unitypackage を確認なしで順番にインポートします。よろしいですか？",
                    "インポート", "やめる"))
                {
                    ImportSelected();
                }
            }
            GUI.enabled = true;
        }

        private void RefreshList()
        {
            _packages.Clear();
            _selected.Clear();
            if (string.IsNullOrEmpty(_folder) || !Directory.Exists(_folder)) return;
            var option = _includeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            _packages.AddRange(Directory.GetFiles(_folder, "*.unitypackage", option));
            _packages.Sort(System.StringComparer.OrdinalIgnoreCase);
            foreach (var p in _packages) _selected.Add(p);
        }

        private void ImportSelected()
        {
            var queue = new List<string>();
            foreach (var p in _packages)
                if (_selected.Contains(p)) queue.Add(p);

            int done = 0;
            try
            {
                foreach (string path in queue)
                {
                    EditorUtility.DisplayProgressBar("Package Batch Importer",
                        $"{Path.GetFileName(path)} ({done + 1}/{queue.Count})",
                        (float)done / queue.Count);
                    // interactive=false で確認ダイアログなしに全内容をインポート
                    AssetDatabase.ImportPackage(path, false);
                    done++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            EditorUtility.DisplayDialog("Package Batch Importer",
                $"{done} 件のインポートが終わりました。", "OK");
        }
    }
}
