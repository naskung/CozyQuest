using UnityEditor;

namespace CozyQuest.Editor
{
    // How Quaternius's kits come in (CC0, Imported/Quaternius): readable meshes with their own normals and uvs, their
    // materials' names (which part is bark, leaves, plaster...), and no animation. The Stylized Nature MegaKit's stones are
    // coloured by the builder from its painted textures (VillageBuilder.ValeStone.cs) and its trees drawn in their textures
    // (VillageBuilder.ValeTrees.cs); the Medieval Village MegaKit's pieces are drawn with their textures in the Storybook kit
    // material (VillageBuilder.ValeKit.cs), as are the Fantasy Props MegaKit's props (VillageBuilder.ValeProps.cs). Normal maps are marked as such, every texture is kept to 1024 pixels, and the
    // leaves keep their cut-out edge in the distance (their mip maps keep the coverage of alpha .5).
    public sealed class MegaKitImport : AssetPostprocessor
    {
        public const string Folder = "Assets/CozyQuest/Imported/Quaternius/StylizedNatureMegaKit/";
        public const string VillageFolder = "Assets/CozyQuest/Imported/Quaternius/MedievalVillageMegaKit/";
        public const string PropsFolder = "Assets/CozyQuest/Imported/Quaternius/FantasyPropsMegaKit/";
        /// <summary>The Modular Weapons Pack: plain coloured weapons (their colours in their materials), no textures.</summary>
        public const string WeaponsFolder = "Assets/CozyQuest/Imported/Quaternius/ModularWeapons/";
        static bool Ours(string path) => path.StartsWith(Folder) || path.StartsWith(VillageFolder) || path.StartsWith(PropsFolder) || path.StartsWith(WeaponsFolder);
        void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var model = (ModelImporter)assetImporter;
            model.animationType = ModelImporterAnimationType.None; model.importAnimation = false;
            model.importBlendShapes = false; model.importCameras = false; model.importLights = false;
            model.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            model.materialLocation = ModelImporterMaterialLocation.InPrefab; model.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            model.isReadable = true;
            model.importNormals = ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.CalculateMikk;
            model.meshCompression = ModelImporterMeshCompression.Off;
        }
        void OnPreprocessTexture()
        {
            if (!Ours(assetPath)) return;
            var texture = (TextureImporter)assetImporter;
            texture.maxTextureSize = 1024;
            if (assetPath.Contains("_Normal")) texture.textureType = TextureImporterType.NormalMap;
            if (assetPath.Contains("VineLeaf") || assetPath.Contains("/Leaves") || assetPath.Contains("/Leaf_") || assetPath.Contains("/Flowers"))
            {
                texture.alphaIsTransparency = true;
                texture.mipMapsPreserveCoverage = true; texture.alphaTestReferenceValue = .5f;
            }
        }
    }
}
