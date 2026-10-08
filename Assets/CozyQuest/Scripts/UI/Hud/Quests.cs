using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>One thing the village would like done: its name, what to do, how far along, what it pays.</summary>
    public sealed class Quest
    {
        public string id, title, goal, progress, reward;
        public bool done;
        /// <summary>Its steps, each with whether it is done (the places to visit).</summary>
        public List<(string step, bool done)> steps = new List<(string, bool)>();
    }

    /// <summary>The quests there are now, gathered from the systems that set them: seeing the village's three places
    /// (VillageHud's landmarks), the market order (MarketOrders) and the quest board's creature (Homestead), once the
    /// board has been built. The tracker on the HUD shows those not done; the quest window (J) shows all of them.</summary>
    public static class Quests
    {
        public const string Explore = "explore", Market = "market", Bounty = "bounty";

        public static List<Quest> All(VillageHud hud)
        {
            var list = new List<Quest>();
            if (hud && hud.Visited != null && hud.landmarks != null && hud.landmarks.Length > 0)
            {
                var explore = new Quest { id = Explore, title = Lang.T("quest.explore"), goal = Lang.T("quest.explore_goal") };
                int seen = 0;
                for (int i = 0; i < hud.landmarks.Length && i < hud.Visited.Length; i++)
                {
                    explore.steps.Add((VillageHud.PlaceName(i), hud.Visited[i]));
                    if (hud.Visited[i]) seen++;
                }
                explore.progress = seen + "/" + hud.landmarks.Length;
                explore.done = seen >= hud.landmarks.Length;
                if (explore.done) explore.goal = Lang.T("hud.welcome");
                list.Add(explore);
            }
            MarketOrders market = MarketOrders.Active;
            if (market && !string.IsNullOrEmpty(market.RequiredItem))
            {
                int have = Mathf.Min(market.Delivered, market.Amount);
                list.Add(new Quest
                {
                    id = Market, title = Lang.T("quest.market"), goal = Lang.F("quest.market_goal", market.ItemName, market.Amount),
                    progress = have + "/" + market.Amount, reward = Lang.F("quest.coins", market.Reward),
                });
            }
            FurnitureWorld furniture = FurnitureWorld.Active;
            HomesteadState home = furniture ? furniture.home : null;
            if (home != null && !string.IsNullOrEmpty(home.bounty) && BoardBuilt(furniture))
            {
                bool carried = false;
                PlayerBag bag = hud && hud.player ? hud.player.GetComponent<PlayerBag>() : null;
                if (bag) foreach (string key in bag.Kinds) carried |= Items.Plain(key) == home.bounty;
                list.Add(new Quest
                {
                    id = Bounty, title = Lang.T("quest.bounty"), goal = Lang.F("quest.bounty_goal", Items.Name(home.bounty, Items.Crops)),
                    progress = carried ? "1/1" : "0/1", reward = Lang.F("quest.coins", home.bountyReward),
                });
            }
            return list;
        }
        static bool BoardBuilt(FurnitureWorld furniture)
        {
            foreach (FurnitureInstance piece in furniture.Placed) if (piece && piece.id == "quest_board") return true;
            return false;
        }
        /// <summary>A quest by id, or null.</summary>
        public static Quest Find(VillageHud hud, string id) => All(hud).Find(q => q.id == id);
    }
}
