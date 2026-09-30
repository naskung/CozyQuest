using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // How Kenney's Fantasy Town Kit (CC0, Imported/Kenney/FantasyTownKit) comes in: readable meshes with their own normals
    // and no materials or animation (the builder draws them in the town's recoloured palette, VillageBuilder.KenneyKit.cs);
    // its palette texture readable, unmipmapped and clamped, so a swatch never bleeds into the next from afar.
    // The Nature Kit (CC0, Imported/Kenney/NatureKit) comes in the same way, but keeps its materials: they are only
    // names and colours, and the name says what each face is made of (leaves, bark, stone…), which is how the builder
    // recolours it (VillageBuilder.KenneyNature.cs). They are never drawn with.
    public sealed class KenneyImport : AssetPostprocessor
    {
        public const string Folder = "Assets/CozyQuest/Imported/Kenney/FantasyTownKit/";
        public const string NatureFolder = "Assets/CozyQuest/Imported/Kenney/NatureKit/";
        void OnPreprocessModel()
        {
            bool nature = assetPath.StartsWith(NatureFolder);
            if (!assetPath.StartsWith(Folder) && !nature) return;
            var model = (ModelImporter)assetImporter;
            model.animationType = ModelImporterAnimationType.None; model.importAnimation = false;
            model.importBlendShapes = false; model.importCameras = false; model.importLights = false;
            model.materialImportMode = nature ? ModelImporterMaterialImportMode.ImportStandard : ModelImporterMaterialImportMode.None;
            if (nature) { model.materialLocation = ModelImporterMaterialLocation.InPrefab; model.materialName = ModelImporterMaterialName.BasedOnMaterialName; }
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
