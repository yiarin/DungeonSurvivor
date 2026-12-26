using UnityEditor;
using UnityEngine;

namespace DungeonSurvivor.EditorTools
{
    /// <summary>
    /// 自动规范像素地牢资源的导入设置：Point 过滤、无压缩、无 Mipmap、Sprite 模式，防止像素模糊。
    /// </summary>
    public class PixelAssetImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/GameArt/"))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
