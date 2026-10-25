using UnityEditor;
using UnityEngine;

namespace Whisper.Editor
{
    /// <summary>Keep supplied cathedral hardware crisp and cap-free runs tileable.</summary>
    public sealed class ChapelPipeArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Project/Resources/Investigation/Pipes/") &&
                !assetPath.StartsWith("Assets/_Project/Resources/Investigation/Mechanism/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.isReadable = assetPath.EndsWith("/bell.png");
            importer.wrapMode = TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = assetPath.EndsWith("-run.png") ? new Vector2(.5f, .5f) : new Vector2(.5f, 0);
            importer.SetTextureSettings(settings);
        }
    }
}
