using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Depot
{
    public static class StationScene
    {
        public const string Path = "Assets/Scenes/Platform00.unity";
        const string Config = "Assets/Depot/Config/";
        const string Counter = "Assets/Depot/Art/Counter/";

        [MenuItem("DO NOT DROP/Open Platform 00", priority = 1)]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Path);
            Selection.activeObject = UnityEngine.Object.FindAnyObjectByType<StationPreview>();
            StationPreviewInspector.Focus(0);
        }

        // Initial import only. Subsequent builds consume the authored scene without rebuilding it.
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path))
                throw new InvalidOperationException("Platform 00 already exists. Open it for editing.");
            System.IO.Directory.CreateDirectory(Config);
            System.IO.Directory.CreateDirectory(Counter);
            System.IO.Directory.CreateDirectory("Assets/Depot/Prefabs");
            AssetDatabase.Refresh();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var app = Node("01   /   Смена").gameObject.AddComponent<DepotGame>();
            app.rules = Profile<ShiftSettings>("Shift");
            app.stationRoot = Node("02   /   Станция");
            app.layout = Node("Планировка и свет", app.stationRoot).gameObject.AddComponent<StationPreview>();
            app.layout.style = Profile<StationStyle>("Enamel");
            app.layout.CreateAnchors();
            app.fixtures = CreateDesk(app.stationRoot, app.layout.style);
            app.direction = NightDirection.CreateDefault(null);
            app.direction.name = "03   /   Перрон • меню и вступление";
            app.eye = Node("04   /   Камера игрока").gameObject.AddComponent<Camera>();
            app.eye.gameObject.AddComponent<AudioListener>();
            app.eye.tag = "MainCamera";
            app.eye.transform.position = new Vector3(0, 1.62f, -1.15f);
            app.eye.allowHDR = true;
            app.eye.nearClipPlane = .025f;
            app.eye.farClipPlane = 58;
            app.eye.fieldOfView = app.rules.fieldOfView;
            app.eye.backgroundColor = new Color(.028f, .05f, .06f);
            app.eye.clearFlags = CameraClearFlags.SolidColor;
            var data = app.eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            app.soundRoot = Node("05   /   Окружение и связь");
            app.screen = Node("06   /   Интерфейс и архив").gameObject.AddComponent<DepotInterface>();
            app.screen.book = Profile<StationChronicle>("Chronicle");
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new InvalidOperationException(Path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Path, true) };
            AssetDatabase.SaveAssets();
            Verify();
        }

        static T Profile<T>(string name) where T : ScriptableObject
        {
            var profile = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(profile, Config + name + ".asset");
            return profile;
        }

        static Transform Node(string name, Transform parent = null)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            return node;
        }

        static GameObject CreateDesk(Transform parent, StationStyle style)
        {
            var root = Node("BaggageDesk", parent);
            var light = Node("Зелёный свет • запекание", root).gameObject.AddComponent<CounterLighting>();
            light.transform.localPosition = new Vector3(0, 1.71f, -2.985f);
            var material = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Depot/Station/Resources/DepotEnamel.shader"));
            var grain = Station.Weathering();
            AssetDatabase.CreateAsset(grain, Counter + "Glaze.asset");
            material.SetTexture("_Grain", grain);
            material.SetFloat("_DeskLighting", 1);
            style.ApplyLighting(material);
            AssetDatabase.CreateAsset(material, Counter + "Bureau.mat");
            foreach (var mesh in Station.CounterParts())
            {
                var node = Node(mesh.name, root);
                var center = mesh.bounds.center;
                var verts = mesh.vertices;
                for (int i = 0; i < verts.Length; i++) verts[i] -= center;
                mesh.vertices = verts;
                mesh.RecalculateBounds();
                node.localPosition = center;
                AssetDatabase.CreateAsset(mesh, Counter + mesh.name + ".asset");
                node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                node.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            Bake(light);
            return PrefabUtility.SaveAsPrefabAssetAndConnect(root.gameObject,
                "Assets/Depot/Prefabs/BaggageDesk.prefab", InteractionMode.AutomatedAction)
                ? root.gameObject : throw new InvalidOperationException("Cannot create desk prefab");
        }

        [MenuItem("DO NOT DROP/Bake desk lighting", priority = 2)]
        static void BakeDesk()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<DepotGame>();
            if (!game || !game.fixtures) throw new InvalidOperationException("Open Platform00.unity");
            Bake(game.fixtures.GetComponentInChildren<CounterLighting>(true));
            AssetDatabase.SaveAssets();
        }

        static void Bake(CounterLighting lamp)
        {
            // Fixed diffuse contribution of the cashier lamp, stored in the spare UV channel.
            // No point light is needed at runtime. The torch and station pendants remain dynamic.
            var rgb = (Vector4)lamp.tint.linear;
            foreach (var part in lamp.transform.parent.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = part.sharedMesh;
                if (!AssetDatabase.GetAssetPath(mesh).StartsWith(Counter, StringComparison.Ordinal)) continue;
                var vertices = mesh.vertices;
                var normals = mesh.normals;
                var light = new List<Vector3>(vertices.Length);
                for (int i = 0; i < vertices.Length; i++)
                {
                    Vector3 delta = lamp.transform.position - part.transform.TransformPoint(vertices[i]);
                    float attenuation = Mathf.Clamp01(1 - delta.sqrMagnitude / (lamp.radius * lamp.radius));
                    float diffuse = Mathf.Max(0, Vector3.Dot(delta.normalized, part.transform.TransformDirection(normals[i])));
                    float energy = lamp.intensity * attenuation * attenuation * (.06f + .72f * diffuse);
                    light.Add((Vector3)rgb * (energy / Mathf.Max(.24f, delta.sqrMagnitude)));
                }
                Undo.RecordObject(mesh, "Bake desk lighting");
                mesh.SetUVs(1, light);
                EditorUtility.SetDirty(mesh);
            }
        }

        public static void UpgradeFurniture()
        {
            var scene = EditorSceneManager.OpenScene(Path);
            var app = UnityEngine.Object.FindAnyObjectByType<DepotGame>();
            app.layout.CreateAnchors();
            app.layout.ApplyLayout();
            app.layout.Clear();
            if (!EditorSceneManager.SaveScene(scene, Path)) throw new InvalidOperationException(Path);
            Verify();
        }

        public static void Verify()
        {
            var scene = EditorSceneManager.OpenScene(Path);
            var app = UnityEngine.Object.FindAnyObjectByType<DepotGame>();
            if (!app || !app.eye || !app.screen || !app.screen.book || !app.direction || !app.direction.HasMarks ||
                !app.rules || !app.layout || !app.layout.style || !app.soundRoot || !app.fixtures || !app.stationRoot)
                throw new InvalidOperationException("Missing scene bindings");
            var meshes = app.fixtures.GetComponentsInChildren<MeshFilter>();
            if (meshes.Length != 4) throw new InvalidOperationException("Missing desk mesh");
            foreach (var part in meshes)
                if (part.sharedMesh.uv2.Length != part.sharedMesh.vertexCount) throw new InvalidOperationException("Light bake missing");
            var anchors = app.layout.GetComponentsInChildren<FurnitureAnchor>(true);
            int permanent = app.layout.transform.childCount;
            int expected = 0;
            foreach (var hall in StationMap.Halls)
                foreach (var item in hall.defaults)
                    if (item.kind != FurnitureKind.Counter) ++expected;
            if (anchors.Length != expected) throw new InvalidOperationException($"Furniture count {anchors.Length} / {expected}");
            foreach (var anchor in anchors)
                if (!anchor.Valid || (anchor.transform.parent.position - ShiftState.Center(anchor.room)).sqrMagnitude > .001f)
                    throw new InvalidOperationException("Furniture outside hall " + anchor.name);
            foreach (var hall in StationMap.Halls)
                if (!hall.TryPlace((StationMap.Fixture[])hall.defaults.Clone()))
                    throw new InvalidOperationException("Blocked furnishing in " + Array.IndexOf(StationMap.Halls, hall));
            // A legal translation must feed the exact same footprint into preview and movement.
            var bench = Array.Find(anchors, a => a.room == 0 && a.Read().kind == FurnitureKind.Bench);
            Vector3 start = bench.transform.localPosition;
            var firstHall = StationMap.Halls[0];
            bench.transform.localPosition = new Vector3(2.40f, 0, 3.18f);
            app.layout.Rebuild();
            if (Mathf.Abs(firstHall.fixtures[bench.slot].x - 2.4f) > .001f)
                throw new InvalidOperationException("Furniture move ignored");
            var invalid = (StationMap.Fixture[])firstHall.fixtures.Clone();
            invalid[bench.slot] = new StationMap.Fixture(FurnitureKind.Bench,0,0);
            if (firstHall.TryPlace(invalid)) throw new InvalidOperationException("Blocked centre accepted");
            bench.transform.localPosition = start;
            app.layout.Rebuild();
            if (Mathf.Abs(firstHall.fixtures[bench.slot].x - start.x) > .001f)
                throw new InvalidOperationException("Furniture reset failed");
            Debug.Log("DEPOT_FURNITURE_OK move / reject / restore");
            var savedOrder = app.layout.contract;
            int savedSeed = app.layout.seed;
            app.layout.seed = 9;
            foreach (Contract job in Enum.GetValues(typeof(Contract)))
            {
                app.layout.contract = job;
                app.layout.Rebuild();
                var parts = app.layout.GetComponentsInChildren<MeshFilter>();
                if (parts.Length < (job == Contract.Call ? 18 : 16) ||
                    Array.Exists(parts, part => !part.sharedMesh || part.sharedMesh.vertexCount == 0))
                    throw new InvalidOperationException("Missing preview for " + job);
                Debug.Log($"DEPOT_PREVIEW_OK {job} / {parts.Length} meshes");
            }
            app.layout.contract = savedOrder;
            app.layout.seed = savedSeed;
            app.layout.Rebuild();
            int halls = app.layout.GetComponentsInChildren<MeshFilter>().Length;
            app.layout.Clear();
            if (halls < 16 || app.layout.transform.childCount != permanent) throw new InvalidOperationException("Preview lifecycle failed");
            Debug.Log($"DEPOT_SCENE_OK {scene.rootCount} roots / {halls} preview meshes / {meshes.Length} baked parts / {anchors.Length} anchors");
        }
    }
}
