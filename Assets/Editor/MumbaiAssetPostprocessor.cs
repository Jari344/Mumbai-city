using UnityEditor;
using UnityEngine;

namespace Mumbai.Editor
{
    /// <summary>
    /// Automatically applies mobile ASTC texture compression, proper Normal Map flags,
    /// sRGB flags, and mipmap settings for imported Mumbai PBR & UI textures.
    /// </summary>
    public class MumbaiAssetPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            var importer = assetImporter as TextureImporter;
            if (importer == null) return;

            bool isNormal = assetPath.EndsWith("_Normal.png");
            bool isMask = assetPath.EndsWith("_Mask.png");
            bool isUi = assetPath.Contains("/Textures/UI/");

            if (isNormal)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.sRGBTexture = false;
            }
            else if (isMask)
            {
                importer.sRGBTexture = false;
            }

            importer.mipmapEnabled = !isUi;
            importer.maxTextureSize = isUi ? 1024 : 512;

            var android = new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = isUi ? 1024 : 512,
                format = isNormal ? TextureImporterFormat.ASTC_6x6 : (isUi ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8),
                compressionQuality = 60
            };
            importer.SetPlatformTextureSettings(android);
        }
    }
}
