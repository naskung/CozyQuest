# CozyQuest — Willowmere

## Play

1. Open CozyQuest in Unity 6.
2. In the Project panel, open **Assets → Scenes → SampleScene**.
3. Click the triangle **Play** button at the top of Unity.
4. Click inside the **Game** view so it receives the keyboard.
5. Walk with **WASD** or the **arrow keys**. Hold **either Shift key** while moving to run; release Shift to ease back to walking. Directions follow the screen/camera.
6. Visit the cottage, kitchen garden, and old mine. The small checklist tracks your walk.
7. At the cottage door, press **E** to swing it open, then simply **walk in**. You stay exactly where you are; the roof and the two walls facing the camera fade away so you can see inside, and fade back when you walk out. Only that house changes.
8. Watch the meadow for a moment. Gusts roll across the grass, the bushes and tree crowns follow, and leaves drift past on the wind.
9. Press **R** to return to the starting path. Click **Play** again to stop.

This milestone is a single-player exploration slice. The crop beds are scenery and the cottage is furnished but empty of things to do; farming, crafting, construction, combat, and co-op are future milestones. Exploration progress resets each Play session.

Running is about 67% faster than walking. The character accelerates and brakes smoothly, with faster strides, footfalls, dust, and gentle camera look-ahead. Bumping into obstacles produces a brief recoil.

## What is in the project

- **SampleScene** contains the editable village, player, camera, lighting and HUD. It is ready to play without running a generator.
- **Assets/CozyQuest/Scripts** contains the character motor/input, smooth follow camera, exploration HUD, and the meadow breeze.
- **Willowmere Village → Weather → Meadow breeze** carries the wind. Select it to change the wind direction, strength, gust rhythm, or the number of drifting leaves while the game runs.
- **Assets/CozyQuest/Materials** and **Meshes** contain original local assets. No downloaded or paid assets are used.
- **CozyQuest → Validate playable village** runs a short automated Play test, then stops. Run it with SampleScene open and keep the Game view focused. Results are written to `Library/CozyQuestValidation.txt`.
- **Documentation/PlaytestReport.txt** records the completed validation for this milestone.

The player motor is per character, with an assigned camera and model. A second input source can drive another instance in a future co-op milestone.

## Editing the village

Expand **Willowmere Village** in the Hierarchy to move or recolor the objects normally. Save scene edits outside Play mode.

**CozyQuest → Rebuild cottage** regenerates the cottage alone and leaves the rest of the village untouched.

**CozyQuest → Build starter village** recreates the generated village and overwrites edits inside that hierarchy. It also resets its camera and lighting. Use this only when you intentionally want the original generated layout again.
