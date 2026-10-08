using System.IO;
using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // Turns the game bridge (GameBridge, for the MCP server in Tools/cozyquest_mcp.py) on or off for Play in the editor.
    // While it is on, the game keeps running when Unity is not the window in front, so an assistant can play it.
    public static class GameBridgeMenu
    {
        const string Item = "CozyQuest/Game bridge for AI (MCP)";
        [MenuItem(Item)]
        static void Toggle()
        {
            string off = GameBridge.OffInEditor;
            if (File.Exists(off)) File.Delete(off);
            else { Directory.CreateDirectory(Path.GetDirectoryName(off)); File.WriteAllText(off, "The game bridge is off for Play in the editor.\n"); }
            Debug.Log("CozyQuest: the game bridge for AI is " + (File.Exists(off) ? "off" : "on") + " from the next Play.");
        }
        [MenuItem(Item, true)]
        static bool Check()
        {
            Menu.SetChecked(Item, !File.Exists(GameBridge.OffInEditor));
            return true;
        }
    }
}
