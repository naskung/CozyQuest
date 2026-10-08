using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // How the imported CC0 characters, animals and monsters come in (Imported/KayKit, Imported/Quaternius): a generic rig
    // each, their materials left to the builder (VillageBuilder.Characters.cs), the looping clips set to loop. The KayKit
    // characters share one skeleton, so only the Rogue carries the 75 clips; the others are meshes on the same bones.
    public sealed class CharacterImport : AssetPostprocessor
    {
        const string KayKit = "Assets/CozyQuest/Imported/KayKit/", Quaternius = "Assets/CozyQuest/Imported/Quaternius/";
        public const string ClipSource = KayKit + "Adventurers/Characters/Rogue.fbx";
        // The MegaKits (models of buildings, nature and props, not creatures) and the weapons pack have their own rules (MegaKitImport).
        static bool Kit(string path) => path.Contains("MegaKit/") || path.Contains("/ModularWeapons/");
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(KayKit) && !assetPath.StartsWith(Quaternius) || Kit(assetPath)) return;
            var model = (ModelImporter)assetImporter;
            bool character = assetPath.Contains("/Characters/") || assetPath.StartsWith(Quaternius);
            model.animationType = character ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            model.importAnimation = assetPath == ClipSource || assetPath.StartsWith(Quaternius);
            model.importBlendShapes = false; model.importCameras = false; model.importLights = false;
            model.isReadable = true;
            if (assetPath.StartsWith(KayKit)) model.materialImportMode = ModelImporterMaterialImportMode.None;
            else
            {
                // The Quaternius models are faceted; smoothing their normals softens them to sit with the village.
                model.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                model.importNormals = ModelImporterNormals.Calculate;
                model.normalSmoothingAngle = 75f;
            }
        }
        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(KayKit) && !assetPath.StartsWith(Quaternius) || Kit(assetPath)) return;
            var model = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = model.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                string n = clip.name;
                clip.loopTime = Loops(n);
                clip.lockRootRotation = clip.lockRootHeightY = clip.lockRootPositionXZ = true;
                clip.keepOriginalOrientation = clip.keepOriginalPositionY = clip.keepOriginalPositionXZ = true;
            }
            model.clipAnimations = clips;
        }
        /// <summary>Whether a clip is a cycle: standing, walking, running, flying, swimming and holding a pose.</summary>
        public static bool Loops(string clip)
        {
            string n = clip.ToLowerInvariant();
            foreach (string cycle in new[]{ "idle", "walking", "walk", "running", "flying", "swimming", "shooting", "spellcasting", "blocking", "aiming" })
                if (n.Contains(cycle) && !n.Contains("start") && !n.Contains("standup") && !n.Contains("_down")) return true;
            // (Ultimate Monsters names its run cycle just "Run".)
            return n.EndsWith("|run") || n == "run";
        }
    }
}
