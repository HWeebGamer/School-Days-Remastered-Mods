School Days Remastered mods

Launch School Days.exe normally. The loader reads one mod per folder here
each time the game starts. Close the game before changing mods.

To turn BetterBack off, move the entire BetterBack folder out of Mods.
Move it back to turn it on. You can also change "enabled" to false in
BetterBack\mod.json. Renaming the folder alone leaves the mod active.

BetterBack

During normal story playback, press the existing Back button or use its
shortcut. The first press restarts the current scene. Once the fade ends,
press again to go to the start of the previous scene. Each further press
steps back another scene. Choices appear at their normal time in playback.
When the story advances normally or you load a save, the next Back press
restarts the current scene again. There is no double-click time limit.
The normal input restrictions during choices, fades and credits still apply.
Replay and guided play retain the game's original Back behavior.

The mod keeps up to 128 previous scene starts in memory. Starting or loading
a game clears that history. Beyond it, the mod uses the game's route data,
which cannot guarantee exact restoration of all earlier flags. Where the
game cannot determine the preceding scene, its original behavior applies.
Keep a manual save before exploring another route. Removing a mod does
not undo saves, autosaves, or progress recorded while playing.

Other mods

Only use trusted mods built for this loader. DLLs run as code inside the
game. Each immediate subfolder needs its own mod.json and matching DLL.
The loader processes folders alphabetically. It ignores loose files.
Check ..\ModLoader\Latest.log after launching to see what loaded.
See ..\ModLoader\README.txt for developer and removal instructions.
