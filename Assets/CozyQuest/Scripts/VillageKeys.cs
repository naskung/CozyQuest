using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    /// <summary>Everything a key can be set for in Settings. The number keys (quick slots), the arrow keys (a second
    /// way to walk), I (a second way to open the bag) and Esc (close) are fixed.</summary>
    public enum Control { Forward, Back, Left, Right, Run, Jump, Home, Use, Tool, Drop, EmptyHands, Bag, Wardrobe, Rows, Pattern }

    /// <summary>The keyboard layout: defaults, the player's own choices (kept in PlayerPrefs), and a Changed event so
    /// every InputAction built from it follows a new choice at once.</summary>
    public static class VillageKeys
    {
        static readonly Dictionary<Control, string> defaults = new Dictionary<Control, string>
        {
            { Control.Forward, "<Keyboard>/w" }, { Control.Back, "<Keyboard>/s" }, { Control.Left, "<Keyboard>/a" }, { Control.Right, "<Keyboard>/d" },
            { Control.Run, "<Keyboard>/leftShift" }, { Control.Jump, "<Keyboard>/space" }, { Control.Home, "<Keyboard>/r" },
            { Control.Use, "<Keyboard>/e" }, { Control.Tool, "<Keyboard>/f" }, { Control.Drop, "<Keyboard>/g" }, { Control.EmptyHands, "<Keyboard>/x" },
            { Control.Bag, "<Keyboard>/tab" }, { Control.Wardrobe, "<Keyboard>/c" }, { Control.Rows, "<Keyboard>/t" }, { Control.Pattern, "<Keyboard>/q" },
        };
        static readonly Dictionary<Control, string> chosen = new Dictionary<Control, string>();
        static bool saving = true;
        public static readonly Control[] All = (Control[])Enum.GetValues(typeof(Control));
        public static event Action Changed;
        /// <summary>True while Settings waits for a key to set, so that key press does nothing else.</summary>
        public static bool Listening { get; set; }

        // Each Play session starts from what the player saved, even with domain reload turned off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Load()
        {
            chosen.Clear(); saving = true; Listening = false; Changed = null;
            foreach (Control control in All)
            {
                string saved = PlayerPrefs.GetString(PrefKey(control), "");
                chosen[control] = string.IsNullOrEmpty(saved) ? defaults[control] : saved;
            }
        }
        static string PrefKey(Control control) => "CozyQuest.Key." + control;
        public static string Path(Control control)
        {
            if (chosen.Count == 0) Load();
            return chosen.TryGetValue(control, out string path) ? path : defaults[control];
        }
        public static string Default(Control control) => defaults[control];
        /// <summary>The key as a person would write it: W, Left Shift, Space, Tab.</summary>
        public static string Label(Control control) => Readable(Path(control));
        public static string Readable(string path) => InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        public static string Title(Control control) => control switch
        {
            Control.Forward => "Move forward", Control.Back => "Move back", Control.Left => "Move left", Control.Right => "Move right",
            Control.Run => "Run", Control.Jump => "Jump", Control.Home => "Return home",
            Control.Use => "Talk, open, pick up", Control.Tool => "Use the tool", Control.Drop => "Drop what's in hand",
            Control.EmptyHands => "Put the tool away", Control.Bag => "Open the bag", Control.Wardrobe => "Wardrobe", Control.Rows => "Tidy rows on or off", _ => "Next farming pattern",
        };

        /// <summary>Writes the chosen keys into a message: {Use} becomes E (or whatever Use is set to), and so on.
        /// Older text that says "Press E" follows the Use key too.</summary>
        public static string Say(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (text.Contains("{"))
                foreach (Control control in All) text = text.Replace("{" + control + "}", Label(control));
            return text.Replace("Press E ", "Press " + Label(Control.Use) + " ");
        }
        /// <summary>Sets a control to a key. A key another control already had is swapped onto that control, so no
        /// key ever does two things. Returns what happened, for the settings window to say.</summary>
        public static string Bind(Control control, string path)
        {
            string previous = Path(control);
            if (previous == path) return Title(control) + " stays on " + Readable(path) + ".";
            string note = Title(control) + " is now " + Readable(path) + ".";
            foreach (Control other in All)
                if (other != control && Path(other) == path)
                {
                    chosen[other] = previous; Save(other);
                    note = Title(control) + " is now " + Readable(path) + "; " + Title(other).ToLowerInvariant() + " moved to " + Readable(previous) + ".";
                }
            chosen[control] = path; Save(control);
            Changed?.Invoke();
            return note;
        }
        public static void ResetAll()
        {
            foreach (Control control in All) { chosen[control] = defaults[control]; Save(control); }
            Changed?.Invoke();
        }
        /// <summary>Back to the default keys for this session only, leaving what the player saved alone. For play checks.</summary>
        public static void UseDefaultsForNow()
        {
            saving = false;
            foreach (Control control in All) chosen[control] = defaults[control];
            Changed?.Invoke();
        }
        static void Save(Control control)
        {
            if (!saving) return;
            if (chosen[control] == defaults[control]) PlayerPrefs.DeleteKey(PrefKey(control));
            else PlayerPrefs.SetString(PrefKey(control), chosen[control]);
            PlayerPrefs.Save();
        }

        /// <summary>A button action on a control's key that follows it when the key is changed.</summary>
        public static InputAction Button(string name, Control control, params string[] alsoFixed)
        {
            var action = new InputAction(name, InputActionType.Button, Path(control));
            foreach (string path in alsoFixed) action.AddBinding(path);
            Follow(action, 0, control);
            return action;
        }
        /// <summary>Keeps one binding of an action on a control's key.</summary>
        public static void Follow(InputAction action, int binding, Control control)
        {
            void Apply()
            {
                try { action.ApplyBindingOverride(binding, Path(control)); }
                catch (ObjectDisposedException) { Changed -= Apply; }
            }
            Changed += Apply;
        }
    }

    /// <summary>A window over the game: the bag, the wardrobe, settings, help. Only one is open at a time.</summary>
    public interface IVillageWindow
    {
        bool IsOpen { get; }
        void SetOpen(bool open);
    }
    public static class VillageWindows
    {
        static readonly List<IVillageWindow> all = new List<IVillageWindow>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => all.Clear();
        public static void Register(IVillageWindow window) { if (!all.Contains(window)) all.Add(window); }
        public static void Unregister(IVillageWindow window) => all.Remove(window);
        /// <summary>Closes every other window before this one opens.</summary>
        public static void Opening(IVillageWindow window)
        {
            foreach (IVillageWindow other in all.ToArray())
                if (other != window && other.IsOpen) other.SetOpen(false);
        }
        public static bool AnyOpen { get { foreach (IVillageWindow window in all) if (window.IsOpen) return true; return false; } }
    }
}
