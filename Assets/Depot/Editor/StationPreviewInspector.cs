using UnityEditor;
using UnityEngine;

namespace Depot
{
    [CustomEditor(typeof(StationPreview))]
    public sealed class StationPreviewInspector : Editor
    {
        int hall;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var preview = (StationPreview)target;
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Обновить станцию")) preview.Rebuild();
                EditorGUILayout.Space();
                hall = EditorGUILayout.IntSlider("Зал", hall, 0, 15);
                if (GUILayout.Button("Показать зал в Scene")) Focus(hall);
                EditorGUILayout.HelpBox("Раскройте «Мебель» в Hierarchy. Передвигайте предметы по X и Z. " +
                    "Поворот вокруг Y округляется до 90°. Недопустимая позиция откатится после отпускания мыши.",
                    MessageType.Info);
                var items = preview.GetComponentsInChildren<FurnitureAnchor>(true);
                foreach (var item in items)
                    if (item.room == hall && GUILayout.Button("Выбрать   " + item.name))
                        Selection.activeGameObject = item.gameObject;
            }
        }

        internal static void Focus(int hall)
        {
            var view = SceneView.lastActiveSceneView;
            if (!view) return;
            var target = ShiftState.Center(hall) + Vector3.up * 1.45f;
            view.LookAt(target, Quaternion.Euler(9, -18, 0), 1.45f, false, true);
            view.Focus();
        }
    }
}
