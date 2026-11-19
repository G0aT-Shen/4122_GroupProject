using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    public sealed class WebbedJuvenileTextureImporter : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 10000;
        private void OnPreprocessTexture()
        {
            if ((!assetPath.StartsWith("Assets/_Project/Resources/WebbedJuvenilePilot/") &&
                 !assetPath.StartsWith("Assets/_Project/Resources/WebbedJuvenileMotion/")) || !assetPath.EndsWith(".png")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(.5f, .1875f); // top-left root (128,208)
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
