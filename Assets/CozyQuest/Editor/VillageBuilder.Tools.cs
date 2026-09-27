using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // More hand tools: the pickaxe and the shovel on the long handle the hoe shares, the bug net, and a hand lantern that
    // hangs from the fist. Their meshes are in VillageBuilder.KitTools.cs, in the KayKit axe's look.
    public static partial class VillageBuilder
    {
        static void InstallHandTools(PlayerToolbelt belt)
        {
            belt.pickHead = ToolPiece("Pickaxe head", PickHeadMesh(), belt.tool);
            belt.shovelBlade = ToolPiece("Shovel blade", ShovelBladeMesh(), belt.tool);
            belt.netHandle = ToolPiece("Net handle", NetHandleMesh(), belt.tool);
            belt.netHoop = ToolPiece("Net hoop", NetHoopMesh(), belt.tool);
            belt.lanternBody = ToolPiece("Hand lantern", LanternMesh(), belt.tool);
            // The lantern's own warm light, on the lantern itself (the swing check treats every piece as solid, so no
            // empty node is added under the tool).
            var light = belt.lanternBody.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, .8f, .5f); light.range = 7f; light.intensity = 1.6f; light.shadows = LightShadows.None;
            light.enabled = false;
            foreach (GameObject piece in new[]{ belt.pickHead, belt.shovelBlade, belt.netHandle, belt.netHoop, belt.lanternBody }) piece.SetActive(false);
        }
    }
}
