using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    public sealed class BishopAttackImporter : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 10000;
        private void OnPreprocessTexture()
        {
            bool phaseTwo = assetPath.StartsWith("Assets/_Project/Resources/BishopP2Attacks/");
            bool phaseThree = assetPath.StartsWith("Assets/_Project/Resources/BishopP3Attacks/");
            if ((!phaseTwo && !phaseThree && !assetPath.StartsWith("Assets/_Project/Resources/BishopP1Attacks/")) || !assetPath.EndsWith(".png")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 96;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(.5f, 148f / 512f); // same world root as movement (128,236)
            if ((phaseTwo || phaseThree) && assetPath.Contains("/fx_"))
                settings.spritePivot = assetPath.Contains("/fx_tentacle/") ? new Vector2(.5f, .125f) : Vector2.one * .5f;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
