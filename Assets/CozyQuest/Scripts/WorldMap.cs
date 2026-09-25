using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The map. A camera high over the village draws it straight down into a texture, twice a second and only
    /// while a map is on screen, so what is built, tilled or felled shows. The round minimap in the corner shows the
    /// ground round the wanderer, north up, with an arrow for the wanderer and a flag for home; {Map}, or a click on the
    /// minimap, opens the whole village large with its places named.</summary>
    public sealed class WorldMap : MonoBehaviour, IVillageWindow
    {
        [Tooltip("Straight down over the village, orthographic, and off: it draws only when the map needs it.")] public Camera mapCamera;
        public VillagePlayer player;
        [Header("Minimap")]
        public RectTransform mini;
        public RawImage miniImage;
        public RectTransform miniArrow, miniHome;
        [Header("The whole village")]
        public RectTransform panel;
        public RawImage fullImage;
        public RectTransform fullArrow, fullHome;
        [Tooltip("A pin for each place, with a Label under it.")] public RectTransform[] pins = new RectTransform[0];
        public Transform[] places = new Transform[0];
        [Tooltip("The language key of each place's name.")] public string[] placeKeys = new string[0];
        [Tooltip("Left out of the map, like the sunbeams.")] public Renderer[] hideFromMap = new Renderer[0];
        /// <summary>Half the width of the ground the map covers, and of what the minimap shows, in metres.</summary>
        public const float Half = 26f, MiniHalf = 13f;
        const float Every = .5f;
        public bool IsOpen { get; private set; }
        /// <summary>Which bottom corner the minimap sits in (Settings, DISPLAY); left unless the player chose right.</summary>
        public static bool MinimapLeft
        {
            get => PlayerPrefs.GetInt(SideKey, 1) == 1;
            set { PlayerPrefs.SetInt(SideKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        const string SideKey = "CozyQuest.MinimapLeft";
        /// <summary>How many times the map has been drawn; for the checks.</summary>
        public int Drawn { get; private set; }
        public RenderTexture View => view;
        RenderTexture view;
        InputAction toggle, close;
        float nextDraw;
        bool drawing;
        readonly List<Renderer> hidden = new List<Renderer>();

        void Awake()
        {
            toggle = VillageKeys.Button("Map", Control.Map);
            // Not in the middle of something that holds the controls, like a cast or sleep; another window gives way.
            toggle.performed += _ => { if (!VillageKeys.Listening && (IsOpen || VillageWindows.AnyOpen || !player || !player.InputLocked)) SetOpen(!IsOpen); };
            close = new InputAction("Close map", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening && IsOpen) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
            if (mapCamera)
            {
                view = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32) { name = "Village map", useMipMap = true, autoGenerateMips = true };
                mapCamera.targetTexture = view; mapCamera.enabled = false;
            }
            if (miniImage) miniImage.texture = view;
            if (fullImage) fullImage.texture = view;
        }
        void OnEnable()
        {
            toggle?.Enable(); close?.Enable();
            Lang.Changed += Name;
            RenderPipelineManager.beginCameraRendering += Before; RenderPipelineManager.endCameraRendering += After;
        }
        void OnDisable()
        {
            toggle?.Disable(); close?.Disable();
            Lang.Changed -= Name;
            RenderPipelineManager.beginCameraRendering -= Before; RenderPipelineManager.endCameraRendering -= After;
            if (mapCamera) mapCamera.enabled = false;
        }
        void OnDestroy()
        {
            toggle?.Dispose(); close?.Dispose(); VillageWindows.Unregister(this);
            if (view) { view.Release(); Destroy(view); }
        }

        public void SetOpen(bool open)
        {
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(Sfx.BagRustle, open ? .8f : .6f, open ? 1.15f : 1.05f);
            bool wasOpen = IsOpen;
            IsOpen = open;
            if (panel) panel.gameObject.SetActive(open);
            if (open || wasOpen) player?.SetInputLocked(open);
            Cursor.visible = open; Cursor.lockState = CursorLockMode.None;
            if (open) { nextDraw = 0f; Name(); Place(); }
        }
        void Name()
        {
            for (int i = 0; i < pins.Length && i < placeKeys.Length; i++)
                if (pins[i]) Lang.Show(pins[i].Find("Label")?.GetComponent<Text>(), Lang.T(placeKeys[i]));
        }

        // Where a point of the village falls on the map, 0 to 1 each way.
        static Vector2 Uv(Vector3 world) => new Vector2((world.x + Half) / (2f * Half), (world.z + Half) / (2f * Half));
        float Facing => player ? (player.model ? player.model.eulerAngles.y : player.transform.eulerAngles.y) : 0f;
        bool HomeAt(out Vector3 home)
        {
            BuildWorld world = BuildWorld.Active;
            home = world && world.HasHome ? world.HomeSpawn : Vector3.zero;
            return world && world.HasHome;
        }
        bool MiniShown => mini && mini.gameObject.activeInHierarchy;

        void LateUpdate()
        {
            bool miniOn = player && !VillageWindows.AnyOpen;
            if (mini && mini.gameObject.activeSelf != miniOn) mini.gameObject.SetActive(miniOn);
            if (mini) Side(MinimapLeft);
            // One frame on, then off again: the camera draws into the texture in the frame it is enabled.
            if (drawing) { mapCamera.enabled = false; drawing = false; }
            else if (mapCamera && view && (IsOpen || MiniShown) && Time.unscaledTime >= nextDraw)
            {
                mapCamera.enabled = true; drawing = true; Drawn++;
                nextDraw = Time.unscaledTime + Every;
            }
            if (MiniShown) Follow();
            if (IsOpen) Place();
            if (MiniShown && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && player && !player.InputLocked
                && RectTransformUtility.RectangleContainsScreenPoint(mini, Mouse.current.position.ReadValue(), null)) SetOpen(true);
        }
        void Side(bool left)
        {
            Vector2 corner = left ? Vector2.zero : Vector2.right;
            if (mini.anchorMin == corner && mini.pivot == corner) return;
            mini.anchorMin = mini.anchorMax = mini.pivot = corner;
            mini.anchoredPosition = new Vector2(left ? 14f : -14f, 14f);
        }
        // The minimap: the ground round the wanderer, kept inside the map at its edges (the arrow moves off centre).
        void Follow()
        {
            if (!player || !miniImage) return;
            float span = MiniHalf / Half;
            Vector2 at = Uv(player.transform.position);
            Vector2 corner = new Vector2(Mathf.Clamp(at.x - span * .5f, 0f, 1f - span), Mathf.Clamp(at.y - span * .5f, 0f, 1f - span));
            miniImage.uvRect = new Rect(corner, new Vector2(span, span));
            Vector2 size = miniImage.rectTransform.rect.size;
            Vector2 Local(Vector2 uv) => Vector2.Scale((uv - corner) / span - new Vector2(.5f, .5f), size);
            if (miniArrow) { miniArrow.anchoredPosition = Local(at); miniArrow.localEulerAngles = new Vector3(0f, 0f, -Facing); }
            if (miniHome)
            {
                bool show = HomeAt(out Vector3 home);
                Vector2 spot = show ? Local(Uv(home)) : Vector2.zero;
                show &= Mathf.Abs(spot.x) < size.x * .46f && Mathf.Abs(spot.y) < size.y * .46f;
                if (miniHome.gameObject.activeSelf != show) miniHome.gameObject.SetActive(show);
                if (show) miniHome.anchoredPosition = spot;
            }
        }
        // The whole village: the arrow, home and every place where they stand.
        void Place()
        {
            if (!fullImage) return;
            Vector2 size = fullImage.rectTransform.rect.size;
            Vector2 Local(Vector3 world) => Vector2.Scale(Uv(world) - new Vector2(.5f, .5f), size);
            if (fullArrow && player) { fullArrow.anchoredPosition = Local(player.transform.position); fullArrow.localEulerAngles = new Vector3(0f, 0f, -Facing); }
            if (fullHome)
            {
                bool show = HomeAt(out Vector3 home);
                if (fullHome.gameObject.activeSelf != show) fullHome.gameObject.SetActive(show);
                if (show) fullHome.anchoredPosition = Local(home);
            }
            for (int i = 0; i < pins.Length && i < places.Length; i++)
                if (pins[i] && places[i]) pins[i].anchoredPosition = Local(places[i].position);
        }

        void Before(ScriptableRenderContext context, Camera camera)
        {
            if (camera != mapCamera) return;
            hidden.Clear();
            foreach (Renderer part in hideFromMap) if (part && !part.forceRenderingOff) { part.forceRenderingOff = true; hidden.Add(part); }
        }
        void After(ScriptableRenderContext context, Camera camera)
        {
            if (camera != mapCamera) return;
            foreach (Renderer part in hidden) if (part) part.forceRenderingOff = false;
            hidden.Clear();
        }
    }
}
