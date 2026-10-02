using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The market and the woods' creatures (Manas, 2026-10-02: "more market, lots of it, like an MMO: a blacksmith
    // selling weapons and tools, things to sell ... add simple combat"; buy and sell): the shops' window and their counters,
    // a market street of booths, the smith's weapons in the wanderer's hand (the KayKit adventurers' own, like the axe),
    // and slimes, skeletons and bats in the woods round the village, which never come into it.
    public static partial class VillageBuilder
    {
        const string WeaponFolder = Root + "/Characters/Weapons", WeaponLooksPath = WeaponFolder + "/Weapon looks.asset";

        // ---- Weapons in the hand.
        /// <summary>A KayKit adventurer's weapon (a part of its character), laid in the held tool's space as the axe is (under
        /// the hand slot, as the pack lays it there) and coloured from that character's atlas into the craft material.</summary>
        static Mesh KayKitWeaponMesh(WeaponType weapon)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitCharacters + "/" + weapon.from + ".fbx");
            MeshFilter filter = null;
            if (prefab) foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true)) if (f.name == weapon.part) filter = f;
            var mesh = new Mesh { name = "Weapon " + weapon.id };
            if (!filter || !filter.sharedMesh) { Debug.LogError("CozyQuest: " + weapon.from + " has no " + weapon.part + "."); return mesh; }
            Transform slot = filter.transform.parent;
            Matrix4x4 place = Matrix4x4.TRS(VillageWalkAnimation.ToolGripPoint, Quaternion.identity, Vector3.one * PuppetScale)
                * (slot ? slot.worldToLocalMatrix : Matrix4x4.identity) * filter.transform.localToWorldMatrix;
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            atlas.LoadImage(File.ReadAllBytes(KayKitCharacters + "/" + AtlasOf(weapon.from) + "_texture.png"));
            Mesh source = filter.sharedMesh;
            Vector3[] points = source.vertices, normals = source.normals; Vector2[] uv = source.uv;
            var vertices = new Vector3[points.Length]; var turned = new Vector3[points.Length]; var colours = new Color[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                vertices[i] = place.MultiplyPoint3x4(points[i]);
                turned[i] = place.MultiplyVector(i < normals.Length ? normals[i] : Vector3.up).normalized;
                Color c = i < uv.Length ? atlas.GetPixelBilinear(uv[i].x, uv[i].y).linear : Color.grey;
                Color.RGBToHSV(c, out _, out float sat, out float val);
                c.a = sat < .15f && val > .3f ? .32f : .06f;     // steel shines, wood and leather do not
                colours[i] = c;
            }
            Object.DestroyImmediate(atlas);
            mesh.vertices = vertices; mesh.normals = turned; mesh.colors = colours; mesh.triangles = source.triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
        /// <summary>A KayKit character's weapon part in its own hand slot's space (to hang on the puppet's slot as the pack
        /// does), coloured from that character's atlas into the craft material.</summary>
        static Mesh KayKitSlotMesh(string from, string part)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitCharacters + "/" + from + ".fbx");
            MeshFilter filter = null;
            if (prefab) foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true)) if (f.name == part) filter = f;
            var mesh = new Mesh { name = part };
            if (!filter || !filter.sharedMesh) { Debug.LogError("CozyQuest: " + from + " has no " + part + "."); return mesh; }
            Matrix4x4 place = (filter.transform.parent ? filter.transform.parent.worldToLocalMatrix : Matrix4x4.identity) * filter.transform.localToWorldMatrix;
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            atlas.LoadImage(File.ReadAllBytes(KayKitCharacters + "/" + AtlasOf(from) + "_texture.png"));
            Mesh source = filter.sharedMesh;
            Vector3[] points = source.vertices, normals = source.normals; Vector2[] uv = source.uv;
            var vertices = new Vector3[points.Length]; var turned = new Vector3[points.Length]; var colours = new Color[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                vertices[i] = place.MultiplyPoint3x4(points[i]);
                turned[i] = place.MultiplyVector(i < normals.Length ? normals[i] : Vector3.up).normalized;
                Color c = i < uv.Length ? atlas.GetPixelBilinear(uv[i].x, uv[i].y).linear : Color.grey;
                Color.RGBToHSV(c, out _, out float sat, out float val);
                c.a = sat < .15f && val > .3f ? .32f : .06f;
                colours[i] = c;
            }
            Object.DestroyImmediate(atlas);
            mesh.vertices = vertices; mesh.normals = turned; mesh.colors = colours; mesh.triangles = source.triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
        /// <summary>A Quaternius Modular Weapons model laid in the held tool's space as the KayKit sword is: its length along the
        /// sword's blade from the hand, its width along the sword's guard, gripped where the weapon says (from the butt), as
        /// long as it says (the sword, 1.07 m in the hand, is the measure), its materials' colours in the craft material.</summary>
        static Mesh QuaterniusWeaponMesh(WeaponType weapon, Mesh sword)
        {
            var mesh = new Mesh { name = "Weapon " + weapon.id };
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MegaKitImport.WeaponsFolder + "Models/" + weapon.part + ".fbx");
            if (!prefab) { Debug.LogError("CozyQuest: no Modular Weapons model " + weapon.part + "."); return mesh; }
            // The sword's frame in the hand: from the grip to its tip, and out along its guard.
            Vector3 grip = VillageWalkAnimation.ToolGripPoint, tip = grip;
            foreach (Vector3 v in sword.vertices) if ((v - grip).sqrMagnitude > (tip - grip).sqrMagnitude) tip = v;
            Vector3 blade = (tip - grip).normalized, guard = Vector3.zero;
            foreach (Vector3 v in sword.vertices) { Vector3 side = Vector3.ProjectOnPlane(v - grip, blade); if (side.sqrMagnitude > guard.sqrMagnitude) guard = side; }
            guard = guard.sqrMagnitude > 1e-8f ? guard.normalized : Vector3.Cross(blade, Vector3.right).normalized;
            float perMetre = sword.bounds.size.magnitude > 0f ? Mathf.Max(sword.bounds.size.x, sword.bounds.size.y, sword.bounds.size.z) / 1.07f : 1f;
            // The model: its length along z (its head or point at +z), its width along x.
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var colours = new List<Color>(); var triangles = new List<int>();
            var bounds = new Bounds(); bool any = false;
            foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh; if (!m) continue;
                Matrix4x4 to = prefab.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var renderer = f.GetComponent<MeshRenderer>();
                Vector3[] vs = m.vertices, ns = m.normals;
                int start = points.Count;
                var colourOf = new Color[vs.Length];
                for (int sub = 0; sub < m.subMeshCount; sub++)
                {
                    Material mat = renderer && sub < renderer.sharedMaterials.Length ? renderer.sharedMaterials[sub] : null;
                    // The pack's colours are linear already (made in Blender); steel shines, wood and string do not.
                    Color c = mat ? (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color) : Color.grey;
                    Color.RGBToHSV(c, out _, out float sat, out float val);
                    c.a = sat < .25f && val > .3f && val < .75f ? .32f : .06f;
                    foreach (int i in m.GetTriangles(sub)) { colourOf[i] = c; triangles.Add(start + i); }
                }
                for (int i = 0; i < vs.Length; i++)
                {
                    Vector3 q = to.MultiplyPoint3x4(vs[i]);
                    points.Add(q); normals.Add(to.MultiplyVector(i < ns.Length ? ns[i] : Vector3.up).normalized); colours.Add(colourOf[i]);
                    if (!any) bounds = new Bounds(q, Vector3.zero); else bounds.Encapsulate(q);
                    any = true;
                }
            }
            float length = Mathf.Max(1e-5f, bounds.size.z), scale = weapon.length * perMetre / length;
            Vector3 hold = new Vector3(bounds.center.x, bounds.center.y, bounds.min.z + weapon.grip * length);
            Quaternion turn = Quaternion.LookRotation(blade, guard) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.forward, Vector3.right));
            for (int i = 0; i < points.Count; i++) { points[i] = grip + turn * ((points[i] - hold) * scale); normals[i] = turn * normals[i]; }
            mesh.indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
        /// <summary>The Modular Weapons arrow, its point to +z, centred, so long.</summary>
        static Mesh ArrowMesh(string name, float length, float thick)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MegaKitImport.WeaponsFolder + "Models/Arrow.fbx");
            var mesh = new Mesh { name = name };
            if (!prefab) return mesh;
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var colours = new List<Color>(); var triangles = new List<int>();
            foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh; if (!m) continue;
                Matrix4x4 to = prefab.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var renderer = f.GetComponent<MeshRenderer>();
                Vector3[] vs = m.vertices, ns = m.normals;
                int start = points.Count;
                var colourOf = new Color[vs.Length];
                for (int sub = 0; sub < m.subMeshCount; sub++)
                {
                    Material mat = renderer && sub < renderer.sharedMaterials.Length ? renderer.sharedMaterials[sub] : null;
                    Color c = mat ? (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color) : Color.grey; c.a = .06f;
                    foreach (int i in m.GetTriangles(sub)) { colourOf[i] = c; triangles.Add(start + i); }
                }
                for (int i = 0; i < vs.Length; i++) { points.Add(to.MultiplyPoint3x4(vs[i])); normals.Add(to.MultiplyVector(i < ns.Length ? ns[i] : Vector3.up).normalized); colours.Add(colourOf[i]); }
            }
            var b = new Bounds(points[0], Vector3.zero); foreach (Vector3 q in points) b.Encapsulate(q);
            // Its point is at -y: turned to +z.
            Quaternion turn = Quaternion.FromToRotation(Vector3.down, Vector3.forward);
            float scale = length / Mathf.Max(1e-5f, b.size.y);
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 q = turn * ((points[i] - b.center) * scale);
                points[i] = new Vector3(q.x * thick, q.y * thick, q.z); normals[i] = turn * normals[i];
            }
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
        /// <summary>What the wanderer's weapons let fly, laid out and put away under the wanderer (PlayerCombat): an arrow, a
        /// crossbow bolt, a bolt of magic (a glowing ball with a light and a trail) and the hand axe, spinning.</summary>
        static void BuildShots(VillagePlayer player, Mesh handAxe)
        {
            var combat = player.GetComponent<PlayerCombat>();
            if (!combat) return;
            Transform stale = player.transform.Find("Shots");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            Transform shots = Node("Shots", Vector3.zero, player.transform);
            Projectile Shot(string name, Mesh mesh, string material, CozyQuest.Shot kind, float speed, float drop, float radius, float spin = 0f)
            {
                GameObject go = MeshObject(name, mesh, Vector3.zero, Vector3.one, material, shots);
                NoShadow(go);
                var p = go.AddComponent<Projectile>();
                p.kind = kind; p.speed = speed; p.drop = drop; p.radius = radius; p.spin = spin;
                go.SetActive(false);
                return p;
            }
            combat.arrow = Shot("Arrow", SaveMesh("Shot arrow", ArrowMesh("Shot arrow", .78f, 1.4f)), CraftMat, CozyQuest.Shot.Arrow, 26f, 3f, .35f);
            combat.bolt = Shot("Bolt", SaveMesh("Shot bolt", ArrowMesh("Shot bolt", .46f, 2f)), CraftMat, CozyQuest.Shot.Bolt, 32f, 1.5f, .35f);
            // The hand axe as it lies in the hand, centred on itself to spin.
            var spun = Object.Instantiate(handAxe); spun.name = "Shot axe";
            Vector3 middle = spun.bounds.center; Vector3[] vs = spun.vertices; for (int i = 0; i < vs.Length; i++) vs[i] -= middle; spun.vertices = vs; spun.RecalculateBounds();
            combat.axe = Shot("Thrown axe", SaveMesh("Shot axe", spun), CraftMat, CozyQuest.Shot.Axe, 16f, 0f, .45f, 900f);
            Material glow = ShaderMaterial("Magic bolt", "Universal Render Pipeline/Unlit");
            glow.SetColor("_BaseColor", new Color(1.1f, 2.1f, 2.6f)); EditorUtility.SetDirty(glow);
            GameObject ball = new GameObject("Magic bolt", typeof(MeshFilter), typeof(MeshRenderer));
            ball.transform.SetParent(shots, false); ball.transform.localScale = Vector3.one * .32f;
            ball.GetComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var ballRenderer = ball.GetComponent<MeshRenderer>(); ballRenderer.sharedMaterial = glow; ballRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var light = ball.AddComponent<Light>(); light.type = LightType.Point; light.range = 3.5f; light.intensity = 2.2f; light.color = new Color(.55f, .9f, 1f); light.shadows = LightShadows.None;
            var trail = ball.AddComponent<TrailRenderer>(); trail.time = .22f; trail.widthMultiplier = .22f; trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.sharedMaterial = glow; trail.shadowCastingMode = ShadowCastingMode.Off; trail.minVertexDistance = .05f;
            var magic = ball.AddComponent<Projectile>(); magic.kind = CozyQuest.Shot.Magic; magic.speed = 15f; magic.drop = 0f; magic.radius = .45f;
            ball.SetActive(false);
            combat.magic = magic;
            EditorUtility.SetDirty(combat);
        }
        /// <summary>The weapons' meshes and pictures (WeaponLooks), the held weapon in the wanderer's hand, the swings in their
        /// controller (AnimatedWanderer: slash, stab, heavy chop, and a flinch when bitten), and their combat.</summary>
        static string InstallCombat(VillagePlayer player)
        {
            if (!player) return "Combat: no wanderer";
            Directory.CreateDirectory(WeaponFolder);
            var looks = AssetDatabase.LoadAssetAtPath<WeaponLooks>(WeaponLooksPath);
            if (!looks) { looks = ScriptableObject.CreateInstance<WeaponLooks>(); AssetDatabase.CreateAsset(looks, WeaponLooksPath); }
            var ids = new List<string>(); var meshes = new List<Mesh>(); var icons = new List<Sprite>();
            // The KayKit sword is the measure the Quaternius weapons are laid in the hand by.
            Mesh sword = KayKitWeaponMesh(Weapons.Find("sword"));
            foreach (WeaponType weapon in Weapons.All)
            {
                Mesh mesh = SaveMesh("Weapon " + weapon.id, weapon.from == "Quaternius" ? QuaterniusWeaponMesh(weapon, sword) : KayKitWeaponMesh(weapon));
                ids.Add(weapon.id); meshes.Add(mesh);
            }
            BakeWeaponIcons(ids, meshes);
            foreach (string id in ids) icons.Add(AssetDatabase.LoadAssetAtPath<Sprite>(WeaponFolder + "/" + id + ".png"));
            looks.ids = ids.ToArray(); looks.meshes = meshes.ToArray(); looks.icons = icons.ToArray();
            EditorUtility.SetDirty(looks);
            var belt = player.GetComponent<PlayerToolbelt>();
            if (belt && belt.tool)
            {
                Transform stale = belt.tool.Find("Held weapon");
                if (stale) Object.DestroyImmediate(stale.gameObject);
                // At the tool's own origin: the weapons are laid in its space as they are held.
                GameObject held = MeshObject("Held weapon", meshes[0], Vector3.zero, Vector3.one, CraftMat, belt.tool);
                held.transform.localRotation = Quaternion.identity;
                held.SetActive(false);
                belt.weaponPiece = held; belt.weaponLooks = looks;
                EditorUtility.SetDirty(belt);
            }
            // A weapon dropped on the ground: the dropped things' own piece, its shape swapped for the weapon's.
            var ground = Object.FindAnyObjectByType<GroundItems>(FindObjectsInactive.Include);
            if (ground)
            {
                Transform staleDrop = ground.transform.Find("Dropped weapon template");
                if (staleDrop) Object.DestroyImmediate(staleDrop.gameObject);
                var drop = new GameObject("Dropped weapon template"); drop.transform.SetParent(ground.transform, false);
                Transform model = Node("Model", Vector3.zero, drop.transform);
                Transform shape = Node("Shape", Vector3.zero, model);
                MeshObject("Weapon", meshes[0], Vector3.zero, Vector3.one, CraftMat, shape).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                var near = drop.AddComponent<SphereCollider>(); near.isTrigger = true; near.radius = .55f; near.center = Vector3.up * .3f;
                drop.AddComponent<GroundItem>().model = model;
                drop.SetActive(false);
                ground.weapon = drop; ground.weaponLooks = looks;
                EditorUtility.SetDirty(ground);
            }
            if (!player.GetComponent<PlayerCombat>()) player.gameObject.AddComponent<PlayerCombat>();
            BuildShots(player, meshes[ids.IndexOf("hand_axe")]);
            // The twin daggers' other knife, on the puppet's left hand slot as the Rogue carries it.
            var animated = player.GetComponent<AnimatedWanderer>();
            Transform leftSlot = null;
            if (animated && animated.puppet) foreach (Transform t in animated.puppet.GetComponentsInChildren<Transform>(true)) if (t.name == "handslot.l") leftSlot = t;
            if (leftSlot)
            {
                Transform staleOff = leftSlot.Find("Offhand weapon");
                if (staleOff) Object.DestroyImmediate(staleOff.gameObject);
                GameObject off = MeshObject("Offhand weapon", SaveMesh("Weapon offhand knife", KayKitSlotMesh("Rogue", "Knife_Offhand")), Vector3.zero, Vector3.one, CraftMat, leftSlot);
                off.transform.localRotation = Quaternion.identity;
                off.SetActive(false);
                animated.offhandPiece = off;
                EditorUtility.SetDirty(animated);
            }
            // The swings: the wanderer's controller made again with them in it.
            Transform puppet = player.model ? player.model.Find("Wanderer puppet") : null;
            var animator = puppet ? puppet.GetComponent<Animator>() : null;
            if (animator) { animator.runtimeAnimatorController = WandererController(); EditorUtility.SetDirty(animator); }
            // Their pictures among the item icons.
            BuildItemIcons();
            int moves = 0; var acts = new HashSet<AnimatedWanderer.Act>();
            foreach (WeaponType w in Weapons.All) foreach (WeaponMove m in w.moves) { moves++; acts.Add(m.act); }
            foreach (WeaponMove m in Weapons.Fists.moves) { moves++; acts.Add(m.act); }
            return "Combat: " + ids.Count + " weapons (KayKit's and Quaternius's: " + string.Join(", ", ids) + ") and the fists, " + moves + " moves in their combos, " + acts.Count + " of them their own clips; arrows, bolts, magic and the thrown axe; "
                + (animator ? "the swings in the wanderer's controller" : "NO wanderer puppet");
        }
        /// <summary>The weapons' pictures (Characters/Weapons/{id}.png), as the goods' are rendered: from a little above, turned.</summary>
        static void BakeWeaponIcons(List<string> ids, List<Mesh> meshes)
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Vector3 look = new Vector3(.6f * Mathf.Cos(25f * Mathf.Deg2Rad), -Mathf.Sin(25f * Mathf.Deg2Rad), .8f * Mathf.Cos(25f * Mathf.Deg2Rad));
            Quaternion view = Quaternion.LookRotation(look, Vector3.up);
            var camera = new GameObject("Weapon icon camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 30f;
            var data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            camera.transform.rotation = view;
            // Laid diagonally across the picture, blade up to the right.
            Quaternion pose = Quaternion.AngleAxis(-40f, Vector3.forward) * Quaternion.AngleAxis(25f, Vector3.up);
            for (int i = 0; i < ids.Count; i++)
            {
                var model = new GameObject(ids[i] + " icon") { hideFlags = HideFlags.HideAndDontSave };
                model.transform.SetPositionAndRotation(IconStudio, view * pose);
                model.AddComponent<MeshFilter>().sharedMesh = meshes[i];
                var renderer = model.AddComponent<MeshRenderer>(); renderer.sharedMaterial = palette[CraftMat]; renderer.shadowCastingMode = ShadowCastingMode.Off;
                Frame(camera, model.transform);
                SaveIcon(camera, WeaponFolder + "/" + ids[i] + ".png", 128, true);
                Object.DestroyImmediate(model);
            }
            Object.DestroyImmediate(camera.gameObject);
        }
        /// <summary>The weapons' pictures among the item icons, by their keys (weapon.{id}), and the sword's for "Weapon".</summary>
        static void AddWeaponIcons(List<string> names, List<Sprite> sprites)
        {
            foreach (WeaponType weapon in Weapons.All)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(WeaponFolder + "/" + weapon.id + ".png");
                if (!sprite) continue;
                names.Add(Weapons.Item(weapon.id)); sprites.Add(sprite);
                if (weapon.id == "sword") { names.Add("Weapon"); sprites.Add(sprite); }
            }
        }

        // ---- The woods' creatures.
        /// <summary>How each kind is made: its file, how tall it stands, its clips (idle, moving, attack, death, hit), and its
        /// Monster numbers.</summary>
        static readonly (string kind, string file, float tall, string idle, string move, string attack, string death, string hit)[] MonsterKinds =
        {
            ("slime", "Monsters/Slime", .75f, "Slime_Idle", "Slime_Walk", "Slime_Attack", "Slime_Death", null),
            ("skeleton", "Monsters/Skeleton", 1.7f, "Skeleton_Idle", "Skeleton_Running", "Skeleton_Attack", "Skeleton_Death", null),
            ("bat", "Monsters/Bat", .7f, "Bat_Flying", "Bat_Flying", "Bat_Attack", "Bat_Death", "Bat_Hit"),
        };
        static AnimatorController MonsterController(string kind, AnimationClip idle, AnimationClip move, AnimationClip attack, AnimationClip death, AnimationClip hit)
        {
            AnimatorController c = NewController("Monster " + kind);
            c.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            c.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            c.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState rest = sm.AddState("Idle"); rest.motion = idle ? idle : move;
            AnimatorState go = sm.AddState("Moving"); go.motion = move ? move : idle;
            sm.defaultState = rest;
            Link(rest, go, "Moving", true, .15f); Link(go, rest, "Moving", false, .2f);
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
        /// <summary>One creature laid out (put away by its spawner as the one copies are made from): its model sized and
        /// turned to walk forwards, in the storybook look, animated, with its health bar.</summary>
        static Monster MonsterTemplate(string kind, Transform parent, out string note)
        {
            note = null;
            var spec = System.Array.Find(MonsterKinds, k => k.kind == kind);
            string path = QuaterniusFolder + "/" + spec.file + ".fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { note = kind + ": no " + path; return null; }
            AnimationClip Find(string name)
            {
                if (name == null) return null;
                AnimationClip found = null;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is AnimationClip clip && !clip.name.StartsWith("__preview") && clip.name.EndsWith("|" + name)) found = clip;
                return found;
            }
            var root = new GameObject(char.ToUpperInvariant(kind[0]) + kind.Substring(1));
            root.transform.SetParent(parent, false);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Model"; go.transform.SetParent(root.transform, false); go.transform.localPosition = Vector3.zero;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Color colour = materials[i] && materials[i].HasProperty("_BaseColor") ? materials[i].GetColor("_BaseColor") : Color.grey;
                    materials[i] = StorybookTextured("Monster " + kind + " " + (materials[i] ? materials[i].name : i.ToString()), null, colour);
                }
                r.sharedMaterials = materials;
                if (r is SkinnedMeshRenderer skin) { skin.updateWhenOffscreen = true; }
            }
            // Sized by its height, its feet on the ground.
            Bounds b = Bounds(go);
            if (b.size.y > .01f) go.transform.localScale *= spec.tall / b.size.y;
            b = Bounds(go);
            go.transform.localPosition = new Vector3(0f, -b.min.y + (kind == "bat" ? -.2f : 0f), 0f);
            // Facing +z: turned by where its head is, when it has one; Quaternius' creatures lie along their x.
            Transform head = null;
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) if (t.name.ToLowerInvariant().Contains("head")) { head = t; break; }
            if (head)
            {
                Vector3 toward = root.transform.InverseTransformPoint(head.position) - root.transform.InverseTransformPoint(b.center); toward.y = 0f;
                if (toward.sqrMagnitude > .0004f) go.transform.localRotation = Quaternion.FromToRotation(toward.normalized, Vector3.forward) * go.transform.localRotation;
                note = kind + " turned by its " + head.name;
            }
            var animator = go.GetComponent<Animator>();
            if (!animator) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = MonsterController(kind, Find(spec.idle), Find(spec.move), Find(spec.attack), Find(spec.death), Find(spec.hit));
            animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var monster = root.AddComponent<Monster>();
            monster.kind = kind; monster.animator = animator;
            switch (kind)
            {
                case "slime": monster.maxHealth = 18f; monster.damage = 6f; monster.walk = .7f; monster.run = 2f; monster.sight = 6f; monster.reach = 1.1f; monster.windUp = .45f; monster.cooldown = 1.6f;
                    monster.coins = 2; monster.loot = "slime_gel"; monster.lootChance = .7f; monster.radius = .45f; monster.roam = 4f; break;
                case "skeleton": monster.maxHealth = 40f; monster.damage = 12f; monster.walk = 1f; monster.run = 2.6f; monster.sight = 8f; monster.reach = 1.35f; monster.windUp = .5f; monster.cooldown = 1.7f;
                    monster.coins = 6; monster.loot = "bone"; monster.lootChance = .7f; monster.radius = .4f; monster.roam = 5f; break;
                default: monster.maxHealth = 14f; monster.damage = 5f; monster.walk = 1.4f; monster.run = 3.2f; monster.sight = 9f; monster.reach = 1.2f; monster.windUp = .3f; monster.cooldown = 1.3f;
                    monster.coins = 3; monster.loot = "bat_wing"; monster.lootChance = .5f; monster.radius = .4f; monster.flies = true; monster.hover = 1.3f; monster.roam = 6f; break;
            }
            // Its health bar over its head: a dark back and a fill (unlit quads), turned to the camera while it shows.
            Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            Material barBack = ShaderMaterial("Monster health bar back", "Universal Render Pipeline/Unlit"), barFront = ShaderMaterial("Monster health bar", "Universal Render Pipeline/Unlit");
            barBack.SetColor("_BaseColor", new Color(.12f, .1f, .1f)); barFront.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(barBack); EditorUtility.SetDirty(barFront);
            GameObject Quad(string name, Transform under, Vector3 size, Material material)
            {
                var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); piece.transform.SetParent(under, false); piece.transform.localScale = size;
                piece.GetComponent<MeshFilter>().sharedMesh = quad;
                var r = piece.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                return piece;
            }
            var bar = new GameObject("Health bar").transform; bar.SetParent(root.transform, false);
            bar.localPosition = Vector3.up * (spec.tall + (kind == "bat" ? monster.hover + .25f : .35f));
            Quad("Back", bar, new Vector3(.9f, .12f, 1f), barBack);
            var fill = new GameObject("Fill"); fill.transform.SetParent(bar, false);
            Quad("Inner", fill.transform, new Vector3(.86f, .08f, 1f), barFront);
            monster.bar = bar; monster.barFill = fill.transform;
            bar.gameObject.SetActive(false);
            EditorUtility.SetDirty(monster);
            return monster;
        }
        static Bounds Bounds(GameObject go)
        {
            bool any = false; var all = new Bounds();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) { if (!any) all = r.bounds; else all.Encapsulate(r.bounds); any = true; }
            return all;
        }
        /// <summary>The village, where no creature goes (MonsterSpawner.Safe): the old village, the green's quarter and the
        /// market street, as quads of world corners.</summary>
        static Vector2[] ValeSafeCorners()
        {
            Rect old = ValeOldCore;
            var corners = new List<Vector2> { old.min, new Vector2(old.xMax, old.yMin), old.max, new Vector2(old.xMin, old.yMax) };
            // The green's quarter, the market street and the workshops round them (out to the bowyer's range and the carpentry).
            foreach (var (u0, v0, u1, v1) in new[]{ (19f, -32f, 77f, 18f) })
                corners.AddRange(new[]{ VW(u0, v0), VW(u1, v0), VW(u1, v1), VW(u0, v1) });
            return corners.ToArray();
        }
        /// <summary>The creatures' haunts in the woods round the village: slimes by day and night, skeletons and bats by night.</summary>
        static string BuildValeMonsters(Transform root)
        {
            Transform group = Node("Woods' creatures", Vector3.zero, root);
            var notes = new List<string>(); var templates = new Dictionary<string, Monster>();
            Transform kept = Node("Laid out", Vector3.zero, group);
            foreach (var spec in MonsterKinds)
            {
                Monster m = MonsterTemplate(spec.kind, kept, out string note);
                if (note != null) notes.Add(note);
                if (m) templates[spec.kind] = m;
            }
            Vector2[] safe = ValeSafeCorners();
            int spawners = 0;
            void Haunt(string name, string kind, Vector2 at, float radius, int count, int from = 0, int to = 0)
            {
                if (!templates.TryGetValue(kind, out Monster template)) return;
                Transform node = Node(name, Flat3(at, ValeHeight(at.x, at.y)), group);
                Monster own = Object.Instantiate(template, node);
                own.name = template.name;
                var spawner = node.gameObject.AddComponent<MonsterSpawner>();
                spawner.template = own; spawner.count = count; spawner.radius = radius; spawner.respawn = kind == "skeleton" ? 75f : 45f;
                spawner.fromHour = from; spawner.toHour = to; spawner.safeCorners = safe;
                own.gameObject.SetActive(false);
                spawners++;
            }
            // North of the field terrace, in the woods the vale grew by; east past the green's quarter; the far bank's woods.
            Haunt("Slimes of the north woods", "slime", new Vector2(-6f, 44f), 9f, 3);
            Haunt("Skeletons of the north woods", "skeleton", new Vector2(4f, 50f), 8f, 2, 19, 5);
            Haunt("Slimes of the east woods", "slime", new Vector2(56f, 6f), 8f, 3);
            Haunt("Bats of the east woods", "bat", new Vector2(54f, -6f), 7f, 2, 19, 5);
            // (Out past the bowyer's range: the village reaches to there.)
            Haunt("Bats of the north-east woods", "bat", new Vector2(16f, 53f), 6f, 2, 19, 5);
            Haunt("Skeletons of the north-east woods", "skeleton", new Vector2(25f, 55f), 6f, 2, 19, 5);
            Haunt("Slimes of the far bank", "slime", new Vector2(-39f, -32f), 4.5f, 2);
            kept.gameObject.SetActive(false);
            return "Creatures: " + spawners + " haunts of slimes, skeletons (by night) and bats (by night) in the woods round the village, none into it"
                + (notes.Count > 0 ? " (" + string.Join("; ", notes) + ")" : "");
        }

        // ---- The shops.
        /// <summary>The shop's window: its name on the ribbon, Buy and Sell tabs, two rows of cards with their pictures, names,
        /// prices and how many are carried, pages, the coins, and a line about what is hovered.</summary>
        static ShopWindow BuildShopWindow(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return null;
            Replace(hud, "Shop panel");
            var window = hud.GetComponent<ShopWindow>();
            if (!window) window = hud.gameObject.AddComponent<ShopWindow>();
            const float width = 900f, height = 500f, left = 36f, gap = 8f;
            RectTransform panel = Panel("Shop panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(width, height));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, "", out Text title);
            Label("Close hint", panel, Lang.English("ui.esc_close"), new Vector2(left, -40), new Vector2(200, 18), 12, FontStyle.Normal).color = InkMuted;
            Text coins = Label("Coins", panel, "", new Vector2(width - left - 260, -40), new Vector2(200, 18), 13, FontStyle.Bold);
            coins.alignment = TextAnchor.UpperRight; coins.color = Ink;
            RectTransform close = Panel("Close button", panel, Vector2.one, new Vector2(.5f, .5f), new Vector2(-40, -40), new Vector2(40, 40));
            Image face = close.GetComponent<Image>(); face.sprite = Ui("Round button"); face.type = Image.Type.Simple; face.color = Color.white; face.raycastTarget = true;
            Text cross = Centred(close, "×", 22, true, Ink); cross.rectTransform.offsetMin = new Vector2(0, 3);
            var tabs = new RectTransform[2];
            string[] tabKeys = { "ui.shop_buy", "ui.shop_sell" };
            for (int i = 0; i < 2; i++)
            {
                RectTransform tab = Panel("Tab " + tabKeys[i], panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left + i * 156f, -66), new Vector2(150, 36));
                Skin(tab, "Card", 2.4f).raycastTarget = true;
                Centred(tab, Lang.English(tabKeys[i]), 13, true, Ink);
                tabs[i] = tab;
            }
            const int columns = 8, rows = 2;
            float cardWidth = (width - left * 2f - gap * (columns - 1)) / columns, cardHeight = 150f;
            var cards = new RectTransform[columns * rows];
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = Panel("Ware " + (i + 1), panel, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(left + i % columns * (cardWidth + gap), -116 - i / columns * (cardHeight + 10f)), new Vector2(cardWidth, cardHeight));
                Skin(card, "Card", 2.2f).raycastTarget = true;
                Picture("Icon", card, new Vector2(.5f, 1), new Vector2(0, -50), new Vector2(72, 72));
                Text name = Label("Title", card, "", new Vector2(5, -92), new Vector2(cardWidth - 10, 32), 12, FontStyle.Bold);
                name.alignment = TextAnchor.UpperCenter; name.color = Ink; name.horizontalOverflow = HorizontalWrapMode.Wrap;
                name.resizeTextForBestFit = true; name.resizeTextMinSize = 9; name.resizeTextMaxSize = 12;
                Text price = Label("Price", card, "", new Vector2(5, -126), new Vector2(cardWidth - 10, 18), 12, FontStyle.Bold);
                price.alignment = TextAnchor.UpperCenter; price.color = new Color(.62f, .42f, .12f);
                Text carried = Label("Carried", card, "", Vector2.zero, new Vector2(44, 16), 11, FontStyle.Bold);
                carried.rectTransform.anchorMin = carried.rectTransform.anchorMax = carried.rectTransform.pivot = Vector2.one;
                carried.rectTransform.anchoredPosition = new Vector2(-7, -6); carried.alignment = TextAnchor.UpperRight; carried.color = InkMuted;
                cards[i] = card;
            }
            RectTransform Arrow(string name, string glyph, float x)
            {
                RectTransform b = Panel(name, panel, new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(x, -84), new Vector2(36, 36));
                Image i = b.GetComponent<Image>(); i.sprite = Ui("Round button"); i.type = Image.Type.Simple; i.color = Color.white; i.raycastTarget = true;
                Centred(b, glyph, 18, true, Ink);
                return b;
            }
            RectTransform previous = Arrow("Previous page", "‹", -150), next = Arrow("Next page", "›", -60);
            Text page = Label("Page", panel, "", new Vector2(width - 140, -76), new Vector2(46, 18), 12, FontStyle.Bold);
            page.alignment = TextAnchor.UpperCenter; page.color = InkMuted;
            Text detail = Label("Detail", panel, "", new Vector2(left, -448), new Vector2(width - left * 2f, 40), 13, FontStyle.Normal);
            detail.color = InkMuted; detail.horizontalOverflow = HorizontalWrapMode.Wrap;
            window.panel = panel; window.player = player; window.title = title; window.coins = coins; window.detail = detail; window.pageLabel = page;
            window.tabs = tabs; window.cards = cards; window.closeButton = close; window.previous = previous; window.next = next;
            window.icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath);
            window.tabSprite = Ui("Card"); window.tabActive = Ui("Card worn"); window.cardSprite = Ui("Card"); window.cardHover = Ui("Card worn");
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(window);
            return window;
        }
        /// <summary>The market street's booths, as the folk need them: which shop, where its keeper stands, which way.</summary>
        static readonly List<(string shop, Vector3 at, float yaw)> valeBooths = new List<(string, Vector3, float)>();
        /// <summary>The market street (along the lane from the east house to the green): six of the props kit's stalls, three
        /// a side, their fronts to the lane, each a shop with its goods beside it and its keeper's place behind; and the
        /// shops' counters at the smithy, the shop, the bakery, the inn's bar, the flower cottage and the market round the well.</summary>
        static string BuildValeMarket(Transform root, List<Bounds> keep, VillagePlayer player)
        {
            valeBooths.Clear();
            ShopWindow window = BuildShopWindow(Object.FindAnyObjectByType<VillageHud>(), player);
            Transform group = Node("Market street", Vector3.zero, root);
            List<Vector2> lane = ValeLanes[5].line;
            float half = ValeLanes[5].half;
            // A point along the lane, its heading and its left (north of it, on the picture) side.
            void Along(float s, out Vector2 at, out Vector2 dir)
            {
                at = lane[0]; dir = (lane[1] - lane[0]).normalized;
                for (int i = 0; i + 1 < lane.Count; i++)
                {
                    float length = Vector2.Distance(lane[i], lane[i + 1]);
                    dir = (lane[i + 1] - lane[i]).normalized;
                    if (s <= length) { at = lane[i] + dir * s; return; }
                    s -= length; at = lane[i + 1];
                }
            }
            int booths = 0;
            // The market's own traders keep booths on the street (the fishmonger, the travelling merchant, the grocer); the
            // craftsmen sell at their workshops (ValeWorkshopStalls).
            foreach (var (shop, s, north, goods) in new[]{ ("grocer", 10f, false, new[]{ "FarmCrate_Apple", "FarmCrate_Carrot" }),
                ("tackle", 13.5f, false, new[]{ "Bucket_Wooden_1", "Rope_1" }), ("general", 17f, false, new[]{ "Barrel", "Crate_Wooden" }) })
            {
                Along(s, out Vector2 on, out Vector2 dir);
                Vector2 left = new Vector2(-dir.y, dir.x), side = north ? left : -left;
                // North on the picture is the lane's left as it runs on to the green.
                Vector2 middle = on + side * (half + 1.45f);
                float yaw = Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg;
                Vector3 floor = Flat3(middle, ValeHeight(middle.x, middle.y));
                GameObject booth = KitPropObject("Stall_Empty", group, floor, yaw);
                booth.name = "Booth " + shop;
                Vector3 across = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                KitPropObject(goods[0], group, floor + across * 1.35f, yaw + 10f);
                KitPropObject(goods[1], group, floor - across * 1.35f, yaw - 15f);
                ValeTake(middle, new Vector2(3.2f, 2.4f));
                keep.Add(new Bounds(Flat3(middle, 1f), new Vector3(4f, 4f, 3f)));
                // Its counter before it on the lane's side; its keeper behind it.
                ShopCounter(shop, Flat3(middle - side * .9f, ValeHeight(middle.x, middle.y)), group, window, 1.6f);
                Vector2 keeper = middle + side * 1.05f;
                valeBooths.Add((shop, Flat3(keeper, ValeHeight(keeper.x, keeper.y)), yaw));
                booths++;
            }
            // The shops in the green's quarter, the inn's bar, and the market round the well.
            ValeHouse H(string id) => ValeHouseCalled(id);
            Vector3 Front(ValeHouse h, float x, float out1) { Vector2 p = h.Local(x, -h.d * .5f - out1); return Flat3(p, ValeHeight(p.x, p.y)); }
            var counters = new List<string>();
            void Counter(string shop, Vector3 at, float reach = 1.5f) { ShopCounter(shop, at, group, window, reach); counters.Add(shop); }
            Counter("smith", Front(H("Smithy"), -.2f, 1.6f), 1.8f);
            // The workshops' stalls by their doors (VillageBuilder.ValeQuarter.cs lays them), their keepers behind them.
            valeStallKeepers.Clear();
            foreach (var (house, x) in ValeWorkshopStalls)
            {
                ValeHouse h = H(house);
                string shop = ValeWorkshopShop(house);
                Counter(shop, Front(h, x, 1.9f), 1.8f);
                Vector2 keeper = h.Local(x, -h.d * .5f - 1f);
                valeStallKeepers.Add((shop, Flat3(keeper, ValeHeight(keeper.x, keeper.y)), h.yaw + 180f));
            }
            // Two straw men on the bowyer's range east of his cabin, to shoot at and to try a weapon on.
            int dummies = 0;
            ValeHouse range = H("Bowyer cabin");
            foreach (var (x, z) in new[]{ (range.w * .5f + 6.5f, -.6f), (range.w * .5f + 7.2f, 1.6f) })
            {
                Vector2 p = range.Local(x, z);
                Vector3 floor = Flat3(p, ValeHeight(p.x, p.y));
                GameObject dummy = KitPropObject("Dummy", group, floor, range.yaw);
                dummy.name = "Training dummy " + (++dummies);
                var post = dummy.AddComponent<CapsuleCollider>(); post.center = Vector3.up * .9f; post.height = 1.8f; post.radius = .3f;
                dummy.AddComponent<TrainingDummy>();
                ValeTake(p, new Vector2(1f, 1f));
                keep.Add(new Bounds(Flat3(p, 1f), new Vector3(1.6f, 3f, 1.6f)));
            }
            // The range itself kept open, from the cabin's east wall to past the straw men: no tree or bush in a shot's way.
            {
                var shooting = new Bounds(Flat3(range.Local(range.w * .5f + .4f, -3f), 1f), Vector3.zero);
                foreach (var (x, z) in new[]{ (range.w * .5f + .4f, 4f), (range.w * .5f + 10f, -3f), (range.w * .5f + 10f, 4f) }) shooting.Encapsulate(Flat3(range.Local(x, z), 1f));
                shooting.size = new Vector3(shooting.size.x, 6f, shooting.size.z);
                keep.Add(shooting);
            }
            Counter("general", Front(H("Store"), 0f, 1f));
            Counter("bakery", Front(H("Bakery"), 2.4f, 1.9f), 1.8f);
            Counter("florist", Front(H("Flower cottage"), 0f, 1.6f));
            ValeHouse inn = H("Inn");
            Vector2 bar = inn.Local(-inn.w * .5f + 2.4f, -.8f);
            Counter("inn", Flat3(bar, ValeHouseBase(inn).y + inn.plinth), 1.3f);
            foreach (var (what, deg) in ValeKitStalls) Counter(what == "fruit" ? "grocer" : what == "bread" ? "bakery" : "florist", Flat3(ValeRingAt(deg, 3.5f)), 1.3f);
            return "Market: " + booths + " booths on the market street, counters at " + string.Join(", ", counters) + ", " + dummies + " training dummies, the shop window"
                + (window ? "" : " (NO HUD for the shop window)");
        }
        /// <summary>The workshops' stalls: the house, and how far across its front the stall stands.</summary>
        static readonly (string house, float x)[] ValeWorkshopStalls = { ("Tailor shop", 1.6f), ("Apothecary", 1.6f), ("Carpentry", -2.2f), ("Bowyer cabin", 1.7f) };
        static string ValeWorkshopShop(string house) => house == "Tailor shop" ? "tailor" : house == "Apothecary" ? "apothecary" : house == "Carpentry" ? "carpenter" : "bowyer";
        /// <summary>Where the workshops' keepers stand behind their stalls, for the folk: which shop, where, facing which way.</summary>
        static readonly List<(string shop, Vector3 at, float yaw)> valeStallKeepers = new List<(string, Vector3, float)>();
        /// <summary>A shop's counter: {Use} within a step and a half of it opens its window.</summary>
        static VillageShop ShopCounter(string shop, Vector3 at, Transform parent, ShopWindow window, float reach = 1.5f)
        {
            Transform node = Node("Shop counter " + shop, at, parent);
            var trigger = node.gameObject.AddComponent<SphereCollider>(); trigger.isTrigger = true; trigger.radius = reach; trigger.center = Vector3.up * .9f;
            var counter = node.gameObject.AddComponent<VillageShop>();
            counter.shop = shop; counter.window = window;
            EditorUtility.SetDirty(counter);
            return counter;
        }
    }
}
