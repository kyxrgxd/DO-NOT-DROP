using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Depot
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class StationPreview : MonoBehaviour
    {
        public StationStyle style;
        public int seed = 4086;
        [Tooltip("Call — телефоны. Return — депо. Harbour — речной вокзал при отливе. Cinema — кинотеатр. Номера залов с аппаратами и экранами зависят от Seed.")]
        public Contract contract;
        public bool showPreview = true;

        FurnitureAnchor[] anchors;

        // Called before creating the first shift. The host, clients, visibility
        // probes and generated meshes then all read the same scene layout.
        public void ApplyLayout()
        {
            anchors = GetComponentsInChildren<FurnitureAnchor>(true);
            for (int room = 0; room < StationMap.Halls.Length; room++)
            {
                var hall = StationMap.Halls[room];
                var items = (StationMap.Fixture[])hall.defaults.Clone();
                foreach (var anchor in anchors)
                    if (anchor.room == room && anchor.Valid) items[anchor.slot] = anchor.Read();
                if (!hall.TryPlace(items))
                {
                    if (Application.isPlaying) hall.Reset();
                    Debug.LogWarning($"Зал {room:00}. Мебель пересекает стену, проход, место появления или другой предмет. " +
                        "Возвращена предыдущая допустимая расстановка.", this);
                }
            }
#if UNITY_EDITOR
            if (!Application.isPlaying)
                foreach (var anchor in anchors)
                    if (anchor.Valid) anchor.Align(StationMap.Halls[anchor.room].fixtures[anchor.slot]);
#endif
        }

#if UNITY_EDITOR
        Station station;
        GameObject generated;
        StationStyle previousStyle;
        Contract previousContract;
        int previousSeed, previousRevision;
        bool dirty;

        void OnEnable()
        {
            dirty = true;
            EditorApplication.update += Refresh;
            EditorApplication.playModeStateChanged += PlayModeChanged;
            Undo.undoRedoPerformed += OnValidate;
        }

        void OnDisable()
        {
            EditorApplication.update -= Refresh;
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            Undo.undoRedoPerformed -= OnValidate;
            Clear();
        }

        void OnDestroy() => Clear();

        void PlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Clear();
            if (change == PlayModeStateChange.EnteredEditMode) dirty = true;
        }

        void OnValidate() => dirty = true;

        [ContextMenu("Create furniture handles")]
        public void CreateAnchors()
        {
            if (Application.isPlaying) return;
            var existing = GetComponentsInChildren<FurnitureAnchor>(true);
            Transform group;
            if (existing.Length > 0) group = existing[0].transform.parent.parent;
            else
            {
                group = new GameObject("Мебель   /   XZ • поворот Y 90°").transform;
                group.SetParent(transform, false);
                Undo.RegisterCreatedObjectUndo(group.gameObject, "Create station furniture");
            }

            // Preserve slot identity and authored offsets when extending an existing scene.
            for (int i = 0; i < StationMap.Halls.Length; i++)
            {
                string roomName = $"Зал {i:00}";
                Transform room = null;
                foreach (var anchor in existing)
                    if (anchor.room == i) { room = anchor.transform.parent; break; }
                if (!room)
                    foreach (Transform child in group)
                        if (child.name == roomName) { room = child; break; }
                if (!room)
                {
                    room = new GameObject(roomName).transform;
                    room.SetParent(group, false);
                    Undo.RegisterCreatedObjectUndo(room.gameObject, "Create furniture group");
                }
                if (room.localPosition != ShiftState.Center(i))
                {
                    Undo.RecordObject(room, "Align furniture group");
                    room.localPosition = ShiftState.Center(i);
                }
                var items = StationMap.Halls[i].defaults;
                for (int j = 0; j < items.Length; j++)
                {
                    if (items[j].kind == FurnitureKind.Counter) continue;
                    bool found = false;
                    foreach (var entry in existing)
                        if (entry.room == i && entry.slot == j) { found = true; break; }
                    if (found) continue;
                    var node = new GameObject($"{j + 1:00}   {items[j].kind}").transform;
                    node.SetParent(room, false);
                    var anchor = node.gameObject.AddComponent<FurnitureAnchor>();
                    anchor.room = i;
                    anchor.slot = j;
                    anchor.Align(items[j]);
                    Undo.RegisterCreatedObjectUndo(node.gameObject, "Add station furniture");
                }
            }
            dirty = true;
        }

        // Changes are consumed on the main editor thread, never inside validation.
        void Refresh()
        {
            if (!this || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode ||
                EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!showPreview) { if (station!=null) Clear(); return; }
            // While dragging, only draw the footprint. Regenerate once on release.
            if (GUIUtility.hotControl!=0) return;
            if (anchors!=null)
                foreach (var anchor in anchors)
                    if (!anchor || anchor.transform.hasChanged) { dirty = true; break; }
            if (dirty || previousSeed!=seed || previousContract!=contract ||
                style!=previousStyle || style && style.revision!=previousRevision)
                Rebuild();
        }
#endif

        [ContextMenu("Rebuild station preview")]
        public void Rebuild()
        {
#if UNITY_EDITOR
            ReleasePreview();
            if (!isActiveAndEnabled || !showPreview || EditorApplication.isPlayingOrWillChangePlaymode ||
                !gameObject.scene.isLoaded || EditorUtility.IsPersistent(this)) return;
            dirty = false;
            previousSeed = seed;
            previousContract = contract;
            previousStyle = style;
            previousRevision = style ? style.revision : 0;
            generated = new GameObject("Station preview") {hideFlags=HideFlags.HideAndDontSave};
            generated.transform.SetParent(transform,false);
            try
            {
                ApplyLayout();
                var state = new Shift(seed, contract: contract).State;
                station = new Station(generated.transform,state,style);
                SceneView.RepaintAll();
            }
            catch
            {
                Clear();
                throw;
            }
#endif
        }

#if UNITY_EDITOR
        void ReleasePreview()
        {
            if (generated) DestroyImmediate(generated);
            generated = null;
            station?.Dispose();
            station = null;
        }
#endif

        public void Clear()
        {
#if UNITY_EDITOR
            ReleasePreview();
            if (!Application.isPlaying)
                foreach (var hall in StationMap.Halls) hall.Reset();
#endif
        }
    }
}
