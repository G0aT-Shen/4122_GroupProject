using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    public sealed class BishopMovementImporter : AssetPostprocessor
    {
        public override int GetPostprocessOrder() => 10000;

        private void OnPreprocessTexture()
        {
            if (!(assetPath.StartsWith("Assets/_Project/Resources/BishopP1Movement/") ||
                  assetPath.StartsWith("Assets/_Project/Resources/BishopP2Movement/") ||
                  assetPath.StartsWith("Assets/_Project/Resources/BishopP3Movement/")) || !assetPath.EndsWith(".png")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // Four times the legacy 56px art resolution; keep its world height.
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
            settings.spritePivot = new Vector2(.5f, 20f / 256f); // top-left root (128,236)
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
