using System.Collections;
using UnityEngine;

namespace CozyQuest.Editor
{
    // The highland (VillageBuilder.Highland) and the skinned wanderer: stone steps climb each rise, the cliffs are walls
    // from below, the plateau's back walks down to the woods, nobody tills up there, the trees on it stand on it, the
    // spring falls from its rim, and the shirt and trousers are skinned to the parts the rig moves.
    public sealed partial class VillageCheckRunner
    {
        IEnumerator HighlandChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            Transform village = GameObject.Find("Willowmere Village").transform;
            Transform highland = village.Find("Starter homestead/Highland");
            Check(highland && highland.Find("North rise") && highland.Find("West bench") && highland.GetComponentsInChildren<MeshCollider>().Length >= 8,
                "The village has its highland: the north rise and the west bench, with ground to walk on");
            if (!highland) yield break;
            Vector3 forward = Vector3.ProjectOnPlane(player.view.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, forward);
            Vector2 Toward(Vector3 world) => new Vector2(Vector3.Dot(world, right), Vector3.Dot(world, forward));

            // Up each flight of steps against its cliff, then onto the top.
            for (int i = 0; i < VillageBuilder.HighlandStairs; i++)
            {
                VillageBuilder.HighlandStair(i, out Vector3 foot, out Vector3 top, out Vector3 outward);
                Vector3 run = top - foot; run.y = 0f;
                Vector3 dir = run.normalized;
                Teleport(foot - dir * .8f + Vector3.up * .06f); yield return null;
                float lowest = 9f;
                for (int n = 0; n < 600 && Vector3.Dot(player.transform.position - foot, dir) < run.magnitude * .96f; n++)
                {
                    player.Move(Toward(dir), 1f / 60);
                    if (Vector3.Dot(player.transform.position - foot, dir) > .3f) lowest = Mathf.Min(lowest, player.transform.position.y - top.y * Mathf.Clamp01(Vector3.Dot(player.transform.position - foot, dir) / run.magnitude));
                }
                Vector3 climbed = player.transform.position;
                float way = Vector3.Dot(climbed - foot, dir) / run.magnitude;
                for (int n = 0; n < 26; n++) player.Move(Toward(-outward), 1f / 60);
                for (int n = 0; n < 20; n++) player.Move(Vector2.zero, 1f / 60);
                Vector3 at = player.transform.position;
                Check(at.y > top.y - .25f && VillageBuilder.HighlandAt(at.x, at.z) > top.y - .4f && lowest > -.35f,
                    "The stone steps climb the " + (i == 0 ? "north cliff" : "west bench") + " onto the top (" + at.y.ToString("F2") + " m up; the climb reached "
                    + climbed.ToString("F2") + ", " + (way * 100f).ToString("F0") + "% of the flight; feet never more than " + (-Mathf.Min(0f, lowest)).ToString("F2") + " m into a tread)");
            }
            // From below, a cliff is a wall.
            Vector3 below = VillageBuilder.HighlandPoint(0, -10f, -1.6f), inward = VillageBuilder.HighlandInward(0);
            Teleport(below + Vector3.up * .06f); yield return null;
            for (int n = 0; n < 180; n++) player.Move(Toward(inward), 1f / 60);
            Check(player.transform.position.y < .3f && Vector3.Dot(player.transform.position - below, inward) < 1.6f,
                "The north cliff stops the wanderer at its foot (" + player.transform.position.ToString("F1") + ")");
            // Over the top and down the back into the woods, without a fall.
            Vector3 up = VillageBuilder.HighlandPoint(0, -10f, 4.8f);
            Teleport(up + Vector3.up * .06f); yield return null;
            float hardest = 0f;
            for (int n = 0; n < 300; n++) { player.Move(Toward(inward), 1f / 60); hardest = Mathf.Min(hardest, player.VerticalSpeed); }
            Check(player.transform.position.y < .4f && hardest > -6f,
                "The plateau's back slopes down to the woods and walks (down to " + player.transform.position.y.ToString("F2") + " m, steepest drop " + (-hardest).ToString("F1") + " m/s)");
            // Nobody tills the highland, up on it or on the ground it covers.
            Vector3 onTop = VillageBuilder.HighlandPoint(0, -10f, 2f);
            bool refused = !belt.field.CanTill(player, new Vector3(onTop.x, 0f, onTop.z), out string why, 99f, false)
                && !belt.field.CanTill(player, onTop, out _, 99f, false);
            Check(refused && why == Lang.T("ground.keep_clear"), "Nobody tills the highland (\"" + why + "\")");
            // The trees up there stand on the ground they grow from.
            int onRise = 0, floating = 0;
            foreach (ChoppableTree tree in village.GetComponentsInChildren<ChoppableTree>())
            {
                Vector3 at = tree.transform.position;
                float ground = VillageBuilder.HighlandAt(at.x, at.z);
                if (ground < .5f) continue;
                onRise++;
                if (Mathf.Abs(at.y - tree.transform.localScale.y - ground) > .15f) floating++;
            }
            Check(onRise >= 6 && floating == 0, "Trees on the highland stand on it (" + onRise + " up there, " + floating + " out of place)");
            Transform fall = village.Find("Starter homestead/Brook/Spring fall");
            Check(fall && fall.GetComponent<MeshFilter>().sharedMesh.bounds.max.y > 2.3f, "The spring falls from the plateau's rim into its pool");

            // The shirt and the trousers are skinned to the parts the rig moves.
            Transform tunic = null, hips = null;
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>(true)) { if (part.name == "Tunic") tunic = part; if (part.name == "Hips") hips = part; }
            var shirt = tunic ? tunic.GetComponent<SkinnedMeshRenderer>() : null;
            var trousers = hips ? hips.GetComponent<SkinnedMeshRenderer>() : null;
            bool Rigged(SkinnedMeshRenderer skin, params string[] needed)
            {
                if (!skin || !skin.sharedMesh || skin.sharedMesh.bindposes.Length != skin.bones.Length || skin.sharedMesh.boneWeights.Length != skin.sharedMesh.vertexCount) return false;
                foreach (Transform bone in skin.bones) if (!bone || !bone.IsChildOf(player.model)) return false;
                foreach (string name in needed) if (System.Array.FindIndex(skin.bones, b => b.name == name) < 0) return false;
                return true;
            }
            Check(Rigged(shirt, "Tunic", "Sleeve", "Forearm", "Head") && Rigged(trousers, "Hips", "Boot", "Shin"),
                "The shirt bends at the shoulders and elbows and the trousers at the hips and knees (skinned to the rig)");
            player.ReturnHome();
        }
    }
}
