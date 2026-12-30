// Garbage Unity Tools - HierarchyComponents
// Hierarchy の各オブジェクト行の右側に、付いているコンポーネントのアイコンを表示する。
// メニュー: Tools > Garbage Unity Tools > Hierarchy Components > 有効/無効, Transformも表示
using UnityEditor;
using UnityEngine;

namespace GarbageUnityTools.HierarchyComponents
{
    [InitializeOnLoad]
    public static class HierarchyComponentIcons
    {
        private const string EnabledKey = "HierarchyComponents.Enabled";
        private const string ShowTransformKey = "HierarchyComponents.ShowTransform";
        private const float IconSize = 16f;
        private const float IconSpacing = 2f;
        private const int MaxIcons = 12;

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledKey, true);
            set => EditorPrefs.SetBool(EnabledKey, value);
        }

        private static bool ShowTransform
        {
            get => EditorPrefs.GetBool(ShowTransformKey, false);
            set => EditorPrefs.SetBool(ShowTransformKey, value);
        }

        static HierarchyComponentIcons()
        {
            EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyItemGUI;
        }

        [MenuItem("Tools/Garbage Unity Tools/Hierarchy Components/有効")]
        private static void ToggleEnabled()
        {
            Enabled = !Enabled;
            EditorApplication.RepaintHierarchyWindow();
        }

        [MenuItem("Tools/Garbage Unity Tools/Hierarchy Components/有効", true)]
        private static bool ToggleEnabledValidate()
        {
            Menu.SetChecked("Tools/Garbage Unity Tools/Hierarchy Components/有効", Enabled);
            return true;
        }

        [MenuItem("Tools/Garbage Unity Tools/Hierarchy Components/Transformも表示")]
        private static void ToggleTransform()
        {
            ShowTransform = !ShowTransform;
            EditorApplication.RepaintHierarchyWindow();
        }

        [MenuItem("Tools/Garbage Unity Tools/Hierarchy Components/Transformも表示", true)]
        private static bool ToggleTransformValidate()
        {
            Menu.SetChecked("Tools/Garbage Unity Tools/Hierarchy Components/Transformも表示", ShowTransform);
            return true;
        }

        private static void OnHierarchyItemGUI(int instanceID, Rect selectionRect)
        {
            if (!Enabled) return;
            var go = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
            if (go == null) return;

            var components = go.GetComponents<Component>();
            // 右端から左へ並べる
            float x = selectionRect.xMax - IconSize - 2f;
            int drawn = 0;

            for (int i = components.Length - 1; i >= 0 && drawn < MaxIcons; i--)
            {
                var comp = components[i];
                if (!ShowTransform && comp is Transform) continue;

                var rect = new Rect(x, selectionRect.y + (selectionRect.height - IconSize) / 2f,
                    IconSize, IconSize);

                if (comp == null)
                {
                    // Missing Script
                    var warn = EditorGUIUtility.IconContent("console.warnicon.sml");
                    GUI.Label(rect, new GUIContent(warn.image, "Missing Script"));
                }
                else
                {
                    var content = EditorGUIUtility.ObjectContent(comp, comp.GetType());
                    string label = comp.GetType().Name;
                    if (comp is Behaviour behaviour && !behaviour.enabled)
                        label += " (無効)";
                    var prevColor = GUI.color;
                    if (comp is Behaviour b && !b.enabled)
                        GUI.color = new Color(1f, 1f, 1f, 0.35f);
                    GUI.Label(rect, new GUIContent(content.image, label));
                    GUI.color = prevColor;
                }

                x -= IconSize + IconSpacing;
                drawn++;
            }

            // アイコンが多すぎて省略した場合は「+n」を出す
            int total = 0;
            foreach (var comp in components)
                if (ShowTransform || !(comp is Transform)) total++;
            if (total > MaxIcons)
            {
                var rect = new Rect(x - 28f, selectionRect.y, 28f, selectionRect.height);
                GUI.Label(rect, $"+{total - MaxIcons}", EditorStyles.miniLabel);
            }
        }
    }
}
