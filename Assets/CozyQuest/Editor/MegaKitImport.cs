using UnityEditor;

namespace CozyQuest.Editor
{
    // How Quaternius's Stylized Nature MegaKit (CC0, Imported/Quaternius/StylizedNatureMegaKit) comes in: readable meshes
    // with their own normals and uvs, and no materials or animation. The builder colours each point from the kit's painted
    // textures (read straight from the PNG files) and draws them in the game's own craft material (VillageBuilder.ValeStone.cs).
    public sealed class MegaKitImport : AssetPostprocessor
    {
        public const string Folder = "Assets/CozyQuest/Imported/Quaternius/StylizedNatureMegaKit/";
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
    }
}
