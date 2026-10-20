using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Whisper.Editor
{
    /// <summary>Reproducible fonts and transparent portrait imports for the runtime Canvas UI.</summary>
    public static class CanvasTypographyBuilder
    {
        public const string FontDirectory = "Assets/_Project/Resources/UI/Fonts";
        public const string SansPath = FontDirectory + "/WhisperSans SDF.asset";
        public const string SerifPath = FontDirectory + "/WhisperSerif SDF.asset";
        private const string SansSource = "Assets/_Project/Resources/UI/WhisperSans.otf";
        private const string SerifSource = FontDirectory + "/WhisperSerif.otf";
        private const string EssentialsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const int PointSize = 48;
        private const int Padding = 5;
        private static bool _importingEssentials;

        [MenuItem("Whisper/UI/Build Canvas Typography and Portraits")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Build Canvas typography outside Play Mode.");

            Directory.CreateDirectory(FontDirectory);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!EnsureEssentials()) return;

            ConfigurePortraits();
            var characters = CollectProjectCharacters();
            var sans = BuildFontStack(SansSource, "WhisperSans", characters);
            var serif = BuildFontStack(SerifSource, "WhisperSerif", characters);

            // Use the body font for any TMP controls created without an explicit font reference.
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(EssentialsPath);
            if (settings != null)
            {
                var serialized = new SerializedObject(settings);
                var defaultFont = serialized.FindProperty("m_defaultFontAsset");
                if (defaultFont != null) defaultFont.objectReferenceValue = sans;
                var clearDynamic = serialized.FindProperty("m_ClearDynamicDataOnBuild");
                if (clearDynamic != null) clearDynamic.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }

            File.WriteAllText(FontDirectory + "/BakedCharacters.txt", characters, new UTF8Encoding(false));
            File.WriteAllText(FontDirectory + "/BuildReport.txt",
                $"Canvas typography build\nCharacters requested: {characters.Length}\n" +
                $"Body: {sans.faceInfo.familyName}, {sans.characterTable.Count} characters, {sans.atlasWidth}x{sans.atlasHeight}, Static\n" +
                $"Heading: {serif.faceInfo.familyName}, {serif.characterTable.Count} characters, {serif.atlasWidth}x{serif.atlasHeight}, Static\n" +
                "Sampling: 48; padding: 5; scale: 1; fallback: Dynamic 1024x1024, clear on build\n" +
                "Missing requested characters: 0\nPortraits: RGBA 1024x1536, uncompressed, bilinear, no mipmaps, no resizing\n",
                new UTF8Encoding(false));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"Canvas typography ready: {characters.Length} requested characters, no missing glyphs. " +
                      $"Body {sans.atlasWidth}px / heading {serif.atlasWidth}px; portraits imported.");
        }

        private static bool EnsureEssentials()
        {
            if (File.Exists(EssentialsPath) && Shader.Find("TextMeshPro/Mobile/Distance Field") != null)
                return true;
            if (_importingEssentials) return false;

            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TMP_FontAsset).Assembly);
            if (package == null)
                throw new InvalidOperationException("Cannot locate the installed TextMeshPro package.");
            var path = Path.Combine(package.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            if (!File.Exists(path)) throw new FileNotFoundException("TMP Essentials package missing.", path);

            _importingEssentials = true;
            AssetDatabase.importPackageCompleted -= OnEssentialsImported;
            AssetDatabase.importPackageCompleted += OnEssentialsImported;
            AssetDatabase.importPackageFailed -= OnEssentialsFailed;
            AssetDatabase.importPackageFailed += OnEssentialsFailed;
            // Import only Essentials. The Examples package adds scripts and is deliberately unnecessary here.
            TMP_PackageResourceImporter.ImportResources(true, false, false);
            Debug.Log("Importing TMP Essentials; Canvas typography generation resumes automatically when import finishes.");
            return false;
        }

        private static void OnEssentialsImported(string packageName)
        {
            if (!packageName.Contains("TMP Essential")) return;
            UnsubscribeImport();
            EditorApplication.delayCall += Build;
        }

        private static void OnEssentialsFailed(string packageName, string error)
        {
            if (!packageName.Contains("TMP Essential")) return;
            UnsubscribeImport();
            Debug.LogError("TMP Essentials import failed: " + error);
        }

        private static void UnsubscribeImport()
        {
            _importingEssentials = false;
            AssetDatabase.importPackageCompleted -= OnEssentialsImported;
            AssetDatabase.importPackageFailed -= OnEssentialsFailed;
        }

        private static TMP_FontAsset BuildFontStack(string sourcePath, string name, string characters)
        {
            var importer = AssetImporter.GetAtPath(sourcePath) as TrueTypeFontImporter;
            if (importer == null) throw new InvalidOperationException("Missing source font: " + sourcePath);
            if (!importer.includeFontData)
            {
                importer.includeFontData = true;
                importer.SaveAndReimport();
            }
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null) throw new InvalidOperationException("Source font did not import: " + sourcePath);

            var fallback = CreateFont(source, name + " Fallback SDF", 1024, true);
            SetClearDynamicDataOnBuild(fallback);
            fallback = SaveFont(fallback, FontDirectory + "/" + name + " Fallback SDF.asset");

            var atlasSize = characters.Length > 1200 ? 4096 : 2048;
            var primary = CreateFont(source, name + " SDF", atlasSize, false);
            primary.TryAddCharacters(characters, out var missing, true);
            if (!string.IsNullOrEmpty(missing) && atlasSize < 4096)
            {
                DestroyTransientFont(primary);
                primary = CreateFont(source, name + " SDF", 4096, false);
                primary.TryAddCharacters(characters, out missing, true);
            }
            if (!string.IsNullOrEmpty(missing))
            {
                DestroyTransientFont(primary);
                throw new InvalidOperationException(name + " could not bake requested characters: " +
                    string.Join(" ", missing.Select(character => $"U+{(int)character:X4}({character})")));
            }

            primary.atlasPopulationMode = AtlasPopulationMode.Static;
            primary.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            primary = SaveFont(primary, FontDirectory + "/" + name + " SDF.asset");
            return primary;
        }

        private static TMP_FontAsset CreateFont(Font source, string name, int atlasSize, bool multipleAtlases)
        {
            var font = TMP_FontAsset.CreateFontAsset(source, PointSize, Padding, GlyphRenderMode.SDFAA,
                atlasSize, atlasSize, AtlasPopulationMode.Dynamic, multipleAtlases);
            if (font == null) throw new InvalidOperationException("TMP could not create font " + name);
            font.name = name;
            var face = font.faceInfo;
            face.scale = 1f;
            font.faceInfo = face;
            font.material.name = name + " Material";
            for (var index = 0; index < font.atlasTextures.Length; index++)
            {
                font.atlasTextures[index].name = name + " Atlas " + index;
                font.atlasTextures[index].filterMode = FilterMode.Bilinear;
                font.atlasTextures[index].wrapMode = TextureWrapMode.Clamp;
            }
            return font;
        }

        private static void SetClearDynamicDataOnBuild(TMP_FontAsset font)
        {
            // TMP exposes this option in its inspector but its C# property is internal.
            var serialized = new SerializedObject(font);
            var property = serialized.FindProperty("m_ClearDynamicDataOnBuild");
            if (property == null) throw new InvalidOperationException("TMP clear-on-build property is unavailable.");
            property.boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_FontAsset SaveFont(TMP_FontAsset generated, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(generated, path);
                AssetDatabase.AddObjectToAsset(generated.material, generated);
                foreach (var atlas in generated.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, generated);
                EditorUtility.SetDirty(generated);
                return generated;
            }

            // Preserve the font, material, and first atlas local IDs so scene/prefab references survive rebuilds.
            var oldMaterial = existing.material;
            var oldAtlases = existing.atlasTextures;
            var freshMaterial = generated.material;
            var freshAtlas = generated.atlasTextures[0];
            EditorUtility.CopySerialized(freshMaterial, oldMaterial);
            EditorUtility.CopySerialized(freshAtlas, oldAtlases[0]);
            oldMaterial.mainTexture = oldAtlases[0];
            generated.material = oldMaterial;
            generated.atlasTextures = new[] { oldAtlases[0] };
            EditorUtility.CopySerialized(generated, existing);
            existing.ReadFontAssetDefinition();
            for (var index = 1; index < oldAtlases.Length; index++)
                if (oldAtlases[index] != null) UnityEngine.Object.DestroyImmediate(oldAtlases[index], true);
            UnityEngine.Object.DestroyImmediate(freshMaterial);
            UnityEngine.Object.DestroyImmediate(freshAtlas);
            UnityEngine.Object.DestroyImmediate(generated);
            EditorUtility.SetDirty(oldMaterial);
            EditorUtility.SetDirty(oldAtlases[0]);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void DestroyTransientFont(TMP_FontAsset font)
        {
            foreach (var atlas in font.atlasTextures) UnityEngine.Object.DestroyImmediate(atlas);
            UnityEngine.Object.DestroyImmediate(font.material);
            UnityEngine.Object.DestroyImmediate(font);
        }

        private static string CollectProjectCharacters()
        {
            var characters = new SortedSet<char>();
            for (var character = ' '; character <= '~'; character++) characters.Add(character);
            var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { ".cs", ".json", ".uxml", ".uss", ".asset", ".unity", ".prefab", ".txt" };

            foreach (var path in Directory.EnumerateFiles("Assets/_Project", "*", SearchOption.AllDirectories))
            {
                var normalized = path.Replace('\\', '/');
                if (!extensions.Contains(Path.GetExtension(path)) || normalized.StartsWith(FontDirectory + "/", StringComparison.Ordinal))
                    continue;
                var text = File.ReadAllText(path, Encoding.UTF8);
                // Unity YAML commonly serializes Chinese as escaped Unicode rather than literal characters.
                text = Regex.Replace(text, @"\\u([0-9a-fA-F]{4})", match =>
                    ((char)Convert.ToInt32(match.Groups[1].Value, 16)).ToString());
                foreach (var character in text)
                    if (IsDisplayCharacter(character)) characters.Add(character);
            }
            return new string(characters.ToArray());
        }

        private static bool IsDisplayCharacter(char value)
        {
            return value >= 0x20 && value <= 0x7e || value >= 0xa0 && value <= 0x2ff ||
                   value >= 0x2000 && value <= 0x206f || value >= 0x2190 && value <= 0x27bf ||
                   value >= 0x2e80 && value <= 0x9fff || value >= 0xf900 && value <= 0xfaff ||
                   value >= 0xff00 && value <= 0xffef;
        }

        private static void ConfigurePortraits()
        {
            foreach (var name in new[] { "sun", "night", "maw" })
            {
                var path = "Assets/_Project/Resources/UI/Deities/" + name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing deity portrait: " + path);
                importer.textureType = TextureImporterType.Default;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = false;
                importer.isReadable = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.crunchedCompression = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }
    }
}
