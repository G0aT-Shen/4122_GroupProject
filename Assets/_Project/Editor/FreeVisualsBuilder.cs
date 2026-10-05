using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    public static class FreeVisualsBuilder
    {
        private const string Root = "Assets/_Project/Resources/FreeVisuals";
        [Serializable] private sealed class Clip { public string name, resource; public int width, height, columns, count; public float pivotX, pivotY, fps; public bool loop; }
        [Serializable] private sealed class Manifest { public float ppu; public Clip[] clips; }

        [MenuItem("Whisper/Art/Import CC0 Visual Library")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            Import("ca01-motion");
            Import("vfx");
            BuildMotionOverride();
            AssetDatabase.SaveAssets();
            Debug.Log("[FreeVisuals] Imported original CA01 motion adaptation and Kenney CC0 VFX.");
        }

        private static void Import(string manifestName)
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "/" + manifestName + ".json"));
            foreach (var clip in manifest.clips)
            {
                var path = "Assets/_Project/Resources/" + clip.resource + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing library image: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = manifest.ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteExtrude = 0;
                importer.SetTextureSettings(settings);
                importer.GetSourceTextureWidthAndHeight(out _, out var height);
                var slices = new SpriteMetaData[clip.count];
                for (var i = 0; i < slices.Length; i++)
                    slices[i] = new SpriteMetaData {
                        name = clip.name + "_" + i.ToString("D3"), alignment = (int)SpriteAlignment.Custom,
                        pivot = new Vector2(clip.pivotX, clip.pivotY),
                        rect = new Rect(i % clip.columns * clip.width, height - (i / clip.columns + 1) * clip.height, clip.width, clip.height)
                    };
#pragma warning disable CS0618
                importer.spritesheet = slices;
#pragma warning restore CS0618
                importer.SaveAndReimport();
            }
        }

        [MenuItem("Whisper/Art/Import Tide Hook Character Motion")]
        public static void BuildCharacterMotion()
        {
            AssetDatabase.Refresh();
            Import("ca01-motion");
            BuildMotionOverride();
            AssetDatabase.SaveAssets();
            Debug.Log("[CA01] Imported tide-hook motion and repaired character alpha.");
        }

        private static void BuildMotionOverride()
        {
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Root + "/ca01-motion.json"));
            var generated = new Dictionary<string, AnimationClip>();
            foreach (var spec in manifest.clips)
            {
                var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Resources/" + spec.resource + ".png")
                    .OfType<Sprite>().OrderBy(sprite => sprite.name, System.StringComparer.Ordinal).ToArray();
                if (sprites.Length != spec.count) throw new InvalidOperationException("Incomplete CA01 motion: " + spec.name);
                var path = Root + "/CA01Motion/" + spec.name + ".anim";
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
                clip.frameRate = spec.fps;
                var keys = new ObjectReferenceKeyframe[sprites.Length];
                for (var i = 0; i < keys.Length; i++) keys[i] = new ObjectReferenceKeyframe { time=i/spec.fps, value=sprites[i] };
                AnimationUtility.SetObjectReferenceCurve(clip, new EditorCurveBinding {
                    path="", type=typeof(SpriteRenderer), propertyName="m_Sprite" }, keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = spec.loop; settings.startTime=0; settings.stopTime=spec.count/spec.fps;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                EditorUtility.SetDirty(clip);
                generated.Add(spec.name, clip);
            }
            var original = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CA01LibreSpriteBuilder.Root + "/ca01_character.controller");
            var overridePath = Root + "/CA01Motion/ca01_motion.overrideController";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(overridePath);
            if (controller == null) { controller = new AnimatorOverrideController(original); AssetDatabase.CreateAsset(controller,overridePath); }
            else controller.runtimeAnimatorController = original;
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            foreach (var clip in original.animationClips)
                if (generated.TryGetValue(clip.name, out var replacement)) overrides.Add(new KeyValuePair<AnimationClip,AnimationClip>(clip,replacement));
            controller.ApplyOverrides(overrides);
            EditorUtility.SetDirty(controller);
        }
    }
}
