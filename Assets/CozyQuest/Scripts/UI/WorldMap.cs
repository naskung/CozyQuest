using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The map. A camera high overhead draws the land straight down into a texture, twice a second and only
    /// while a map is on screen, so what is built, tilled or felled shows. It is centred on the chunk the wanderer is in
    /// and covers the 3 × 3 chunks loaded round it. The round minimap in the corner shows the ground round the
    /// wanderer, north up, with an arrow for the wanderer and a flag for home; {Map}, or a click on the minimap, opens
    /// the whole map large with the village's places named.</summary>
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
        [Header("The wide lands")]
        [Tooltip("The whole lands painted (Documentation/Tools/make_wide_lands.py): a click on the open map shows it, and another the land round the wanderer again.")]
        public Texture2D landsMap;
        [Tooltip("The line under the map saying a click changes it.")] public Text landsHint;
        /// <summary>Whether the open map shows the whole lands rather than the land round the wanderer.</summary>
        public bool WholeLands { get; private set; }
        readonly List<RectTransform> landPins = new List<RectTransform>();
        readonly List<(Vector3 at, string key)> landPlaces = new List<(Vector3, string)>();
        /// <summary>Half the width of the ground the map covers (the chunks loaded round the wanderer), and of what the
        /// minimap shows, in metres.</summary>
        public const float Half = 96f, MiniHalf = 13f;
        /// <summary>Renderers left out of the map, like the chunks' grass carpets: too fine to see from so high.</summary>
        public static readonly HashSet<Renderer> Unmapped = new HashSet<Renderer>();
        /// <summary>The middle of the ground the map shows now: the middle of the wanderer's chunk when it was drawn.</summary>
        public Vector3 Centre => drawnCentre;
        Vector3 drawnCentre;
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
        // The homestead's own marks: named signposts and trail markers, beacons, the day's digging spot. Each is a copy
        // of the first place pin.
        readonly List<RectTransform> marks = new List<RectTransform>();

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
                mapCamera.orthographicSize = Half;
                mapCamera.farClipPlane = Mathf.Max(mapCamera.farClipPlane, 80f);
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
            if (!open && WholeLands) ShowLands(false);
        }
        bool CanShowLands => landsMap && WideLands.Loaded;
        /// <summary>The whole lands on the open map (true), or the land round the wanderer (false).</summary>
        public void ShowLands(bool whole)
        {
            WholeLands = whole && CanShowLands;
            if (fullImage) { fullImage.texture = WholeLands ? landsMap : view; fullImage.uvRect = new Rect(0f, 0f, 1f, 1f); }
            if (WholeLands && landPlaces.Count == 0 && WideLands.Places != null)
            {
                WideLandsPlaces p = WideLands.Places;
                landPlaces.Add((new Vector3(10f, 0f, 12f), "place.willowmere"));
                foreach (WideLandsPlaces.Hamlet h in p.hamlets) landPlaces.Add((new Vector3(h.x, 0f, h.z), "place." + h.id));
                foreach (WideLandsPlaces.Lake l in p.lakes) if (l.id == "mere" || l.id == "tarn") landPlaces.Add((new Vector3(l.x, 0f, l.z), "place." + l.id));
                foreach (WideLandsPlaces.Fall f in p.falls) landPlaces.Add((new Vector3(f.x, 0f, f.z), "place.falls"));
            }
            for (int i = 0; i < pins.Length; i++) if (pins[i] && WholeLands) pins[i].gameObject.SetActive(false);
            foreach (RectTransform m in marks) if (m && WholeLands) m.gameObject.SetActive(false);
            for (int i = 0; i < Mathf.Max(landPins.Count, WholeLands ? landPlaces.Count : 0); i++)
            {
                if (i >= landPins.Count)
                {
                    if (pins.Length == 0 || !pins[0]) break;
                    RectTransform copy = Instantiate(pins[0], pins[0].parent);
                    copy.name = "Land pin " + (i + 1);
                    landPins.Add(copy);
                }
                landPins[i].gameObject.SetActive(WholeLands && i < landPlaces.Count);
                if (WholeLands && i < landPlaces.Count) Lang.Show(landPins[i].Find("Label")?.GetComponent<Text>(), Lang.T(landPlaces[i].key));
            }
            if (landsHint) { landsHint.gameObject.SetActive(CanShowLands); Lang.Show(landsHint, Lang.T(WholeLands ? "map.hint_near" : "map.hint_lands")); }
            if (IsOpen) Place();
        }
        void Name()
        {
            for (int i = 0; i < pins.Length && i < placeKeys.Length; i++)
                if (pins[i]) Lang.Show(pins[i].Find("Label")?.GetComponent<Text>(), Lang.T(placeKeys[i]));
        }

        // Where a point of the world falls on the map, 0 to 1 each way.
        Vector2 Uv(Vector3 world) => new Vector2((world.x - drawnCentre.x + Half) / (2f * Half), (world.z - drawnCentre.z + Half) / (2f * Half));
        // …on the whole lands' map.
        static Vector2 LandsUv(Vector3 world) => new Vector2((world.x - WideLands.OriginX) / WideLands.Span, (world.z - WideLands.OriginZ) / WideLands.Span);
        static bool OnMap(Vector2 uv) => uv.x > .02f && uv.x < .98f && uv.y > .02f && uv.y < .98f;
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
                // Over the wanderer's chunk. The camera draws later this frame, so the map reads the new middle at once.
                if (player)
                {
                    Vector3 middle = WorldGrid.Centre(WorldGrid.ChunkOf(player.transform.position));
                    Vector3 at = mapCamera.transform.position;
                    mapCamera.transform.position = new Vector3(middle.x, at.y, middle.z);
                    drawnCentre = middle;
                }
                mapCamera.enabled = true; drawing = true; Drawn++;
                nextDraw = Time.unscaledTime + Every;
            }
            if (MiniShown) Follow();
            if (IsOpen) Place();
            if (MiniShown && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && player && !player.InputLocked
                && RectTransformUtility.RectangleContainsScreenPoint(mini, Mouse.current.position.ReadValue(), null)) SetOpen(true);
            // A click on the open map turns it between the land round the wanderer and the whole lands.
            else if (IsOpen && fullImage && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && CanShowLands
                && RectTransformUtility.RectangleContainsScreenPoint(fullImage.rectTransform, Mouse.current.position.ReadValue(), null)) ShowLands(!WholeLands);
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
            if (WholeLands)
            {
                Vector2 OnLands(Vector3 world) => Vector2.Scale(LandsUv(world) - new Vector2(.5f, .5f), size);
                if (fullArrow && player) { fullArrow.anchoredPosition = OnLands(player.transform.position); fullArrow.localEulerAngles = new Vector3(0f, 0f, -Facing); }
                if (fullHome)
                {
                    bool home = HomeAt(out Vector3 at);
                    if (fullHome.gameObject.activeSelf != home) fullHome.gameObject.SetActive(home);
                    if (home) fullHome.anchoredPosition = OnLands(at);
                }
                for (int i = 0; i < landPins.Count && i < landPlaces.Count; i++) landPins[i].anchoredPosition = OnLands(landPlaces[i].at);
                return;
            }
            Vector2 Local(Vector3 world) => Vector2.Scale(Uv(world) - new Vector2(.5f, .5f), size);
            if (fullArrow && player) { fullArrow.anchoredPosition = Local(player.transform.position); fullArrow.localEulerAngles = new Vector3(0f, 0f, -Facing); }
            if (fullHome)
            {
                bool show = HomeAt(out Vector3 home) && OnMap(Uv(home));
                if (fullHome.gameObject.activeSelf != show) fullHome.gameObject.SetActive(show);
                if (show) fullHome.anchoredPosition = Local(home);
            }
            var wanted = Homestead.Marks();
            for (int i = 0; i < Mathf.Max(wanted.Count, marks.Count); i++)
            {
                if (i >= marks.Count)
                {
                    if (pins.Length == 0 || !pins[0]) break;
                    RectTransform copy = Instantiate(pins[0], pins[0].parent);
                    copy.name = "Mark " + (i + 1);
                    marks.Add(copy);
                }
                bool show = i < wanted.Count && OnMap(Uv(wanted[i].at));
                if (marks[i].gameObject.activeSelf != show) marks[i].gameObject.SetActive(show);
                if (!show) continue;
                marks[i].anchoredPosition = Local(wanted[i].at);
                Lang.Show(marks[i].Find("Label")?.GetComponent<Text>(), wanted[i].label);
            }
            // The village's places, while the village is on the map.
            for (int i = 0; i < pins.Length && i < places.Length; i++)
            {
                if (!pins[i] || !places[i]) continue;
                bool show = OnMap(Uv(places[i].position));
                if (pins[i].gameObject.activeSelf != show) pins[i].gameObject.SetActive(show);
                if (show) pins[i].anchoredPosition = Local(places[i].position);
            }
        }

        void Before(ScriptableRenderContext context, Camera camera)
        {
            if (camera != mapCamera) return;
            hidden.Clear();
            foreach (Renderer part in hideFromMap) if (part && !part.forceRenderingOff) { part.forceRenderingOff = true; hidden.Add(part); }
            foreach (Renderer part in Unmapped) if (part && !part.forceRenderingOff) { part.forceRenderingOff = true; hidden.Add(part); }
        }
        void After(ScriptableRenderContext context, Camera camera)
        {
            if (camera != mapCamera) return;
            foreach (Renderer part in hidden) if (part) part.forceRenderingOff = false;
            hidden.Clear();
        }
    }
}
