# CozyQuest — Willowmere

## Play

1. Open CozyQuest in Unity 6.
2. In the Project panel, open **Assets → Scenes → SampleScene**.
3. Click the triangle **Play** button at the top of Unity.
4. Click inside the **Game** view so it receives the keyboard.
5. Walk with **WASD** or the **arrow keys**. Hold **either Shift key** while moving to run; release Shift to ease back to walking. Directions follow the screen/camera. Press **Space** to jump, and press it again in the air for a double jump.
6. Visit the cottage, kitchen garden, and old mine. The small checklist tracks your walk.
7. At the cottage door, press **E** to swing it open, then simply **walk in**. You stay exactly where you are; the roof and the two walls facing the camera fade away so you can see inside, and fade back when you walk out. Only that house changes.
8. In the kitchen garden, stand on a raised bed. A ripe bed says **Press E to pick**; a bare one says **Press E to sow**. Sown crops take about 20 seconds to grow — the prompt counts them up, and you can watch them go from sprouts to young leaves to a full plant, with the turnip, cabbage or beet swelling in at the end. What you pick goes into the satchel panel on the right.
9. Press **Tab** or **I** to open the satchel. The upper grid is your backpack; the lower **IN HAND** bar has ten slots, selected with **1** through **0**. Drag an icon to move it between cells, including from the lower bar into the backpack. Put a hoe or axe in the upper grid to stop holding it; drag it back to any lower slot to hold it again. Crops and logs use the same upper grid. Press **Tab**, **I**, or **Esc** to close it. Padlocked cells open with a bigger bag.
10. Press **C** for the wardrobe. Pick a slot on the left (hat, glasses and masks, shirt, trousers, shoes, gloves, bag), then a card on the right to put it on; the first card takes off a hat, gloves or face item. Glasses and a bandana can be worn together; the fox mask is worn on its own. A bigger bag opens more backpack slots: belt pouch 6, satchel 12, rucksack 18, traveller's pack 24. Drag the portrait to turn the wanderer round. Tools in the IN HAND bar that are not in your hand ride on your body: the hoe across your back, the axe in the back of your belt, the seed pouch at your hip. Changing tools, the wanderer puts the old one back where it rides and fetches the new one from where it rides. Press the same number again, or **X**, for empty hands.
11. Press **G** to drop what is in your hand; it lands a step ahead. In the bag, drag anything out of the window to drop it (a whole stack at once). Walk up to a dropped thing and press **E**: the wanderer bends down for it and puts it in the bag, or carries a tool to where it rides on the body.
12. Top right, the **(i)** opens **How to play**: every key, as it is set now, and a few tips. The **gear** opens **Settings**: click a key, then press the new one (a key another control had is swapped over; Esc keeps the old one), or reset them all; on the Sound tab, drag the sliders. Settings are kept for next time.
13. The meadow is grass until it is cut. Select **4 Sickle**, face open meadow, and press **F**: the wanderer sweeps it low from right to left, the grass falls, and the fibre goes in your bag. Then select **1 Hoe** and press **F** to till the cut square (the hoe refuses grass). The wanderer carries a tool by the end of its handle at their side; to use it they take it in both hands, lift the hoe past the shoulder and bring it down into the soil with a real thud, then settle back to carrying it. Cream means suitable ground; terracotta means blocked. With **tidy rows** on (the default; **T** or the round switch beside the hotbar turns it off and on), the square jumps into line with the plots nearby, and plots tilled side by side join into one bed. To till or sow several plots with one press, pick a **farming pattern**: press **Q** to step through them, or click the pattern button beside the rows switch and choose from the picker — 1, 2 across or ahead, 2 × 2, 4 across or ahead, 4 × 2, 2 × 4, 6 × 2, 2 × 6, 4 × 3 or 3 × 4 — counted from the square in front, running the way you face. Each square shows its own outline; the tool line says how many of them can be done. Paths, buildings, existing plots, shrubs, obstacles, and ground beyond the meadow cannot be tilled. The HUD explains a refused action.
14. Stay facing that soil, select **3 Seeds**, and press **F**. One of your 24 starter seeds plants four golden turnips. They grow for 20 seconds, from small leaves to ripe roots. Step close and press **E** to harvest four turnips and recover one seed. The soil stays ready to plant again.
15. Select **2 Axe**, face a tree within about two metres, and press **F** three times. The wanderer takes the axe in both hands, winds it back above the right shoulder and swings it flat into the trunk, with a recorded chop on every hit, and the trunk shudders. On the final hit the trunk groans and the tree topples away from you, crashes onto the meadow in a burst of its own leaves, lies there a few seconds and then clears, leaving a small solid stump. The two wood logs go straight into your satchel. Leave a short pause between swings.
16. Listen as you go: every sound is a real recording. Footsteps change with the ground — grass, the stone lane, the cottage floorboards, the soil of the beds, the stone front step. Birds and a breeze fill the meadow, and the breeze rises with the gusts you can see in the grass. The door, the satchel, sowing, picking, jumping and landing all have their own sounds.
17. Watch the meadow for a moment. Gusts roll across the grass, the bushes and tree crowns follow, and leaves drift past on the wind.
18. Press **R** to return to the starting path. Click **Play** again to stop.

