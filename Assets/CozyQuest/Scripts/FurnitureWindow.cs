using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The window a furnishing opens with {Use}. A store shows what it holds beside the bag: click a stack to
    /// move it across. A station lists what it makes: pick one to see what goes in (the bag and any store within six
    /// metres count), make one or five, watch the job, collect what it made, and put wood on the fire. An animal home
    /// takes feed and gives what the animals make. Stalls buy from the bag, the repair bench takes furniture apart, a
    /// lockbox keeps savings, a mailbox or a bookshelf is read, and a signpost is named. Clicks are read from the mouse
    /// directly, like the other windows.</summary>
    public sealed class FurnitureWindow : MonoBehaviour, IVillageWindow
    {
        public enum Mode { Store, Station, Herd, Sell, Dismantle, Savings, Read, Name }
        public RectTransform panel, closeButton;
        public Text title, about, detail;
        public ItemIcons icons;
        public Sprite slotSprite, slotDim, cardSprite, cardHover, cardChosen;
        [Header("A store beside the bag")]
        public RectTransform storeGroup;
        public RectTransform[] slots = new RectTransform[0];
        public RectTransform bagGroup;
        public RectTransform[] bagSlots = new RectTransform[0];
        public RectTransform putAll, takeAll, pagePrev, pageNext;
        public Text pageLabel, storeTitle, bagTitle;
        [Header("A station")]
        public RectTransform stationGroup;
        public RectTransform[] cards = new RectTransform[0];
        public Image pickIcon;
        public Text pickName, pickTime;
        public Image[] needIcons = new Image[0];
        public Text[] needTexts = new Text[0];
        public RectTransform makeOne, makeFive;
        public Image jobFill;
        public Text jobText;
        [Header("What it made, and its fuel")]
        public RectTransform trayGroup;
        public Image trayIcon;
        public Text trayText;
        public RectTransform collect;
        public RectTransform fuelGroup;
        public Image fuelIcon;
        public Text fuelText;
        public RectTransform addFuel;
        [Header("Savings")]
        public RectTransform savingsGroup;
        public Text savingsText;
        public RectTransform deposit10, depositAll, withdraw10, withdrawAll;
        [Header("Reading")]
        public RectTransform readGroup;
        public Text readText;
        public RectTransform next, take;
        [Header("A name")]
        public RectTransform nameGroup;
        public InputField nameField;
        public RectTransform saveName;

        static FurnitureWindow active;
        public bool IsOpen { get; private set; }
        public Mode Showing { get; private set; }
        public FurnitureInstance Piece { get; private set; }
        public int Chosen { get; private set; }
        VillagePlayer player;
        InputAction close;
        int page, readIndex;
        string note;
        float noteUntil;
        readonly List<string> bagKeys = new List<string>();
        readonly List<(int slot, bool stored)> bagTools = new List<(int, bool)>();

        void Awake()
        {
            active = this;
            close = new InputAction("Close furniture", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening || Showing == Mode.Name) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
        }
        void OnEnable() { close?.Enable(); Lang.Changed += Refresh; }
        void OnDisable() { close?.Disable(); Lang.Changed -= Refresh; }
        void OnDestroy() { close?.Dispose(); VillageWindows.Unregister(this); if (active == this) active = null; }

        /// <summary>Opens the window for a piece, in the mode it needs.</summary>
        public static bool Open(FurnitureInstance piece, VillagePlayer player)
        {
            FurnitureWindow window = active ? active : FindAnyObjectByType<FurnitureWindow>();
            if (!window || !piece) return false;
            FurnitureUse use = piece.Use;
            Mode mode = use.Station ? Mode.Station : use.herd != Herd.None ? Mode.Herd : use.Store ? Mode.Store
                : use.special switch { Special.Sell => Mode.Sell, Special.Dismantle => Mode.Dismantle, Special.Savings => Mode.Savings, Special.Mark => Mode.Name, _ => Mode.Read };
            window.Show(piece, player, mode);
            return true;
        }
        public void Show(FurnitureInstance piece, VillagePlayer by, Mode mode)
        {
            Piece = piece; player = by; Showing = mode; page = 0; Chosen = 0; note = null;
            readIndex = piece.Use.reads == ReadKind.Tips ? Random.Range(0, Homestead.Tips) : piece.state.read;
            SetOpen(true);
            if (mode == Mode.Name) BeginName();
            if (mode == Mode.Store || mode == Mode.Herd) VillageSounds.PlayAt(piece.Use.keeps == Keeps.Tools ? Sfx.Latch : Sfx.ChestOpen, piece.transform.position, .7f);
            else if (mode == Mode.Read || mode == Mode.Name) VillageSounds.Play(piece.Use.special == Special.Mail ? Sfx.Mail : Sfx.Book, .6f);
            else VillageSounds.Play(Sfx.Click, .5f);
        }
        public void SetOpen(bool open)
        {
            if (open) VillageWindows.Opening(this);
            bool wasOpen = IsOpen;
            IsOpen = open;
            if (panel) panel.gameObject.SetActive(open);
            if (open || wasOpen) player?.SetInputLocked(open);
            Cursor.visible = open; Cursor.lockState = CursorLockMode.None;
            if (!open)
            {
                if (wasOpen && Piece && (Showing == Mode.Store || Showing == Mode.Herd)) VillageSounds.PlayAt(Sfx.ChestClose, Piece.transform.position, .6f);
                if (VillageKeys.Listening && Showing == Mode.Name) VillageKeys.Listening = false;
                Piece = null;
                return;
            }
            Refresh();
        }

        // ---- Drawing it.
        void Refresh()
        {
            if (!IsOpen || !Piece) return;
            FurnitureUse use = Piece.Use;
            Lang.Show(title, Piece.Name.ToUpper());
            Lang.Show(about, FurnitureText.About(Piece.id));
            bool store = Showing == Mode.Store || Showing == Mode.Herd, station = Showing == Mode.Station, bag = store || Showing == Mode.Sell || Showing == Mode.Dismantle;
            Active(storeGroup, store); Active(bagGroup, bag); Active(stationGroup, station);
            Active(trayGroup, station || Showing == Mode.Herd); Active(fuelGroup, station && use.fuel == FuelKind.Wood);
            Active(savingsGroup, Showing == Mode.Savings); Active(readGroup, Showing == Mode.Read || Showing == Mode.Sell || Showing == Mode.Dismantle); Active(nameGroup, Showing == Mode.Name);
            Active(putAll, store); Active(takeAll, store);
            if (store) ShowStore();
            if (bag) ShowBag();
            if (station) ShowStation();
            if (station || Showing == Mode.Herd) ShowTray();
            if (station && use.fuel == FuelKind.Wood) ShowFuel();
            if (Showing == Mode.Savings) ShowSavings();
            if (Showing == Mode.Read) ShowRead();
            if (readText) readText.rectTransform.sizeDelta = new Vector2(Showing == Mode.Read ? 848f : 420f, 360f);
            if (Showing == Mode.Sell || Showing == Mode.Dismantle) { Lang.Show(readText, Lang.T(Showing == Mode.Sell ? "window.sell_hint" : "window.dismantle_hint")); Active(take, false); Active(next, false); }
            ShowNote(null);
        }
        static void Active(Component part, bool on) { if (part && part.gameObject.activeSelf != on) part.gameObject.SetActive(on); }
        bool Tools => Goods.KeepsTools(Piece.Use.keeps);
        StoreBox Box => Showing == Mode.Herd ? Piece.state.box : Piece.Box;
        int Capacity => Showing == Mode.Herd ? 4 : Piece.Use.slots;
        void ShowStore()
        {
            StoreBox box = Box;
            int count = Tools ? box.tools.Count : box.keys.Count;
            int pages = Mathf.Max(1, Mathf.CeilToInt(Capacity / (float)Mathf.Max(1, slots.Length)));
            page = Mathf.Clamp(page, 0, pages - 1);
            Active(pagePrev, pages > 1); Active(pageNext, pages > 1); Active(pageLabel, pages > 1);
            if (pages > 1) pageLabel.text = (page + 1) + " / " + pages;
            Lang.Show(storeTitle, Lang.F(Showing == Mode.Herd ? "window.feed" : "window.holds", count, Capacity));
            for (int i = 0; i < slots.Length; i++)
            {
                int index = page * slots.Length + i;
                bool open = index < Capacity;
                Active(slots[i], open);
                if (!open) continue;
                if (Tools) { ToolStack stack = index < box.tools.Count ? box.tools[index].ToStack() : null; Slot(slots[i], stack != null ? icons.Tool(stack) : null, stack != null ? icons.Badge(stack) : null, stack != null && stack.Pouch ? stack.amount.ToString() : "", true); }
                else { string key = index < box.keys.Count ? box.keys[index] : null; Slot(slots[i], key != null ? icons.Material(key) : null, null, key != null ? box.counts[index].ToString() : "", true); }
            }
        }
        void ShowBag()
        {
            bagKeys.Clear(); bagTools.Clear();
            PlayerBag bag = player ? player.Bag : null;
            PlayerToolbelt belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            Lang.Show(bagTitle, Lang.T("window.your_bag"));
            if (Showing == Mode.Store && Tools && belt)
            {
                for (int i = 0; i < belt.items.Length; i++) if (belt.items[i] != null) bagTools.Add((i, false));
                for (int i = 0; i < belt.BackpackSlots; i++) if (belt.BackpackAt(i) != null) bagTools.Add((i, true));
            }
            else if (bag) foreach (string key in bag.Kinds) bagKeys.Add(key);
            for (int i = 0; i < bagSlots.Length; i++)
            {
                if (bagTools.Count > 0 || Showing == Mode.Store && Tools)
                {
                    ToolStack stack = i < bagTools.Count ? (bagTools[i].stored ? belt.BackpackAt(bagTools[i].slot) : belt.StackAt(bagTools[i].slot)) : null;
                    Slot(bagSlots[i], stack != null ? icons.Tool(stack) : null, stack != null ? icons.Badge(stack) : null, stack != null && stack.Pouch ? stack.amount.ToString() : "",
                        stack == null || Goods.TakesTool(Piece.Use.keeps, stack));
                    continue;
                }
                string key = i < bagKeys.Count ? bagKeys[i] : null;
                bool fits = key == null || Fits(key);
                string label = key == null ? "" : Showing == Mode.Sell && fits ? Lang.F("wallet.price", Sale(key)) : bag.Count(key).ToString();
                Slot(bagSlots[i], key != null ? icons.Material(key) : null, null, label, fits);
            }
        }
        bool Fits(string key) => Showing switch
        {
            Mode.Store => Piece.Accepts(key),
            Mode.Herd => Goods.IsFeed(key),
            Mode.Sell => Goods.Takes(Piece.Use.sells, key) && Goods.Price(key) > 0,
            Mode.Dismantle => Items.IsFurniture(key, out _),
            _ => false,
        };
        int Sale(string key) => Mathf.Max(1, Mathf.RoundToInt(Goods.Price(key) * Piece.Use.rate));
        void Slot(RectTransform slot, Sprite picture, Sprite badge, string count, bool bright)
        {
            if (!slot) return;
            ItemIcons.Show(slot.Find("Icon"), picture, badge);
            var image = slot.GetComponent<Image>();
            if (image) { image.sprite = bright ? slotSprite : slotDim ? slotDim : slotSprite; image.color = bright ? Color.white : new Color(1f, 1f, 1f, .55f); }
            var label = slot.Find("Item")?.GetComponent<Text>();
            if (label) label.text = count;
            var picture2 = slot.Find("Icon/Picture")?.GetComponent<Image>();
            if (picture2) picture2.color = bright ? Color.white : new Color(1f, 1f, 1f, .4f);
        }
        Work ChosenWork => Chosen >= 0 && Chosen < Piece.Use.works.Length ? Workshop.Find(Piece.Use.works[Chosen]) : null;
        Stock Stock => Stock.Round(player ? player.Bag : null, Piece.transform.position);
        void ShowStation()
        {
            string[] works = Piece.Use.works;
            Stock stock = Stock;
            for (int i = 0; i < cards.Length; i++)
            {
                bool shown = i < works.Length;
                Active(cards[i], shown);
                if (!shown) continue;
                Work work = Workshop.Find(works[i]);
                var icon = cards[i].Find("Icon")?.GetComponent<Image>();
                if (icon) icon.sprite = Picture(work.output);
                Lang.Show(cards[i].Find("Title")?.GetComponent<Text>(), work.Name);
                Lang.Show(cards[i].Find("Needs")?.GetComponent<Text>(), Needs(work));
                var face = cards[i].GetComponent<Image>();
                if (face) { face.sprite = i == Chosen ? cardChosen : cardSprite; face.color = stock.Has(work.needs) ? Color.white : new Color(1f, 1f, 1f, .7f); }
            }
            Work chosen = ChosenWork;
            if (chosen == null) return;
            pickIcon.sprite = Picture(chosen.output);
            Lang.Show(pickName, chosen.Name + (chosen.amount * Piece.Use.batch > 1 ? "  ×" + chosen.amount * Piece.Use.batch : ""));
            string time = Minutes(chosen.minutes / Piece.Use.speed);
            if (chosen.fuel > 0) time += "   ·   " + Lang.F("window.fuel_needed", chosen.fuel);
            if (Piece.Use.daylight) time += "   ·   " + Lang.T("window.daylight");
            Lang.Show(pickTime, time);
            for (int i = 0; i < needIcons.Length; i++)
            {
                bool shown = i < chosen.needs.Length;
                Active(needIcons[i], shown); Active(needTexts[i], shown);
                if (!shown) continue;
                Ingredient need = chosen.needs[i];
                needIcons[i].sprite = Picture(need.ids[0]);
                int have = stock.Have(need);
                needTexts[i].text = "<color=#" + (have >= need.count ? "3F7A3A" : "B0513E") + ">" + have + "/" + need.count + "</color>  " + NeedName(need);
                Lang.Show(needTexts[i], needTexts[i].text);
            }
            Work job = Piece.Job;
            if (job != null)
            {
                float done = Mathf.Clamp01(Piece.state.progress / Mathf.Max(1f, job.minutes));
                jobFill.fillAmount = done;
                string state = Piece.state.progress <= 0f && job.fuel > 0 ? Lang.T("window.needs_fuel") : Piece.Use.daylight && FurnitureInstance.Night ? Lang.T("window.waits_for_day")
                    : Piece.state.trayCount > 0 && Piece.state.tray != job.output && job.special == WorkSpecial.None ? Lang.T("work.collect_first") : Lang.F("window.working", Mathf.RoundToInt(done * 100f));
                Lang.Show(jobText, Lang.F("window.job", job.Name, Piece.state.queued) + "   ·   " + state);
            }
            else { jobFill.fillAmount = 0f; Lang.Show(jobText, Lang.T("window.idle")); }
        }
        void ShowTray()
        {
            FurnitureState s = Piece.state;
            bool herd = Showing == Mode.Herd;
            int count = herd ? s.stock : s.trayCount;
            string key = herd ? Piece.Use.produce : s.tray;
            trayIcon.enabled = count > 0 || herd;
            if (trayIcon.enabled) trayIcon.sprite = Picture(key);
            string text = count > 0 ? Piece.TrayName(key) + "  ×" + count + (s.trayAlsoCount > 0 && !herd ? "  +  " + Items.Name(s.trayAlso, null) + " ×" + s.trayAlsoCount : "")
                : herd ? Lang.F("window.herd", Lang.T("herd." + Piece.Use.herd.ToString().ToLowerInvariant()), Minutes(Piece.Use.days * 1440f - s.timer)) : Lang.T("window.nothing_made");
            Lang.Show(trayText, text);
            Active(collect, count > 0);
        }
        void ShowFuel()
        {
            fuelIcon.sprite = icons ? icons.For("Wood") : null;
            Lang.Show(fuelText, Lang.F("window.fuel", Piece.state.fuel, 20));
        }
        void ShowSavings()
        {
            HomesteadState home = FurnitureWorld.Active ? FurnitureWorld.Active.home : null;
            PlayerWallet wallet = player ? player.GetComponent<PlayerWallet>() : null;
            Lang.Show(savingsText, Lang.F("window.savings", home != null ? home.savings : 0, wallet ? wallet.Coins : 0));
        }
        void ShowRead()
        {
            FurnitureUse use = Piece.Use;
            HomesteadState home = FurnitureWorld.Active ? FurnitureWorld.Active.home : null;
            string text;
            bool gift = false;
            if (use.special == Special.Mail)
            {
                if (home != null && home.letter >= 0) { text = Lang.T("mail.letter." + home.letter) + "\n\n" + Lang.F("mail.enclosed", Homestead.GiftName(home)); gift = true; }
                else text = Lang.T("mail.empty");
            }
            else if (use.reads == ReadKind.Letters)
            {
                int read = home != null ? home.lettersRead : 0;
                text = read == 0 ? Lang.T("read.no_letters") : Lang.T("mail.letter." + readIndex % Mathf.Min(read, Homestead.Letters));
            }
            else if (use.reads == ReadKind.Stories) text = Lang.T("story." + readIndex % Homestead.Stories);
            else text = Lang.T("tip." + readIndex % Homestead.Tips);
            Lang.Show(readText, text);
            Active(take, gift);
            Active(next, !gift && use.special != Special.Mail);
        }
        // The field is filled and focused once, when the window opens; keys go to it until it closes.
        void BeginName()
        {
            if (!nameField) return;
            nameField.text = Piece.state.label ?? "";
            nameField.ActivateInputField();
            VillageKeys.Listening = true;
        }
        void ShowNote(string text)
        {
            if (text != null) { note = text; noteUntil = Time.unscaledTime + 3f; }
            string hint = Showing switch
            {
                Mode.Store => Lang.T(Tools ? "window.store_tools_hint" : "window.store_hint"),
                Mode.Station => Lang.T("window.station_hint"),
                Mode.Herd => Lang.T("window.herd_hint"),
                Mode.Sell => Lang.T("window.sell_click"),
                Mode.Dismantle => Lang.T("window.dismantle_click"),
                Mode.Name => Lang.T("window.name_hint"),
                _ => "",
            };
            Lang.Show(detail, note != null && Time.unscaledTime < noteUntil ? note : hint);
        }
        Sprite Picture(string key)
        {
            if (!icons || string.IsNullOrEmpty(key)) return null;
            if (Workshop.IsFertiliser(key, out FertiliserMix mix)) return icons.For("Fertiliser" + mix);
            if (key == "seeds" || key.StartsWith("seeds.")) return icons.For("Seeds");
            if (key == "crop.*") return icons.For("Seeds");
            if (key == "fish.*") return icons.Material(Items.Catch("carp", 1));
            if (Items.Crops && Items.Crops.Has(key)) return icons.Material(Items.Crop(key, 1));
            return icons.Material(key);
        }
        public static string NeedName(Ingredient need)
        {
            string first = need.ids[0];
            if (first == "fish.*") return Lang.T("need.any_fish");
            if (first == "crop.*") return Lang.T("need.any_crop");
            return Workshop.ListName(need.ids) ?? (need.ids.Length > 1 ? Lang.F("need.any_of", Thing(first)) : Thing(first));
        }
        /// <summary>A thing's name by the id a recipe asks for: a crop by its id, anything else by its key.</summary>
        public static string Thing(string id) => Items.Crops && Items.Crops.Has(id) ? Items.CropName(id, Items.Crops) : Items.Name(id, Items.Crops);
        static string Needs(Work work)
        {
            var parts = new List<string>();
            foreach (Ingredient need in work.needs) parts.Add(need.count + " " + NeedName(need));
            return string.Join(" + ", parts);
        }
        static string Minutes(float minutes)
        {
            minutes = Mathf.Max(0f, minutes);
            return minutes >= 1440f ? Lang.F("time.days", (minutes / 1440f).ToString("0.#")) : minutes >= 60f ? Lang.F("time.hours", (minutes / 60f).ToString("0.#")) : Lang.F("time.minutes", Mathf.CeilToInt(minutes));
        }

        // ---- Clicks.
        void Update()
        {
            if (!IsOpen) return;
            if (!Piece || !player) { SetOpen(false); return; }
            if ((player.transform.position - Piece.transform.position).sqrMagnitude > 7f * 7f) { SetOpen(false); return; }
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            bool click = mouse.leftButton.wasPressedThisFrame;
            bool Over(RectTransform rect) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);
            if (Time.frameCount % 10 == 0) Refresh();
            if (!click) return;
            if (Over(closeButton)) { SetOpen(false); return; }
            switch (Showing)
            {
                case Mode.Store: case Mode.Herd: ClickStore(Over); break;
                case Mode.Station: ClickStation(Over); break;
                case Mode.Sell: case Mode.Dismantle: ClickBag(Over); break;
                case Mode.Savings: ClickSavings(Over); break;
                case Mode.Read: ClickRead(Over); break;
                case Mode.Name: if (Over(saveName)) SaveName(); break;
            }
        }
        void ClickStore(System.Func<RectTransform, bool> over)
        {
            PlayerBag bag = player.Bag;
            PlayerToolbelt belt = player.GetComponent<PlayerToolbelt>();
            if (over(pagePrev)) { page--; Refresh(); return; }
            if (over(pageNext)) { page++; Refresh(); return; }
            if (Showing == Mode.Herd && over(collect)) { Piece.Collect(player); Refresh(); return; }
            if (over(putAll))
            {
                int moved = 0;
                if (Showing == Mode.Herd) moved = Piece.AddFeed(bag);
                else if (Tools) { for (int i = bagTools.Count - 1; i >= 0; i--) if (Piece.PutTool(belt, bagTools[i].slot, bagTools[i].stored)) moved++; }
                else foreach (string key in new List<string>(bag.Kinds)) moved += Piece.Put(bag, key);
                Moved(moved > 0, moved > 0 ? Lang.F("window.put", moved) : Lang.T("window.nothing_fits"));
                return;
            }
            if (over(takeAll))
            {
                int moved = 0;
                if (Tools) { for (int i = Box.tools.Count - 1; i >= 0; i--) if (Piece.TakeTool(belt, i)) moved++; }
                else foreach (string key in new List<string>(Box.keys)) moved += Piece.TakeOut(bag, key);
                Moved(moved > 0, moved > 0 ? Lang.F("window.took", moved) : Lang.T("bag.full"));
                return;
            }
            for (int i = 0; i < slots.Length; i++)
            {
                if (!over(slots[i])) continue;
                int index = page * slots.Length + i;
                bool ok = Tools ? Piece.TakeTool(belt, index) : index < Box.keys.Count && Piece.TakeOut(bag, Box.keys[index]) > 0;
                Moved(ok, ok ? null : Lang.T("bag.full"));
                return;
            }
            for (int i = 0; i < bagSlots.Length; i++)
            {
                if (!over(bagSlots[i])) continue;
                bool ok;
                if (Tools) ok = i < bagTools.Count && Piece.PutTool(belt, bagTools[i].slot, bagTools[i].stored);
                else if (Showing == Mode.Herd) ok = i < bagKeys.Count && Goods.IsFeed(bagKeys[i]) && Piece.state.box.Add(bagKeys[i], bag.Count(bagKeys[i]), 4) is int n && n > 0 && bag.Take(bagKeys[i], n);
                else ok = i < bagKeys.Count && Piece.Put(bag, bagKeys[i]) > 0;
                Moved(ok, ok ? null : i < bagKeys.Count || i < bagTools.Count ? Lang.T(Showing == Mode.Herd ? "window.not_feed" : "window.not_kept") : null);
                return;
            }
        }
        void Moved(bool ok, string message)
        {
            VillageSounds.Play(ok ? Sfx.PutIn : Sfx.Bump, ok ? .6f : .3f, ok ? Random.Range(.95f, 1.1f) : 1f);
            if (message != null) ShowNote(message);
            Refresh();
        }
        void ClickStation(System.Func<RectTransform, bool> over)
        {
            for (int i = 0; i < cards.Length && i < Piece.Use.works.Length; i++)
                if (over(cards[i])) { Chosen = i; VillageSounds.Play(Sfx.Click, .4f); Refresh(); return; }
            if (over(makeOne) || over(makeFive))
            {
                int times = over(makeFive) ? 5 : 1;
                string refused = Piece.StartWork(ChosenWork, times, Stock);
                if (refused == null && times == 5) refused = null;
                VillageSounds.Play(refused == null ? Sfx.PutIn : Sfx.Bump, refused == null ? .7f : .3f);
                if (refused == null && Piece.Use.fuel == FuelKind.Wood) VillageSounds.PlayAt(Sfx.Ignite, Piece.transform.position, .4f);
                ShowNote(refused ?? Lang.F("window.started", ChosenWork.Name, times));
                Refresh();
                return;
            }
            if (over(collect)) { int n = Piece.CollectTray(player); ShowNote(n > 0 ? Lang.F("use.collected", Piece.TrayName(Piece.state.tray ?? ""), n) : Lang.T("bag.full")); Refresh(); return; }
            if (over(addFuel))
            {
                int added = Piece.AddFuel(player.Bag);
                VillageSounds.Play(added > 0 ? Sfx.Logs : Sfx.Bump, added > 0 ? .6f : .3f);
                ShowNote(added > 0 ? Lang.F("window.fuel_added", added) : Lang.T("window.no_wood"));
                Refresh();
            }
        }
        void ClickBag(System.Func<RectTransform, bool> over)
        {
            for (int i = 0; i < bagSlots.Length && i < bagKeys.Count; i++)
            {
                if (!over(bagSlots[i])) continue;
                string key = bagKeys[i];
                if (!Fits(key)) { ShowNote(Lang.T(Showing == Mode.Sell ? "window.not_bought" : "window.not_furniture")); VillageSounds.Play(Sfx.Bump, .3f); return; }
                if (Showing == Mode.Sell) Sell(key); else Dismantle(key);
                Refresh();
                return;
            }
        }
        /// <summary>Sells a whole stack from the bag at this stall. The coins it fetched.</summary>
        public int Sell(string key)
        {
            if (!player || !Piece || !Goods.Takes(Piece.Use.sells, key) || player.Bag.Count(key) <= 0) return 0;
            int count = player.Bag.Count(key), coins = Sale(key) * count;
            player.Bag.Take(key, count);
            player.GetComponent<PlayerWallet>()?.Earn(coins);
            VillageSounds.Play(Sfx.Coins, .8f);
            ShowNote(Lang.F("window.sold", Items.Label(key, Items.Crops), count, coins));
            return coins;
        }
        /// <summary>Takes one piece of furniture from the bag apart: half of each thing it took comes back.</summary>
        public bool Dismantle(string key)
        {
            if (!player || !Items.IsFurniture(key, out string piece) || !player.Bag.Take(key, 1)) return false;
            FurnitureDefinition definition = Furnishings.Find(piece);
            var back = new List<string>();
            foreach (Ingredient need in definition.needs)
            {
                int n = Mathf.Max(1, need.count / 2);
                player.Bag.Add(need.ids[0], n);
                back.Add(Thing(need.ids[0]) + " ×" + n);
            }
            VillageSounds.Play(Sfx.Hammer, .8f);
            ShowNote(Lang.F("window.dismantled", Furnishings.Name(piece), string.Join(", ", back)));
            return true;
        }
        /// <summary>Moves coins between the purse and the lockboxes' savings: in when positive, out when negative.</summary>
        public int Save(int amount)
        {
            HomesteadState home = FurnitureWorld.Active ? FurnitureWorld.Active.home : null;
            PlayerWallet wallet = player ? player.GetComponent<PlayerWallet>() : null;
            if (home == null || !wallet) return 0;
            amount = amount > 0 ? Mathf.Min(amount, wallet.Coins) : -Mathf.Min(-amount, home.savings);
            if (amount > 0 && wallet.Spend(amount)) home.savings += amount;
            else if (amount < 0) { home.savings += amount; wallet.Earn(-amount); }
            else amount = 0;
            VillageSounds.Play(amount != 0 ? Sfx.Coins : Sfx.Bump, amount != 0 ? .7f : .3f);
            return amount;
        }
        void ClickSavings(System.Func<RectTransform, bool> over)
        {
            if (over(deposit10)) Save(10);
            else if (over(depositAll)) Save(int.MaxValue);
            else if (over(withdraw10)) Save(-10);
            else if (over(withdrawAll)) Save(-int.MaxValue);
            else return;
            Refresh();
        }
        void ClickRead(System.Func<RectTransform, bool> over)
        {
            if (over(next)) { readIndex++; Piece.state.read = readIndex; VillageSounds.Play(Sfx.Page, .6f); Refresh(); return; }
            if (over(take))
            {
                bool ok = Homestead.OpenLetter(player);
                VillageSounds.Play(ok ? Sfx.PutIn : Sfx.Bump, ok ? .7f : .3f);
                ShowNote(ok ? Lang.T("mail.taken") : Lang.T("bag.full"));
                Refresh();
            }
        }
        void SaveName()
        {
            if (!nameField) return;
            string label = nameField.text.Trim();
            Piece.state.label = label.Length > 24 ? label.Substring(0, 24) : label;
            VillageSounds.Play(Sfx.Write, .6f);
            VillageKeys.Listening = false;
            FurnitureInstance.Say(player, Lang.F("use.renamed", Piece.state.label));
            SetOpen(false);
        }
    }
}
