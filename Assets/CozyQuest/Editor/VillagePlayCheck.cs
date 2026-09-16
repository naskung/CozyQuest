using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    [InitializeOnLoad]
    public static class VillagePlayCheck
    {
        static VillagePlayCheck()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if(state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("CozyQuest.Check", false))
                {
                    SessionState.SetBool("CozyQuest.Check", false);
                    new GameObject("Temporary play validation").AddComponent<VillageCheckRunner>();
                }
            };
            EditorApplication.delayCall += Requested;
        }
        static void Requested()
        {
            if(!File.Exists("Library/CozyQuestCheck.request")) return;
            if(EditorApplication.isCompiling || EditorApplication.isUpdating) {EditorApplication.delayCall += Requested;return;}
            File.Delete("Library/CozyQuestCheck.request"); Run();
        }
        [MenuItem("CozyQuest/Validate playable village")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool("CozyQuest.Check", true);
            EditorApplication.isPlaying = true;
        }
    }
    // An editor-only, temporary component drives the real input and real collision motor.
    public sealed class VillageCheckRunner : MonoBehaviour
    {
        const string Report = "Library/CozyQuestValidation.txt";
        VillagePlayer player;
        Keyboard keyboard;
        bool failed;
        float audioPeak;
        readonly float[] outputSamples = new float[1024];
        void Update()
        {
            AudioListener.GetOutputData(outputSamples, 0);
            foreach(float sample in outputSamples) audioPeak=Mathf.Max(audioPeak,Mathf.Abs(sample));
        }
        IEnumerator Start()
        {
            File.WriteAllText(Report, "CozyQuest Unity play-mode validation\nUnity " + Application.unityVersion + "\n");
            Application.logMessageReceived += Log;
            IEnumerator tests = Tests();
            while(true)
            {
                object next;
                try { if(!tests.MoveNext()) break; next=tests.Current; }
                catch(Exception ex) {failed=true;File.AppendAllText(Report,"FAIL: "+ex+"\n");break;}
                yield return next;
            }
            if(keyboard != null) InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            if(player) {player.enabled=true;player.ReturnHome();}
            Application.logMessageReceived -= Log;
            File.AppendAllText(Report,failed?"RESULT: FAIL\n":"RESULT: PASS\n");
            if(failed) Debug.LogError("CozyQuest validation failed. See " + Report);
            else Debug.Log("CozyQuest: All play-mode checks passed. See " + Report);
            EditorApplication.isPlaying=false;
        }
        void Log(string message,string stack,LogType type)
        {
            if(type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {failed=true;File.AppendAllText(Report,"Runtime error: "+message+"\n"+stack+"\n");}
        }
        void Check(bool condition,string name)
        {
            if(!condition) throw new Exception(name);
            File.AppendAllText(Report,"PASS: "+name+"\n");
        }
        void Teleport(Vector3 pos)
        {
            player.ReturnHome();
            var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=pos;cc.enabled=true;Physics.SyncTransforms();
        }
        static float FlatDistance(Vector3 a,Vector3 b) => Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
        IEnumerator Tests()
        {
            yield return new WaitForSeconds(.5f);
            player=Object.FindAnyObjectByType<VillagePlayer>();
            Check(player && player.model && player.view,"Player, model and view references exist");
            Check(Object.FindObjectsByType<VillagePlayer>().Length==1,"Exactly one playable character");
            Check(Object.FindObjectsByType<AudioListener>().Length==1,"Exactly one audio listener");
            foreach(var go in Object.FindObjectsByType<GameObject>())
                if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go)>0) throw new Exception("Missing script on "+go.name);
            Check(true,"No missing script components in scene");
            foreach(var renderer in Object.FindObjectsByType<MeshRenderer>())
                foreach(var material in renderer.sharedMaterials) if(!material || !material.shader || !material.shader.isSupported) throw new Exception("Unsupported material on "+renderer.name);
            Check(true,"All scene mesh materials have supported shaders");
            int footstepClips=0;
            foreach(AudioClip clip in Resources.FindObjectsOfTypeAll<AudioClip>())
            {
                if(!clip.name.StartsWith("Cozy grass-earth ")) continue;
                footstepClips++;
                float[] pcm=new float[clip.samples*clip.channels];
                Check(clip.GetData(pcm,0), clip.name+" contains generated audio");
                float peak=0;
                foreach(float sample in pcm)
                {
                    if(float.IsNaN(sample) || float.IsInfinity(sample)) throw new Exception("Invalid footstep sample");
                    peak=Mathf.Max(peak,Mathf.Abs(sample));
                }
                if(peak<.1f || peak>.49f || Mathf.Abs(pcm[0])>.00001f || Mathf.Abs(pcm[pcm.Length-1])>.00001f)
                    throw new Exception("Footstep has missing sound, insufficient headroom or clicking endpoints: "+clip.name);
            }
            Check(footstepClips==16, "Eight walk and eight run variations have quiet headroom and click-free endpoints");
            Check(player.footstepSound.walkingVolume < player.footstepSound.runningVolume && player.footstepSound.masterVolume > 0,
                "Exposed default volumes keep walking lighter than running");
            keyboard=Keyboard.current;
            Check(keyboard!=null,"Input System keyboard detected");
            Vector3 forward=Vector3.ProjectOnPlane(player.view.forward,Vector3.up).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,forward);
            Key[] keys={Key.W,Key.S,Key.A,Key.D,Key.UpArrow,Key.DownArrow,Key.LeftArrow,Key.RightArrow};
            Vector3[] expected={forward,-forward,-right,right,forward,-forward,-right,right};
            for(int i=0;i<keys.Length;i++)
            {
                Teleport(new Vector3(3,.06f,-16));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Vector3 start=player.transform.position;
                float elapsed=0;
                while(elapsed<.3f)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys[i]));
                    yield return null;
                    elapsed+=Time.deltaTime;
                }
                Vector3 delta=Vector3.ProjectOnPlane(player.transform.position-start,Vector3.up);
                Check(Vector3.Dot(delta.normalized,expected[i])>.99f && delta.magnitude > player.speed*elapsed*.45f && delta.magnitude <= player.speed*elapsed+.15f,keys[i]+" moves correctly at walking speed");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            }
            Teleport(new Vector3(3,.06f,-16));
            Vector3 diagonalStart=player.transform.position;
            float diagonalTime=0;
            while(diagonalTime<.3f) {InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.D));yield return null;diagonalTime+=Time.deltaTime;}
            Check(FlatDistance(player.transform.position,diagonalStart) <= player.speed*diagonalTime+.15f && player.PlanarVelocity.magnitude <= player.speed+.1f,"Diagonal input is normalized (no speed boost)");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            yield return new WaitForSeconds(.3f);
            Vector3 idle=player.transform.position;yield return new WaitForSeconds(.2f);
            Check(FlatDistance(idle,player.transform.position)<.02f,"Releasing movement keys eases to a complete stop");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return null;
            Check(FlatDistance(player.transform.position,new Vector3(0,0,-6))<.05f,"R returns the character to spawn");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            var interactor=player.GetComponent<PlayerInteractor>();
            var frontDoor=Object.FindAnyObjectByType<HingedDoor>();
            var cottage=Object.FindAnyObjectByType<BuildingCutaway>();
            Check(interactor && frontDoor && cottage,"The cottage has a hinged door and its own cutaway");
            Check(Object.FindObjectsByType<VillagePlayer>()[0].GetComponentInChildren<BuildingCutaway>()==null,"No cutaway rides on the character; each building owns its own");
            bool ownShellOnly=cottage.shell.Length>0;
            foreach(var piece in cottage.shell) ownShellOnly &= piece && piece.transform.IsChildOf(cottage.transform);
            Check(ownShellOnly,"A cutaway only ever fades its own building ("+cottage.shell.Length+" pieces)");
            Vector3 doorstep=new Vector3(-8,.03f,1.45f);
            Teleport(doorstep);
            yield return null;
            var interactionHud=Object.FindAnyObjectByType<VillageHud>();
            Check(interactionHud.interaction && interactionHud.interaction.gameObject.activeSelf && interactionHud.interaction.text.Contains("open"),"Nearby cottage door shows one clear E prompt");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(frontDoor.IsOpen && FlatDistance(player.transform.position,doorstep)<.05f,"E opens the door and never teleports the character");
            Check(interactionHud.interaction.gameObject.activeSelf && interactionHud.interaction.text.Contains("close"),"The prompt follows the door from open to closed");
            Check(cottage.Opacity>.999f,"Standing outside leaves the cottage whole");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(!frontDoor.IsOpen,"E closes the door again from the same spot");
            // Exercise both real Input System Shift bindings before checking the motor directly.
            foreach(Key shift in new[]{Key.LeftShift, Key.RightShift})
            {
                Teleport(new Vector3(3,.06f,-16));
                yield return null;
                Vector3 runStart=player.transform.position;
                float elapsed=0;
                while(elapsed<.65f)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(shift, Key.W));
                    yield return null; elapsed+=Time.deltaTime;
                }
                Check(Mathf.Abs(player.PlanarVelocity.magnitude-player.runSpeed)<.12f && FlatDistance(runStart,player.transform.position)>player.speed*elapsed, shift+" runs visibly faster than walking");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
                yield return new WaitForSeconds(.25f);
                Check(Mathf.Abs(player.PlanarVelocity.magnitude-player.speed)<.12f, "Releasing "+shift+" returns to walking without releasing movement");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            }
            Teleport(new Vector3(3,.06f,-16));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,Key.RightShift,Key.W));
            yield return new WaitForSeconds(.4f);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightShift,Key.W));
            yield return new WaitForSeconds(.1f);
            Check(player.PlanarVelocity.magnitude>player.runSpeed-.12f, "Releasing one Shift keeps running while the other remains held");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Teleport(new Vector3(3,.06f,-16));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift,Key.W,Key.D));
            yield return new WaitForSeconds(.4f);
            Check(Mathf.Abs(player.PlanarVelocity.magnitude-player.runSpeed)<.12f, "Running diagonally has no speed boost");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Teleport(new Vector3(3,.06f,-16));
            Vector3 shiftOnly=player.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));
            yield return new WaitForSeconds(.2f);
            Check(FlatDistance(shiftOnly,player.transform.position)<.01f, "Shift alone does not move the character");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            Check(audioPeak > .00001f && audioPeak < .5f, "Footsteps reach Unity audio output with ample clipping headroom (peak " + audioPeak.ToString("F4") + ")");
            player.enabled=false;
            // Pose/contact checks use the same motor as real keyboard play.
            Teleport(new Vector3(3,.06f,-16));
            int stepsBefore = player.FootstepCount;
            float firstSpeed = 0;
            bool sawOppositeLimbs = false;
            Transform leftBoot = null, rightBoot = null, leftArm = null;
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>())
            {
                if (part.name == "Boot") { if(part.localPosition.x < 0) leftBoot=part; else rightBoot=part; }
                if (part.name == "Sleeve" && part.localPosition.x < 0) leftArm=part;
            }
            Check(leftBoot && rightBoot && leftArm, "Procedural leg and arm rig exists");
            for(int n=0;n<55;n++)
            {
                player.Move(Vector2.up,1f/60);
                if(n==0) firstSpeed=player.PlanarVelocity.magnitude;
                float leftAngle=Mathf.DeltaAngle(0,leftBoot.localEulerAngles.x);
                float rightAngle=Mathf.DeltaAngle(0,rightBoot.localEulerAngles.x);
                float armAngle=Mathf.DeltaAngle(0,leftArm.localEulerAngles.x);
                if(Mathf.Abs(leftAngle)>20 && leftAngle*rightAngle<0 && leftAngle*armAngle<0) sawOppositeLimbs=true;
            }
            Check(firstSpeed < player.speed*.2f && player.PlanarVelocity.magnitude > player.speed*.9f, "Walking accelerates smoothly to full speed");
            Check(sawOppositeLimbs, "Legs alternate with opposite arm swings over 20 degrees");
            Check(player.FootstepCount-stepsBefore >= 2, "Footfalls follow the walking gait");
            for(int n=0;n<45;n++) player.Move(Vector2.zero,1f/60);
            Check(player.PlanarVelocity.magnitude < .01f && player.GaitAmount < .01f, "Braking and walk pose settle fully at idle");
            Check(Quaternion.Angle(leftBoot.localRotation,Quaternion.identity)<.1f, "Boots return to their neutral idle pose");
            Vector3 idleBody=leftBoot.parent.localPosition;
            for(int n=0;n<20;n++) player.Move(Vector2.zero,1f/60);
            Check(Vector3.Distance(idleBody,leftBoot.parent.localPosition)>.001f, "Idle breathing remains subtly animated");
            int walkSteps=player.FootstepCount;
            Teleport(new Vector3(3,.06f,-16));
            for(int n=0;n<60;n++) player.Move(Vector2.up,1f/60);
            walkSteps=player.FootstepCount-walkSteps;
            int runSteps=player.FootstepCount;
            Teleport(new Vector3(3,.06f,-16));
            for(int n=0;n<60;n++) player.Move(Vector2.up,1f/60,true);
            runSteps=player.FootstepCount-runSteps;
            Check(runSteps>walkSteps, "Running increases footfall cadence");
            player.Move(Vector2.up,1f/60,false);
            Check(player.PlanarVelocity.magnitude>player.speed && player.PlanarVelocity.magnitude<player.runSpeed, "Run-to-walk transition eases down instead of snapping");
            // Test physical obstacles with the actual CharacterController and camera-relative motor.
            Vector2 north=new Vector2(Vector3.Dot(Vector3.forward,right),Vector3.Dot(Vector3.forward,forward));
            Vector2 east=new Vector2(Vector3.Dot(Vector3.right,right),Vector3.Dot(Vector3.right,forward));
            Teleport(new Vector3(-10,.06f,.5f));
            bool sawRecoil=false;
            for(int n=0;n<180;n++) {player.Move(north,1f/60);sawRecoil |= player.RecoilAmount > .1f;}
            Check(sawRecoil, "Hitting a wall triggers a visible recoil");
            Check(player.RecoilAmount < .01f && player.GaitAmount < .05f, "Holding against a wall recovers without endless stepping or recoil");
            int blockedSteps=player.FootstepCount;
            for(int n=0;n<60;n++) player.Move(north,1f/60);
            Check(blockedSteps==player.FootstepCount, "Blocked movement does not emit footfalls");
            Check(player.transform.position.z<2.5f && player.transform.position.z>.7f,"Cottage walls block walking through the house");
            Teleport(new Vector3(-10,.06f,-1));
            bool runRecoil=false;
            for(int n=0;n<150;n++) {player.Move(north,1f/60,true);runRecoil |= player.RecoilAmount>.1f;}
            Check(runRecoil && player.transform.position.z<2.5f && player.RecoilAmount<.01f, "Running into the cottage recoils and recovers without clipping");
            // Walking in is the only way in: no teleport, no second copy of the room, no other building touched.
            Teleport(new Vector3(-8,.06f,.6f));
            for(int n=0;n<200;n++) player.Move(north,1f/60);
            Check(player.transform.position.z<2.72f,"A shut door keeps the doorway closed");
            frontDoor.Interact(player);
            yield return new WaitForSeconds(.6f);
            Check(frontDoor.IsOpen && cottage.Opacity>.999f,"Opening the door alone does not fade the cottage");
            Vector3 previous=player.transform.position;
            float biggestHop=0;
            for(int n=0;n<260;n++)
            {
                player.Move(north,1f/60);
                biggestHop=Mathf.Max(biggestHop,FlatDistance(player.transform.position,previous));
                previous=player.transform.position;
            }
            Vector3 inside=player.transform.position;
            Check(inside.z>4f && inside.y>.5f,"Walking through the doorway carries the character onto the cottage floor");
            Check(biggestHop<player.speed/60f+.02f,"Entering is one continuous walk, never a jump (largest step "+biggestHop.ToString("F3")+" m)");
            yield return new WaitForSeconds(.6f);
            Check(cottage.Occupied && cottage.Opacity<.02f,"Standing inside softly dissolves that cottage's roof and camera-side walls");
            bool stillCasting=false;
            foreach(var piece in cottage.shell) stillCasting |= piece.shadowCastingMode==ShadowCastingMode.ShadowsOnly;
            Check(stillCasting,"A dissolved wall still casts, so the village outside is unchanged");
            for(int n=0;n<320;n++) player.Move(-north,1f/60);
            yield return new WaitForSeconds(.6f);
            Check(player.transform.position.z<2.6f && !cottage.Occupied && cottage.Opacity>.999f,"Walking back out restores the cottage behind the character");
            frontDoor.Interact(player);
            yield return new WaitForSeconds(.6f);
            Teleport(new Vector3(-12,.06f,-12));
            for(int n=0;n<120;n++) player.Move(north,1f/60);
            Check(player.transform.position.z< -10.15f,"Garden fence blocks walking through rails");
            Teleport(new Vector3(7,.06f,1));
            for(int n=0;n<120;n++) player.Move(north,1f/60);
            Check(player.transform.position.z<3.7f,"Tree trunk blocks movement");
            Teleport(new Vector3(22,.06f,0));
            for(int n=0;n<120;n++) player.Move(east,1f/60);
            Check(player.transform.position.x<23.4f,"Meadow boundary keeps the player on the map");
            Teleport(new Vector3(8,.06f,13));
            for(int n=0;n<55;n++) player.Move(north,1f/60);
            Check(player.transform.position.z>16 && player.transform.position.y>-.2f,"Cave entrance is reachable and has a walkable floor");
            var hud=Object.FindAnyObjectByType<VillageHud>();
            foreach(var landmark in hud.landmarks) {Teleport(landmark.position+Vector3.up*.06f);yield return null;}
            Check(hud.places.text.Contains("Welcome home"),"Visiting all three landmarks completes the exploration checklist");
            // The meadow has to be moving: grass bends, foliage follows, leaves cross on the wind.
            var wind=Object.FindAnyObjectByType<VillageWind>();
            Check(wind,"A meadow breeze drives the village");
            var sways=Object.FindObjectsByType<VillageSway>();
            Check(sways.Length>150,"Grass, foliage and blossoms bend with the breeze ("+sways.Length+" sway points)");
            int rootedSolid=0; VillageSway tuft=null;
            foreach(var sway in sways)
            {
                if(sway.GetComponentInChildren<Collider>()) rootedSolid++;
                if(!tuft && sway.name=="Grass patch") tuft=sway;
            }
            Check(rootedSolid==0,"Grass and foliage never block the walk");
            Check(tuft,"Meadow grass patches are present");
            // Undergrowth is cheap to add and expensive to draw. These budgets caught a 5,200 draw-call meadow once.
            var renderers=Object.FindObjectsByType<MeshRenderer>();
            int casters=0;
            foreach(var renderer in renderers) if(renderer.shadowCastingMode!=ShadowCastingMode.Off) casters++;
            Check(renderers.Length<900,"The village stays inside its draw-call budget ("+renderers.Length+" renderers)");
            Check(casters<550,"Shadow casters stay affordable ("+casters+" casting into "+UniversalRenderPipeline.asset.shadowCascadeCount+" cascades)");
            Quaternion settled=tuft.RestRotation;
            float bent=0;
            for(int n=0;n<90;n++) {yield return null;bent=Mathf.Max(bent,Quaternion.Angle(settled,tuft.transform.localRotation));}
            Check(bent>1.5f,"Grass bends in the breeze (peak "+bent.ToString("F1")+" degrees)");
            float breeze=wind.strength;
            wind.strength=0;
            yield return null; yield return null;
            Check(Quaternion.Angle(tuft.transform.localRotation,settled)<.05f,"Stilling the wind settles every blade back to rest");
            wind.strength=breeze;
            var drift=Object.FindAnyObjectByType<VillageLeafDrift>();
            Check(drift && drift.LeafCount>0,"Leaves drift across the meadow");
            var flying=drift.GetComponentsInChildren<MeshRenderer>();
            Check(flying.Length==drift.LeafCount,"Every drifting leaf is rendered");
            Vector3 leafStart=flying[0].transform.position;
            float lowest=99f;
            for(int n=0;n<90;n++) {yield return null;foreach(var flyer in flying) lowest=Mathf.Min(lowest,flyer.transform.position.y);}
            Check(Vector3.Distance(leafStart,flying[0].transform.position)>.3f,"Drifting leaves travel on the wind");
            Check(lowest>-.25f,"Drifting leaves recycle before sinking through the meadow");
            Teleport(new Vector3(3,.06f,-16));
            yield return new WaitForSeconds(.8f);
            var follow=Object.FindAnyObjectByType<VillageCamera>();
            Check(Vector3.Distance(follow.transform.position,player.transform.position+follow.offset)<.1f,"Elevated camera smoothly settles on its target");
            player.enabled=true;player.ReturnHome();
            yield return new WaitForSeconds(.5f);
            Check(player.transform.position.y>-.1f && player.transform.position.y<.2f,"Player stays grounded at spawn");
        }
    }
}
