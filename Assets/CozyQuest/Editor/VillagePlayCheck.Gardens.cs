using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The vale's gardens grow and their keepers work them (2026-10-08, FolkGarden): every bed at its own stage, one picked each
    // morning by its keeper into a basket, carried to a stall and laid on its counter, sown again once it is sold; the same
    // whether the morning is lived through or slept past; the gardens kept from the hoe. Library/CozyQuestGardenCheck.request.
    public sealed partial class VillageCheckRunner
    {
        IEnumerator GardenChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            VillageClock clock = VillageClock.Active;
            TownLife life = TownLife.Active;
            var gardens = new List<FolkGarden>(Object.FindObjectsByType<FolkGarden>(FindObjectsSortMode.None));
            gardens.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var keepers = new Dictionary<FolkGarden, Townsfolk>();
            foreach (Townsfolk f in Townsfolk.All) if (f.garden) keepers[f.garden] = f;
            bool whole = gardens.Count == 3;
            foreach (FolkGarden g in gardens)
                whole &= keepers.ContainsKey(g) && keepers[g].basket && g.market && g.catalog && g.beds.Length >= 3 && g.pickedBy < g.deliveredBy && g.deliveredBy < g.sownBy;
            Check(whole, "Three gardens kept by their villagers, each with its beds, a basket and a stall's counter to sell at ("
                + string.Join(", ", gardens.ConvertAll(g => g.name + ": " + (keepers.ContainsKey(g) ? keepers[g].id : "no one") + ", " + g.beds.Length + " beds")) + ")");
            if (!whole || !clock || !life) yield break;

            int savedDay = clock.Day, savedYear = clock.Year; Season savedSeason = clock.Season; float savedMinutes = clock.TimeOfDay;
            IEnumerator At(float hour) { clock.Set(savedDay, savedSeason, savedYear, hour * 60f); yield return null; yield return null; }
            yield return At(12f);
            // Midday: every bed growing something of its season, at its own stage, today's sown again.
            var crops = new List<string>(); int stages = 0; bool sown = true;
            foreach (FolkGarden g in gardens)
            {
                var seen = new HashSet<int>();
                for (int b = 0; b < g.beds.Length; b++)
                {
                    int cycle = Mathf.FloorToInt((clock.DayNumber + g.beds[b].offset) / (float)g.Cycle);
                    CropType crop = g.CropOf(b, cycle);
                    if (crop == null) { crops.Add(g.name + " bed " + b + ": NOTHING"); continue; }
                    if (!crops.Contains(crop.id)) crops.Add(crop.id);
                    seen.Add((clock.DayNumber + g.beds[b].offset) % g.Cycle);
                }
                stages += seen.Count;
                sown &= g.SownToday == g.beds[g.DueBed].tiles || g.sownBy > 12f;
            }
            Check(!crops.Exists(c => c.Contains("NOTHING")) && stages == 15 && sown,
                "At noon in spring every bed grows something of its own (" + string.Join(", ", crops) + "), each bed a day on from the next (" + stages + " stages over the three), today's sown again");
            // Slept past: by half past one the day's bed is picked, its pick on the stall and (but the far bank's, sown after
            // dinner) sown again; by seven at night sold.
            yield return At(13.5f);
            bool picked = true, laid = true, again = true;
            foreach (FolkGarden g in gardens)
            {
                int tiles = g.beds[g.DueBed].tiles;
                picked &= g.PickedToday == tiles; laid &= g.OnCounter > 0; again &= g.SownToday == tiles || g.sownBy > 13.5f;
            }
            yield return At(19f);
            bool gone = gardens.TrueForAll(g => g.OnCounter == 0);
            Check(picked && laid && again && gone, "Slept past, the day is as if it were lived: by half past one the day's bed picked, its pick on the stall and the bed sown again; sold by seven at night");
            int dueToday = gardens[0].DueBed;
            clock.Set(savedDay + 1 > VillageClock.DaysPerSeason ? 1 : savedDay + 1, savedSeason, savedYear, 12f * 60f);
            yield return null;
            Check(gardens[0].DueBed != dueToday, "The next day another bed is picked (" + gardens[0].name + ": bed " + dueToday + ", then " + gardens[0].DueBed + ")");

            // A morning lived through, eight times as fast: each keeper walks to their garden, picks the day's bed plant by plant
            // into the basket, carries it to the stall and lays it out, comes back and sows the bed, never off open ground.
            yield return At(5.4f);
            var picks = new Dictionary<FolkGarden, int>(); var sows = new Dictionary<FolkGarden, int>(); var carried = new Dictionary<FolkGarden, int>();
            var sold = new Dictionary<FolkGarden, float>(); var off = new Dictionary<FolkGarden, int>(); var grazed = new Dictionary<FolkGarden, int>();
            var where = new Dictionary<FolkGarden, List<string>>();
            foreach (FolkGarden g in gardens) { picks[g] = sows[g] = carried[g] = off[g] = grazed[g] = 0; sold[g] = -1f; where[g] = new List<string>(); }
            var lastPicked = new Dictionary<FolkGarden, int>(); var lastSown = new Dictionary<FolkGarden, int>();
            foreach (FolkGarden g in gardens) { lastPicked[g] = g.PickedToday; lastSown[g] = g.SownToday; }
            var seats = new List<Vector3>();
            foreach (TownSpot spot in life.spots) if (spot.name.StartsWith("bench ")) seats.Add(spot.at);
            float scale = Time.timeScale;
            Time.timeScale = 8f;
            var shots = new List<string>();
            while (clock.Hour < 15.4f)
            {
                yield return null;
                float hour = clock.Hour;
                foreach (FolkGarden g in gardens)
                {
                    Townsfolk k = keepers[g];
                    int p = g.PickedToday, s = g.SownToday;
                    if (p > lastPicked[g] && hour < g.pickedBy) picks[g] += p - lastPicked[g];
                    if (s > lastSown[g] && hour < g.sownBy) sows[g] += s - lastSown[g];
                    lastPicked[g] = p; lastSown[g] = s;
                    if (k.Carrying) carried[g] = Mathf.Max(carried[g], k.BasketLoad);
                    if (sold[g] < 0f && g.OnCounter > 0) sold[g] = hour;
                    // On the people's ground the whole way: a cell no one stands in is water or within a body's room of something
                    // solid; brushing the edge of such a cell (open ground a step to one side, nothing touched) is told apart
                    // from standing in water or in something.
                    // (A bench is sat on, stepped onto and got up from, as everyone does: TownLife.Straight leaves what is stood up
                    // from or sat down on out for a metre.)
                    Vector3 at = k.transform.position;
                    bool seated = seats.Exists(seat => new Vector2(seat.x - at.x, seat.z - at.z).sqrMagnitude < 1.4f * 1.4f);
                    if (!k.Indoors && !seated && !life.Walkable(at))
                    {
                        bool beside = false;
                        foreach (Vector3 d in new[]{ Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) beside |= life.Walkable(at + d * .2f);
                        bool edge = beside && Solidity.Room(at, .12f, 1.5f);
                        if (edge) grazed[g]++; else off[g]++;
                        string note = at.ToString("F2") + (edge ? " edge" : " IN") + " at " + hour.ToString("0.00") + " (" + k.Doing + ")";
                        if (!edge && where[g].FindAll(w => w.Contains(" IN ")).Count < 3) where[g].Insert(0, note);
                        else if (where[g].Count < 3) where[g].Add(note);
                    }
                }
            }
            Time.timeScale = scale;
            // One line for the three, so a fault in one keeper's morning shows the others' too.
            bool lived = true; var told = new List<string>();
            foreach (FolkGarden g in gardens)
            {
                int tiles = g.beds[g.DueBed].tiles;
                lived &= picks[g] == tiles && carried[g] == tiles && sold[g] > 0f && sold[g] < g.deliveredBy && sows[g] == tiles && off[g] == 0;
                told.Add(keepers[g].Name + " picks " + picks[g] + " of " + tiles + " in " + g.name + " themselves, carries " + carried[g] + " in the basket, lays them on the stall at "
                    + (sold[g] < 0f ? "no time" : sold[g].ToString("0.00")) + " (before " + g.deliveredBy.ToString("0.00") + "), sows " + sows[g] + " of " + tiles
                    + " again themselves" + (off[g] > 0 ? "; OFF open ground " + off[g] + " frames" : ", never off open ground")
                    + (grazed[g] > 0 ? " (brushing a cell's edge " + grazed[g] + " frames)" : "") + (where[g].Count > 0 ? ": " + string.Join(", ", where[g]) : ""));
            }
            Check(lived, "A morning lived eight times as fast: " + string.Join("; ", told));
            // The hoe keeps out of them: they are the villagers'.
            MeadowFarming field = belt ? belt.field : null;
            bool refused = true; string why = "";
            foreach (FolkGarden g in gardens)
            {
                Vector3 inside = g.TileAt(g.DueBed, 0);
                Teleport(inside + Vector3.back * .9f + Vector3.up * .06f);
                yield return null;
                string reason = "no farm";
                bool no = field && !field.CanTill(player, inside, out reason, 4f, false);
                refused &= no; why += (why.Length > 0 ? "; " : "") + g.name + ": " + reason;
            }
            Check(refused, "The hoe is refused in the villagers' gardens (" + why + ")");
            clock.Set(savedDay, savedSeason, savedYear, savedMinutes);
            yield return null;
            player.ReturnHome();
        }
    }
}
