using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // How Kenney's Fantasy Town Kit (CC0, Imported/Kenney/FantasyTownKit) comes in: readable meshes with their own normals
    // and no materials or animation (the builder draws them in the town's recoloured palette, VillageBuilder.KenneyKit.cs);
    // its palette texture readable, unmipmapped and clamped, so a swatch never bleeds into the next from afar.
    public sealed class KenneyImport : AssetPostprocessor
    {
        public const string Folder = "Assets/CozyQuest/Imported/Kenney/FantasyTownKit/";
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var model = (ModelImporter)assetImporter;
            model.animationType = ModelImporterAnimationType.None; model.importAnimation = false;
            model.importBlendShapes = false; model.importCameras = false; model.importLights = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.isReadable = true;
            model.importNormals = ModelImporterNormals.Import;
            model.meshCompression = ModelImporterMeshCompression.Off;
        }
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var texture = (TextureImporter)assetImporter;
            texture.isReadable = true; texture.mipmapEnabled = false;
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            texture.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
