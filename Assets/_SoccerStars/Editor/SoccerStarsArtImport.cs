#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace SoccerStars.EditorTools
{
    /// <summary>
    /// Ajusta importação das texturas copiadas para Sprite 2D (demo + pixel art no PNG).
    /// </summary>
    public static class SoccerStarsArtImport
    {
        public const string ImportedFolder = "Assets/_SoccerStars/Art/ImportedWhatsApp";
        public const string PixelPackFolder = "Assets/_SoccerStars/Art/PixelPack";
        public const string ExtractedPackFolder = "Assets/_SoccerStars/Art/ExtractedPack";
        public const string MenuFolder = "Assets/_SoccerStars/Art/Menu";
        public const string AudioFolder = "Assets/_SoccerStars/Audio";

        public static void ConfigureTextureAtPath(string assetPath)
        {
            if (!assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) &&
                !assetPath.EndsWith(".jpeg", System.StringComparison.OrdinalIgnoreCase) &&
                !assetPath.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase))
                return;

            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
                return;

            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.mipmapEnabled = false;
            var isPng = assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase);
            ti.filterMode = isPng ? FilterMode.Point : FilterMode.Bilinear;
            ti.textureCompression = isPng
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
        }

        public static void ConfigureFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder))
                return;

            foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                ConfigureTextureAtPath(path);
            }
        }

        [MenuItem("Soccer Stars/Configure imported WhatsApp art (Sprite 2D)", false, 9)]
        public static void ConfigureAll()
        {
            var any = false;
            if (AssetDatabase.IsValidFolder(ImportedFolder))
            {
                ConfigureFolder(ImportedFolder);
                any = true;
            }

            if (AssetDatabase.IsValidFolder(PixelPackFolder))
            {
                ConfigureFolder(PixelPackFolder);
                any = true;
            }

            if (AssetDatabase.IsValidFolder(ExtractedPackFolder))
            {
                ConfigureFolder(ExtractedPackFolder);
                any = true;
            }

            if (AssetDatabase.IsValidFolder(MenuFolder))
            {
                ConfigureFolder(MenuFolder);
                any = true;
            }

            if (!any)
            {
                Debug.LogWarning(
                    $"Soccer Stars: nenhuma pasta de arte encontrada ({ImportedFolder} ou {PixelPackFolder}).");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("Soccer Stars: importação Sprite 2D atualizada (WhatsApp + PixelPack).");
        }
    }
}
#endif
