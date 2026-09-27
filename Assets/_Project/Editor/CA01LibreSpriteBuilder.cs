using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Whisper.Presentation;

namespace Whisper.Editor
{
    public static class CA01LibreSpriteBuilder
    {
        public const string Root = "Assets/_Project/Art/Sprites/chr_hushed_ca01";
        public const string PrefabPath = Root + "/ca01_character.prefab";
        public const string ScenePath = "Assets/_Project/Scenes/CA01AnimationPreview.unity";
        [Serializable] public class ClipSpec { public string name, action, direction, sheet; public int row, count; public float fps; public bool loop; public string[] frames; }
        [Serializable] public class Manifest { public int canvasWidth, canvasHeight; public float ppu, pivotX, pivotY; public ClipSpec[] clips; }

        [MenuItem("Whisper/CA01/Rebuild Animation Assets")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            var spec = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "/manifest.json"));
            Directory.CreateDirectory(Root + "/Clips");
            AssetDatabase.Refresh();
            var sprites = new Dictionary<string, Sprite>();
            foreach (var sheet in spec.clips.Select(c => c.sheet).Distinct())
            {
                string path = Root + "/" + sheet;
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Multiple;
                imp.spritePixelsPerUnit = spec.ppu; imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false; imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true; imp.maxTextureSize = 2048; imp.npotScale = TextureImporterNPOTScale.None;
                var settings = new TextureImporterSettings(); imp.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteExtrude = 0; imp.SetTextureSettings(settings);
                imp.GetSourceTextureWidthAndHeight(out int width, out int height);
                var slices = new List<SpriteMetaData>();
                foreach (var clip in spec.clips.Where(c => c.sheet == sheet))
                    for (int i = 0; i < clip.count; i++) slices.Add(new SpriteMetaData {
                        name = clip.frames[i], alignment = (int)SpriteAlignment.Custom,
                        pivot = new Vector2(spec.pivotX, spec.pivotY),
                        rect = new Rect(i * spec.canvasWidth, height - (clip.row + 1) * spec.canvasHeight, spec.canvasWidth, spec.canvasHeight) });
#pragma warning disable CS0618
                imp.spritesheet = slices.ToArray();
#pragma warning restore CS0618
                imp.SaveAndReimport();
                foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()) sprites[sprite.name] = sprite;
            }
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var c in spec.clips)
            {
                string path = Root + "/Clips/" + c.name + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
                clip.frameRate = c.fps;
                var keys = new ObjectReferenceKeyframe[c.count];
                for (int i = 0; i < c.count; i++) keys[i] = new ObjectReferenceKeyframe { time = i / c.fps, value = sprites[c.frames[i]] };
                // Unity's object-reference curve holds the last key for one sample automatically.
                AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding { path = "", type = typeof(SpriteRenderer), propertyName = "m_Sprite" }, keys);
                var cs = AnimationUtility.GetAnimationClipSettings(clip); cs.loopTime = c.loop;
                cs.startTime = 0f; cs.stopTime = c.count / c.fps; AnimationUtility.SetAnimationClipSettings(clip, cs);
                EditorUtility.SetDirty(clip); clips[c.name] = clip;
            }
            var controller = BuildController(spec, clips);
            var go = new GameObject("CA01_Character");
            go.AddComponent<SpriteRenderer>().sprite = sprites["chr_hushed_idle_f_01"];
            go.AddComponent<Animator>().runtimeAnimatorController = controller;
            go.AddComponent<CA01CharacterVisual>(); go.AddComponent<YSortRenderer>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath); UnityEngine.Object.DestroyImmediate(go);
            BuildPreview(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CA01] imported {sprites.Count} sprites, {clips.Count} clips, controller, prefab and preview scene.");
        }
        private static AnimatorController BuildController(Manifest spec, Dictionary<string, AnimationClip> clips)
        {
            string path = Root + "/ca01_character.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            // Rebuild only this generated controller; preserve its asset GUID and prefab references.
            var sm = controller.layers[0].stateMachine;
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            foreach (var s in sm.states) sm.RemoveState(s.state);
            controller.parameters = Array.Empty<AnimatorControllerParameter>();
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Facing", AnimatorControllerParameterType.Int);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            string[] actions = {"Death", "Hit", "Dash", "Attack", "Attack2", "Attack3", "Interact"};
            foreach (var a in actions) controller.AddParameter(a, AnimatorControllerParameterType.Trigger);
            var states = new Dictionary<string, AnimatorState>();
            int index = 0;
            foreach (var c in spec.clips) { var state = sm.AddState(c.name, new Vector3((index % 10) * 200, (index / 10) * 150)); state.motion = clips[c.name]; states[c.name] = state; index++; }
            sm.defaultState = states["idle_f"];
            string[] dirs = {"f", "b", "s"};
            for (int d = 0; d < 3; d++)
            {
                foreach (var action in actions)
                {
                    var target = states[action.ToLowerInvariant() + "_" + dirs[d]];
                    var t = sm.AddAnyStateTransition(target); t.duration = 0; t.hasExitTime = false; t.canTransitionToSelf = false;
                    t.AddCondition(AnimatorConditionMode.If, 0, action); t.AddCondition(AnimatorConditionMode.Equals, d, "Facing");
                    if (action != "Death") { t.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead"); var exit = target.AddTransition(states["idle_" + dirs[d]]); exit.hasExitTime = true; exit.exitTime = 1; exit.duration = 0; }
                }
            }
            var locomotion = spec.clips.Where(c => c.action == "idle" || c.action == "walk" || c.action == "run").ToArray();
            foreach (var from in locomotion)
                foreach (var to in locomotion)
                {
                    if (from.name == to.name) continue;
                    var t = states[from.name].AddTransition(states[to.name]); t.hasExitTime = false; t.duration = 0;
                    t.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
                    t.AddCondition(AnimatorConditionMode.Equals, Array.IndexOf(dirs, to.direction), "Facing");
                    if (to.action == "idle") t.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
                    if (to.action == "walk") { t.AddCondition(AnimatorConditionMode.Greater, 0.099f, "Speed"); t.AddCondition(AnimatorConditionMode.Less, 6f, "Speed"); }
                    if (to.action == "run") t.AddCondition(AnimatorConditionMode.Greater, 5.999f, "Speed");
                }
            EditorUtility.SetDirty(controller); return controller;
        }
        private static void BuildPreview(GameObject prefab)
        {
            // Rebuilding sprite assets must not replace an open, possibly edited preview scene.
            var existing = SceneManager.GetSceneByPath(ScenePath);
            if (existing.IsValid() && existing.isLoaded) return;
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var cameraGo = new GameObject("CA01 Preview Camera"); var camera = cameraGo.AddComponent<Camera>();
            cameraGo.tag = "MainCamera"; cameraGo.transform.position = new Vector3(0,1.25f,-10);
            camera.orthographic = true; camera.orthographicSize = 2.8125f;
            camera.allowHDR = false; camera.allowMSAA = false;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.055f,0.078f,0.125f);
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var preview = new GameObject("Animation Preview Controls").AddComponent<CA01AnimationPreview>();
            preview.character = hero.GetComponent<CA01CharacterVisual>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true); SceneManager.SetActiveScene(previous);
        }
        [MenuItem("Whisper/CA01/Open Animation Preview")]
        public static void OpenPreview() { EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive); }
        [MenuItem("Whisper/CA01/Attach Visual To Selected Player")]
        public static void Attach()
        {
            var player = Selection.activeGameObject;
            if (player == null || player.GetComponent<Whisper.Player.PlayerController>() == null) throw new InvalidOperationException("Select the PlayerController object first.");
            ConfigurePlayer(player);
        }
        public static void ConfigurePlayer(GameObject player)
        {
            if (player == null || player.GetComponent<Whisper.Player.PlayerController>() == null) throw new InvalidOperationException("A PlayerController is required.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Build CA01 animation assets first.");
            var placeholder = player.GetComponent<PrototypeVisual>();
            if (placeholder != null) Undo.DestroyObjectImmediate(placeholder);
            var indicator = player.transform.Find("Facing Indicator");
            if (indicator != null) Undo.DestroyObjectImmediate(indicator.gameObject);
            Undo.RecordObject(player.transform,"Configure CA01 scale"); player.transform.localScale = Vector3.one;
            var sr = player.GetComponent<SpriteRenderer>();
            if (sr != null) { Undo.RecordObject(sr,"Replace player visual"); sr.sprite = null; sr.enabled = false; }
            var sorter = player.GetComponent<YSortRenderer>();
            if (sorter != null) { Undo.RecordObject(sorter,"Use CA01 child sorting"); sorter.enabled = false; }
            if (player.GetComponentInChildren<CA01CharacterVisual>(true) == null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player.scene);
                Undo.RegisterCreatedObjectUndo(visual,"Attach CA01 visual"); visual.transform.SetParent(player.transform,false);
            }
            EditorSceneManager.MarkSceneDirty(player.scene);
        }
    }
}
