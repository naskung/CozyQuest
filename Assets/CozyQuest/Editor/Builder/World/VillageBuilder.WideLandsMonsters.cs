using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The wide lands' creatures (Manas, 2026-10-05: "add about 150 more kinds of monster; free assets that may be
    // redistributed"): Quaternius's Ultimate Monsters (CC0, Imported/Quaternius/UltimateMonsters), each of its 50 bodies laid
    // out once as a Monster (its model sized and turned to walk forwards, in the storybook look from the pack's atlas,
    // animated: idle, walk, run or fly, its blow, a flinch, death; a health bar over it), and each of the 150 kinds
    // (MonsterKinds: a body in a form) a material of the atlas in its form's colour. WildMonsters brings them in round the
    // wanderer out on the lands. Library/CozyQuestWildLineup.request photographs every body from the front.
    public static partial class VillageBuilder
    {
        const string UltimateFolder = Root + "/Imported/Quaternius/UltimateMonsters";

        static (string idle, string walk, string run, string attack, string death, string hit) WildClips(string group) => group switch
        {
            "Big" => ("Idle", "Walk", "Run", "Punch", "Death", "HitReact"),
            "Blob" => ("Idle", "Walk", null, "Bite_Front", "Death", "HitRecieve"),
            _ => ("Flying_Idle", "Fast_Flying", null, "Headbutt", "Death", "HitReact"),
        };

        static string BuildLandsMonsters(Transform root)
        {
            Transform group = Node("Wild creatures", Vector3.zero, root);
            var wild = group.gameObject.AddComponent<WildMonsters>();
            Transform kept = Node("Laid out", Vector3.zero, group);
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(UltimateFolder + "/Atlas_Monsters.png");
            if (!atlas) return "Creatures: no Ultimate Monsters atlas";
            var bodies = new Monster[CozyQuest.MonsterKinds.Bodies.Length];
            var notes = new List<string>();
            int made = 0;
            for (int i = 0; i < bodies.Length; i++)
            {
                bodies[i] = WildTemplate(CozyQuest.MonsterKinds.Bodies[i], kept, atlas, out string note);
                if (note != null) notes.Add(note);
                if (bodies[i]) { bodies[i].gameObject.SetActive(false); made++; }
            }
            var looks = new Material[CozyQuest.MonsterKinds.All.Length];
            for (int k = 0; k < looks.Length; k++)
            {
                MonsterKind kind = CozyQuest.MonsterKinds.All[k];
                looks[k] = StorybookTextured("Wild " + kind.id, atlas, kind.tint);
                looks[k].SetFloat("_Rim", .26f);
            }
            wild.bodies = bodies; wild.looks = looks;
            EditorUtility.SetDirty(wild);
            return "Creatures: " + made + " of " + bodies.Length + " bodies laid out, " + looks.Length + " kinds" + (notes.Count > 0 ? " (" + string.Join("; ", notes) + ")" : "");
        }

        /// <summary>One body laid out: its model sized to its height with its feet on the ground (a flier's under it), turned so
        /// it walks forwards, in the atlas's storybook look, animated, a Monster with its health bar.</summary>
        static Monster WildTemplate(MonsterBody body, Transform parent, Texture2D atlas, out string note)
        {
            note = null;
            string path = UltimateFolder + "/" + body.model + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { note = body.id + ": no " + path; return null; }
            var (idle, walk, run, attack, death, hit) = WildClips(body.group);
            AnimationClip Find(string name)
            {
                if (name == null) return null;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is AnimationClip clip && !clip.name.StartsWith("__preview") && clip.name.EndsWith("|" + name)) return clip;
                return null;
            }
            var root = new GameObject("Wild " + body.id);
            root.transform.SetParent(parent, false);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Model"; go.transform.SetParent(root.transform, false); go.transform.localPosition = Vector3.zero;
            Material look = StorybookTextured("Wild " + body.id, atlas, Color.white);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = look;
                r.sharedMaterials = materials;
                if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
            }
            // Facing +z: the pack's creatures face along the model's own forward once its root's turn is kept; checked in
            // the lineup (Library/CozyQuestWildLineup.png).
            Bounds b = Bounds(go);
            if (b.size.y > .01f) go.transform.localScale *= body.tall / b.size.y;
            b = Bounds(go);
            go.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            var animator = go.GetComponent<Animator>();
            if (!animator) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = WildController(body.id, Find(idle), Find(walk), Find(run), Find(attack), Find(death), Find(hit));
            animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            if (!Find(idle) || !Find(walk) || !Find(attack) || !Find(death)) note = body.id + ": missing clips";
            var monster = root.AddComponent<Monster>();
            monster.kind = body.id; monster.animator = animator;
            monster.flies = body.Flies; monster.hover = body.Flies ? 1.2f : 0f;
            monster.tall = body.tall; monster.radius = Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * .7f, .3f, 1.1f);
            monster.roam = 5f; monster.windUp = body.group == "Big" ? .5f : .4f; monster.cooldown = body.group == "Big" ? 1.7f : 1.4f;
            monster.leash = 18f;
            // Its health bar over its head: a dark back and a fill (unlit quads), turned to the camera while it shows.
            Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            Material barBack = ShaderMaterial("Monster health bar back", "Universal Render Pipeline/Unlit"), barFront = ShaderMaterial("Monster health bar", "Universal Render Pipeline/Unlit");
            GameObject Quad(string name, Transform under, Vector3 size, Material material)
            {
                var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); piece.transform.SetParent(under, false); piece.transform.localScale = size;
                piece.GetComponent<MeshFilter>().sharedMesh = quad;
                var r = piece.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                return piece;
            }
            var bar = new GameObject("Health bar").transform; bar.SetParent(root.transform, false);
            bar.localPosition = Vector3.up * (body.tall + (body.Flies ? monster.hover + .2f : .35f));
            Quad("Back", bar, new Vector3(.9f, .12f, 1f), barBack);
            var fill = new GameObject("Fill"); fill.transform.SetParent(bar, false);
            Quad("Inner", fill.transform, new Vector3(.86f, .08f, 1f), barFront);
            monster.bar = bar; monster.barFill = fill.transform;
            bar.gameObject.SetActive(false);
            EditorUtility.SetDirty(monster);
            return monster;
        }

        /// <summary>A wild creature's animator: idle, moving (walking or flying), running while it gives chase (the big ones),
        /// its blow, a flinch and its death, as the vale's creatures have, with the Chasing switch for the run.</summary>
        static AnimatorController WildController(string id, AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip attack, AnimationClip death, AnimationClip hit)
        {
            AnimatorController c = NewController("Wild " + id);
            foreach (string p in new[]{ "Moving", "Dead", "Chasing" }) c.AddParameter(p, AnimatorControllerParameterType.Bool);
            c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState rest = sm.AddState("Idle"); rest.motion = idle ? idle : walk;
            AnimatorState go = sm.AddState("Moving"); go.motion = walk ? walk : idle;
            sm.defaultState = rest;
            Link(rest, go, "Moving", true, .15f); Link(go, rest, "Moving", false, .2f);
            if (run)
            {
                AnimatorState dash = sm.AddState("Running"); dash.motion = run;
                Link(go, dash, "Chasing", true, .15f); Link(dash, go, "Chasing", false, .2f); Link(dash, rest, "Moving", false, .2f);
            }
            if (attack)
            {
                AnimatorState strike = sm.AddState("Attack"); strike.motion = attack;
                AnimatorStateTransition into = sm.AddAnyStateTransition(strike); into.hasExitTime = false; into.duration = .08f; into.canTransitionToSelf = false;
                into.AddCondition(AnimatorConditionMode.If, 0f, "Attack"); into.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
                AnimatorStateTransition back = strike.AddTransition(rest); back.hasExitTime = true; back.exitTime = .9f; back.duration = .12f;
            }
            if (hit)
            {
                AnimatorState flinch = sm.AddState("Hit"); flinch.motion = hit;
                AnimatorStateTransition into = sm.AddAnyStateTransition(flinch); into.hasExitTime = false; into.duration = .05f;
                into.AddCondition(AnimatorConditionMode.If, 0f, "Hit"); into.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
                AnimatorStateTransition back = flinch.AddTransition(rest); back.hasExitTime = true; back.exitTime = .85f; back.duration = .1f;
            }
            if (death)
            {
                AnimatorState dead = sm.AddState("Death"); dead.motion = death;
                AnimatorStateTransition into = sm.AddAnyStateTransition(dead); into.hasExitTime = false; into.duration = .08f; into.canTransitionToSelf = false;
                into.AddCondition(AnimatorConditionMode.If, 0f, "Dead");
                AnimatorStateTransition back = dead.AddTransition(rest); back.hasExitTime = false; back.duration = .1f; back.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            }
            EditorUtility.SetDirty(c);
            return c;
        }

        /// <summary>Every body of the wild in a row of ten a line, photographed from the front and from the game's camera, in
        /// their plain form and the second form of each (Library/CozyQuestWildLineup.png, -camera.png): facing, size, colours.</summary>
        public static void WildLineup()
        {
            var wild = Object.FindAnyObjectByType<WildMonsters>(FindObjectsInactive.Include);
            if (!wild) { File.WriteAllText("Library/CozyQuestWildLineup.result", "FAIL: no wild creatures in the scene\n"); return; }
            var stage = new GameObject("Wild lineup (temporary)");
            stage.transform.position = new Vector3(3000f, 0f, 3000f);
            try
            {
                for (int i = 0; i < wild.bodies.Length; i++)
                {
                    if (!wild.bodies[i]) continue;
                    for (int f = 0; f < 2; f++)
                    {
                        Monster m = Object.Instantiate(wild.bodies[i], stage.transform);
                        m.gameObject.SetActive(true);
                        // Ten a row, each row a storey lower (no row behind another from the front), plain and second form side by side.
                        m.transform.localPosition = new Vector3((i % 10) * 3.4f + f * 1.5f, (CozyQuest.MonsterKinds.Bodies[i].Flies ? 1.2f : 0f) - (i / 10) * 3.2f, 0f);
                        m.transform.localRotation = Quaternion.identity;
                        int kind = i * 3 + f;
                        if (kind < wild.looks.Length && wild.looks[kind])
                            foreach (Renderer r in m.GetComponentsInChildren<Renderer>()) if (!r.transform.IsChildOf(m.bar)) { var mats = r.sharedMaterials; for (int k = 0; k < mats.Length; k++) mats[k] = wild.looks[kind]; r.sharedMaterials = mats; }
                        if (m.animator) { m.animator.Rebind(); m.animator.Update(.2f); }
                    }
                }
                var cam = new GameObject("Lineup camera").AddComponent<Camera>();
                cam.transform.SetParent(stage.transform, false);
                cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.82f, .86f, .8f);
                var rt = new RenderTexture(2400, 1200, 24);
                cam.targetTexture = rt;
                foreach (var (file, pos, rot, size) in new[]{
                    ("Library/CozyQuestWildLineup.png", new Vector3(16f, -5f, 30f), Quaternion.Euler(4f, 180f, 0f), 9f),
                    ("Library/CozyQuestWildLineup-camera.png", new Vector3(13.5f, 26f, 12f) + Quaternion.Euler(0f, -45f, 0f) * new Vector3(0f, 0f, -34f), Quaternion.Euler(40f, -45f, 0f), 20f) })
                {
                    cam.transform.localPosition = pos; cam.transform.localRotation = rot; cam.orthographicSize = size;
                    cam.nearClipPlane = .1f; cam.farClipPlane = 200f;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
                    File.WriteAllBytes(file, tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }
                RenderTexture.active = null; cam.targetTexture = null; rt.Release();
                File.WriteAllText("Library/CozyQuestWildLineup.result", "PASS: " + wild.bodies.Length + " bodies photographed\n");
            }
            catch (System.Exception e) { File.WriteAllText("Library/CozyQuestWildLineup.result", "FAIL: " + e + "\n"); }
            finally { Object.DestroyImmediate(stage); }
        }
    }
}