This is a single-player slice: walk the village, go indoors, work the six raised beds, and make up to **24 meadow plots anywhere on suitable ground**. The starter hoe and axe are reusable; seed stock appears in the lower quick bar when equipped. The six raised beds retain their original free **E** sow-and-pick loop. Meadow farming uses equipment and seeds. The satchel holds 99 items, including crops and logs. Press **Tab** or **I** for the icon-based backpack and quick bar; every icon is rendered from the same model you hold or harvest. A full satchel leaves a ripe crop intact and prevents the final tree chop until there is room.

Soil, growth, inventory and stumps persist while you play, including when you walk away or press R. **Everything resets when Play stops; there is no disk save yet.** The 24-plot limit keeps this prototype inside its rendering budget. Watering, storage, crafting and co-op are future milestones.

Running is about 67% faster than walking. The character accelerates and brakes smoothly, with faster strides, footfalls, dust, and gentle camera look-ahead. Bumping into obstacles produces a brief recoil.

## What is in the project

- **SampleScene** contains the editable village, player, camera, lighting and HUD. It is ready to play without running a generator.
- **Assets/CozyQuest/Scripts** contains the character motor/input, smooth follow camera, exploration HUD, and the meadow breeze.
- **Willowmere Village → Weather → Meadow breeze** carries the wind. Select it to change the wind direction, strength, gust rhythm, or the number of drifting leaves while the game runs.
- **Assets/CozyQuest/Materials** and **Meshes** contain original local assets, all generated by the editor scripts. Licensed external models are allowed (see `Documentation/ART_DIRECTION.md`), but none are used yet.
- **CozyQuest → Validate playable village** runs a short automated Play test, then stops. Run it with SampleScene open and keep the Game view focused. Results are written to `Library/CozyQuestValidation.txt`.
- **Documentation/PlaytestReport.txt** records the completed validation for this milestone.

The player motor is per character, with an assigned camera and model. A second input source can drive another instance in a future co-op milestone.

## Editing the village

Expand **Willowmere Village** in the Hierarchy to move or recolor the objects normally. Save scene edits outside Play mode.

**CozyQuest → Rebuild cottage**, **CozyQuest → Rebuild garden**, and **CozyQuest → Rebuild visual foundation** refresh one focused part of the village and leave the rest untouched. The visual-foundation command refreshes the original well, market stall, lanterns, flower clusters, palette, and warm lighting; it does not reset the player, inventory, farm plots, or cottage interaction.

**CozyQuest → Rebuild wanderer and wardrobe** rebuilds the character, every wardrobe item and its icon, the tools carried on the body, and the HUD, bag and wardrobe windows. **CozyQuest → Apply golden hour art** re-applies the current look in place: the golden light and grading, the camera, the modelled crops and tools, the hedgerows, garden props, tulip bed, sunbeams, pollen and the woodland beyond the meadow. Gameplay, plots, the cottage and the inventory are kept. **CozyQuest → Capture art review shots** saves still views of the village to `Library/CozyQuestShots/` without pressing Play.

**CozyQuest → Install meadow tools** installs or refreshes tool references and protected ground without rebuilding the village. Run it after moving paths, buildings or shrubs, because those protected footprints are baked in the editor. The saved scene already includes the tools, marker, and 12 inactive meadow plot slots. Crop and soil meshes are shared; gameplay activates a slot when you till. No world generator runs on Play.

**CozyQuest → Build starter village** recreates the generated village and overwrites edits inside that hierarchy. It also resets its camera and lighting. Use this only when you intentionally want the original generated layout again.
