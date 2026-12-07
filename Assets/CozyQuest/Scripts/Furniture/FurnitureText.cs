using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a furnishing is for, in words, made from what it does (<see cref="FurnitureUses"/>): what it keeps
    /// or makes, what it burns, what it grows, what it does for things round it, and its comfort. Shown on the CRAFT
    /// card and at the top of its window, so the words never disagree with the piece.</summary>
    public static class FurnitureText
    {
        public static string About(string id)
        {
            FurnitureUse use = FurnitureUses.For(id);
            var lines = new List<string>();
            if (use.Store && use.herd == Herd.None)
            {
                lines.Add(Lang.F("about.store", Lang.T("keeps." + use.keeps.ToString().ToLowerInvariant()), use.slots));
                if (use.ships > 0f) lines.Add(use.ships > 1f ? Lang.F("about.ships_more", Mathf.RoundToInt((use.ships - 1f) * 100f)) : Lang.T("about.ships"));
                if (use.shared) lines.Add(Lang.T("about.shared"));
                if (use.carries) lines.Add(Lang.T("about.carries"));
            }
            if (use.Station)
            {
                // What each makes, and (for a station with a few recipes) what goes in for it.
                var names = new List<string>();
                foreach (string work in use.works)
                {
                    Work w = Workshop.Find(work);
                    if (w == null) continue;
                    if (use.works.Length > 3) { names.Add(w.Name); continue; }
                    var parts = new List<string>();
                    foreach (Ingredient need in w.needs) parts.Add(need.count + " " + FurnitureWindow.NeedName(need));
                    names.Add(w.Name + " (" + string.Join(" + ", parts) + ")");
                }
                lines.Add(Lang.F("about.makes", string.Join(", ", names)));
                if (use.fuel == FuelKind.Wood) lines.Add(Lang.T("about.burns"));
                if (use.batch > 1) lines.Add(Lang.F("about.batch", use.batch));
                if (use.speed > 1f) lines.Add(Lang.F("about.speed", Mathf.RoundToInt((use.speed - 1f) * 100f)));
                if (use.daylight) lines.Add(Lang.T("about.daylight"));
            }
            if (use.herd != Herd.None) lines.Add(Lang.F("about.herd", Lang.T("herd." + use.herd.ToString().ToLowerInvariant()), Output(use.produce), Days(use.days)));
            else if (use.Producer)
            {
                lines.Add(id == "orchard_ladder" ? Lang.F("about.ladder", use.amount) : Lang.F("about.produces", Output(use.produce), use.amount, Days(use.days), use.cap));
                if (id == "beehive") lines.Add(Lang.T("about.hive_flowers"));
            }
            if (use.Planter)
            {
                lines.Add(Lang.F("about.grows", Lang.T("grows." + use.grows.ToString().ToLowerInvariant()), use.spots.Length));
                if (use.anySeason) lines.Add(Lang.T("about.any_season"));
                if (use.dry < 1f) lines.Add(Lang.T("about.stays_wet"));
                if (use.growth > 1f) lines.Add(Lang.T("about.grows_fast"));
                if (use.extra > 0) lines.Add(Lang.F("about.extra", use.extra));
            }
            if (use.Bed) lines.Add(Lang.F("about.bed", use.restHours.ToString("0")));
            if (use.Seat)
            {
                lines.Add(Lang.T("about.seat"));
                if (use.readsSeated) lines.Add(Lang.T("about.seat_reads"));
                else if (use.comfort >= 3) lines.Add(Lang.T("about.seat_rests"));
            }
            if (use.light)
                lines.Add(use.lightFuel == FuelKind.None ? Lang.F("about.light_free", Mathf.RoundToInt(use.range))
                    : use.Station ? Lang.F("about.light_fire", Mathf.RoundToInt(use.range))
                    : use.nights == 1 ? Lang.F("about.light_one", Mathf.RoundToInt(use.range), Lang.T("fuel." + use.lightFuel.ToString().ToLowerInvariant()))
                    : Lang.F("about.light", Mathf.RoundToInt(use.range), Lang.T("fuel." + use.lightFuel.ToString().ToLowerInvariant()), use.nights));
            if (use.Water) lines.Add(Lang.F("about.water", use.fills, use.refillHours.ToString("0")));
            if (use.area != Area.None) lines.Add(Lang.F("about.area." + use.area.ToString().ToLowerInvariant(), Mathf.RoundToInt(use.radius)));
            if (use.special != Special.None && use.special != Special.Water) lines.Add(Lang.T("about.special." + use.special.ToString().ToLowerInvariant() + (use.special == Special.Mark && id == "wayfinding_post" ? "_way" : "")));
            if (use.special == Special.Bench) lines.Add(Lang.F("about.bench_tier", use.bench));
            if (use.special == Special.Path) lines.Add(Lang.F("about.path", Mathf.RoundToInt((use.pathSpeed - 1f) * 100f)));
            if (use.special == Special.Sell) lines.Add(Lang.F("about.sells", Lang.T("keeps." + use.sells.ToString().ToLowerInvariant()), Mathf.RoundToInt(use.rate * 100f)));
            if (use.special == Special.Table) lines.Add(Lang.F("about.table", Mathf.RoundToInt((use.rate - 1f) * 100f)));
            if (use.comfort > 0) lines.Add(Lang.F("about.comfort", use.comfort));
            return string.Join(" ", lines);
        }
        static string Output(string key) => Workshop.IsFertiliser(key, out FertiliserMix mix) ? Items.MixName(mix) : Items.Name(key, null);
        static string Days(float days) => days == 1f ? Lang.T("time.a_day") : Lang.F("time.days", days.ToString("0.#"));
    }
}
