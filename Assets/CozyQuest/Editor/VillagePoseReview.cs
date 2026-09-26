using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyQuest.Editor
{
    // Steps the real rig through carrying and swinging each tool in Play mode and renders the wanderer from
    // three sides at the key moments, so a pose can be judged without anyone playing. Output:
    // Library/CozyQuestPoses/*.png and pose-report.txt (which frames, if any, put the tool through the body).
    [InitializeOnLoad]
    public static class VillagePoseReview
    {
        static double nextWatch;
        static VillagePoseReview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CozyQuest.Pose", false)) return;
                SessionState.SetBool("CozyQuest.Pose", false);
                new GameObject("Temporary pose review").AddComponent<VillagePoseReviewRunner>();
            };
            EditorApplication.update += Watch;
        }
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < nextWatch) return;
            nextWatch = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists("Library/CozyQuestPose.request")) return;
            foreach (string pending in new[]{ "Build", "Cottage", "Garden", "Tools", "Inventory", "Art", "Hud", "Look", "Audio", "Wanderer", "Check" })
                if (File.Exists("Library/CozyQuest" + pending + ".request")) return;
            File.Delete("Library/CozyQuestPose.request");
            Run();
        }
        [MenuItem("CozyQuest/Review tool poses")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool("CozyQuest.Pose", true);
            EditorApplication.isPlaying = true;
        }
    }
    public sealed class VillagePoseReviewRunner : MonoBehaviour
    {
        const string Folder = "Library/CozyQuestPoses";
        IEnumerator Start()
        {
            yield return null;
            Directory.CreateDirectory(Folder);
            var report = new StringBuilder("CozyQuest pose review\n");
            var player = FindAnyObjectByType<VillagePlayer>();
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            if (!player || !belt) { File.WriteAllText(Folder + "/pose-report.txt", "FAIL: no player or toolbelt\n"); EditorApplication.isPlaying = false; yield break; }
            var follow = FindAnyObjectByType<VillageCamera>(); if (follow) follow.enabled = false;
            player.enabled = false;
            // The imported character, when it is what shows, is stepped with the rig and holds the tool in its own hand.
            var animated = player.GetComponent<AnimatedWanderer>();
            const float dt = 1f / 60f;
            void Puppet() { if (animated && animated.Showing) animated.Step(dt); }
            var solids = new List<Transform>();
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>())
                if (part.name == "Sleeve" || part.name == "Tunic" || part.name == "Boot" || part.name == "Satchel") solids.Add(part);
            Vector3 spot = new Vector3(9f, .06f, -13.5f);
            foreach (ToolKind kind in new[]{ ToolKind.Hoe, ToolKind.Axe, ToolKind.Sickle, ToolKind.WateringCan, ToolKind.Hammer, ToolKind.FishingRod, ToolKind.Pickaxe, ToolKind.Shovel, ToolKind.BugNet })
            {
                player.TeleportTo(spot); player.model.rotation = Quaternion.identity; Physics.SyncTransforms();
                // Tools that are crafted rather than carried from the start are handed over for the review.
                if (!belt.Select(kind)) { belt.Receive(new ToolStack { kind = kind }); belt.Select(kind); }
                player.CarriedTool = kind; player.Carrying = true;
                for (int n = 0; n < 40; n++) { player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); }
                Render(player, kind + "-0-carry");
                for (int n = 0; n < 17; n++) { player.Move(Vector2.up, dt); Puppet(); belt.PoseTool(); }
                player.model.rotation = Quaternion.identity;
                Render(player, kind + "-1-walk");
                player.TeleportTo(spot); player.model.rotation = Quaternion.identity; Physics.SyncTransforms();
                for (int n = 0; n < 30; n++) { player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); }
                player.PlayToolAction(kind);
                float duration = VillageWalkAnimation.Duration(kind);
                int frames = Mathf.CeilToInt(duration / dt) + 2, shot = 2;
                var marks = kind == ToolKind.WateringCan ? new[]{ .16f, VillageWalkAnimation.PourStart, .42f, .54f, .66f, VillageWalkAnimation.PourEnd, .9f }
                    : new[]{ .12f, .24f, .36f, .46f, VillageWalkAnimation.StrikeAt, .66f, .82f };
                int nextMark = 0;
                for (int n = 1; n <= frames; n++)
                {
                    player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool();
                    string hit = animated && animated.Showing ? null : Pierce(belt.tool, solids);
                    if (hit != null) report.AppendLine(kind + " frame " + n + " (" + (n * dt / duration).ToString("0.00") + "): " + hit);
                    if (nextMark < marks.Length && n * dt / duration >= marks[nextMark])
                        Render(player, kind + "-" + shot++ + "-at-" + marks[nextMark++].ToString("0.00"));
                }
                yield return null;
            }
            // Fishing: the rod held out over the water, then bent by a fish on the line.
            player.TeleportTo(spot); player.model.rotation = Quaternion.identity; Physics.SyncTransforms();
            belt.Select(ToolKind.FishingRod); player.CarriedTool = ToolKind.FishingRod; player.Carrying = true;
            for (int n = 0; n < 30; n++) { player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); }
            // Cast first, as in play: the float leaves at StrikeAt and the hold follows on from the end of the cast.
            player.PlayToolAction(ToolKind.FishingRod);
            for (float t = 0f; t < VillageWalkAnimation.CastTime * VillageWalkAnimation.StrikeAt; t += dt) { player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); }
            player.Fishing = true;
            for (int n = 0; n < 120; n++)
            {
                player.Tension = n < 60 ? 0f : 1f;
                player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool();
                string hit = Pierce(belt.tool, solids);
                if (hit != null) report.AppendLine("Fishing frame " + n + ": " + hit);
                if (n == 59) Render(player, "FishingRod-8-waiting");
            }
            Render(player, "FishingRod-9-reeling");
            player.Fishing = false; player.Tension = 0f;
            yield return null;
            // Changing from the hoe to the axe: put back across the back, then drawn from the belt. Stepped a frame at
            // a time so the toolbelt shows and hides the tools on the body as it does in play.
            player.TeleportTo(spot); player.model.rotation = Quaternion.identity; Physics.SyncTransforms();
            belt.Select(ToolKind.Hoe);
            for (int n = 0; n < 20; n++) { player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); yield return null; }
            int axeSlot = 0;
            for (int i = 0; i < PlayerToolbelt.QuickSlotCount; i++) if (belt.StackAt(i) != null && belt.StackAt(i).kind == ToolKind.Axe) axeSlot = i;
            belt.PressSlot(axeSlot);
            float total = VillageWalkAnimation.StowTime + VillageWalkAnimation.DrawTime, clock = 0f;
            var moments = new[]{ .12f, .26f, .34f, .45f, .52f, .6f };
            int moment = 0;
            while (clock < total + .05f)
            {
                player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); clock += dt;
                if (moment < moments.Length && clock >= moments[moment]) Render(player, "Switch-" + moment + "-at-" + moments[moment++].ToString("0.00"));
                yield return null;
            }
            // Picking the axe back up: bend down, take it, tuck it in the belt.
            belt.DropSelected();
            for (int n = 0; n < 40; n++) { player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); yield return null; }
            GroundItem dropped = FindAnyObjectByType<GroundItem>();
            if (dropped)
            {
                dropped.Interact(player);
                float bent = 0f; int shot = 0;
                var times = new[]{ .2f, .36f, .5f, .66f, .8f, 1.0f };
                while (player.PickingUp && bent < 2f)
                {
                    player.Move(Vector2.zero, dt); Puppet(); belt.PoseTool(); bent += dt;
                    yield return null;
                    if (shot < times.Length && bent >= times[shot]) Render(player, "Pickup-" + shot + "-at-" + times[shot++].ToString("0.00"));
                }
            }
            report.AppendLine("done");
            File.WriteAllText(Folder + "/pose-report.txt", report.ToString());
            EditorApplication.isPlaying = false;
        }
        // Front three-quarter, right side, and the view from the game camera's direction, close up.
        static void Render(VillagePlayer player, string name)
        {
            Vector3 focus = player.transform.position + Vector3.up * 1f;
            Transform model = player.model;
            var views = new[]
            {
                model.TransformDirection(new Vector3(1.4f, .55f, 2.4f)),
                model.TransformDirection(new Vector3(3f, .35f, .15f)),
                new Vector3(15.4f, 28.3f, -23.8f).normalized * 3.3f,
            };
            for (int i = 0; i < views.Length; i++) Shoot(focus, views[i], Folder + "/" + name + "-" + "abc"[i] + ".png");
        }
        internal static void Shoot(Vector3 focus, Vector3 offset, string path)
        {
            var go = new GameObject("Pose camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 34f; camera.nearClipPlane = .05f; camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.83f, .8f, .7f);
            var data = go.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            go.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
            // Anything standing between the camera and what it looks at (a bush, a trunk) is left out of the shot; the ground
            // and whatever reaches to within a metre of the subject stay.
            var hidden = new List<Renderer>();
            var sight = new Ray(focus + offset, -offset.normalized);
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                Bounds b = r.bounds; b.Expand(.1f);
                if (b.size.magnitude > 14f || b.SqrDistance(focus) < 1f || !b.IntersectRay(sight, out float along) || along > offset.magnitude) continue;
                r.enabled = false; hidden.Add(r);
            }
            var target = new RenderTexture(560, 560, 24, RenderTextureFormat.ARGB32);
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else { camera.targetTexture = target; camera.Render(); camera.targetTexture = null; }
            var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(560, 560, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 560, 560), 0, 0); image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, image.EncodeToPNG());
            foreach (Renderer r in hidden) if (r) r.enabled = true;
            Object.DestroyImmediate(image); target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(go);
        }
        // Same probe as the play check: which piece of the tool is inside one of the wanderer's own boxes.
        static string Pierce(Transform tool, List<Transform> solids)
        {
            foreach (Transform piece in tool.GetComponentsInChildren<Transform>())
            {
                if (piece == tool) continue;
                for (int x = 0; x < 3; x++) for (int y = 0; y < 9; y++) for (int z = 0; z < 3; z++)
                {
                    Vector3 point = piece.TransformPoint(new Vector3(x * .5f - .5f, y * .125f - .5f, z * .5f - .5f));
                    foreach (Transform solid in solids)
                    {
                        Vector3 local = solid.InverseTransformPoint(point);
                        if (Mathf.Abs(local.x) < .5f && Mathf.Abs(local.y) < .5f && Mathf.Abs(local.z) < .5f)
                            return piece.name + " through the " + solid.name.ToLowerInvariant() + " " + solid.localPosition.x.ToString("+0.00;-0.00");
                    }
                }
            }
            return null;
        }
    }
}
