# School Days Remastered Mods

An unofficial Windows mod loader for School Days Remastered, bundled with **BetterBack**. Use the game's existing Back button to replay a scene or retrace a route.

**[Download the install ZIP](https://github.com/HWeebGamer/School-Days-Remastered-Mods/releases/download/v1.0.1/School-Days-Remastered-Mods-v1.0.1.zip)** · [Release notes and SHA-256 checksum](https://github.com/HWeebGamer/School-Days-Remastered-Mods/releases/tag/v1.0.1)

## Install

**If v1.0.0 stopped with "running scripts is disabled"** extract v1.0.1 over the failed install and use ModManager.exe. Ignore the old .cmd files. No execution policy change is needed. If v1.0.0 already works, you can keep it. Uninstall working versions with their matching installer before upgrading.

1. Close the game and download the release ZIP above. GitHub's source archives require a build.
2. Extract both folders beside `School Days.exe`. You should see `ModLoader`, `Mods`, and `School Days_Data` side by side.
3. Double-click `ModLoader\ModManager.exe` and press **I**. Wait for the success message.
4. Launch the game normally. Check `ModLoader\Latest.log` for `Loaded: BetterBack`.

The release includes the compiled loader, BetterBack and Harmony. It requires your own Windows Unity Mono installation of the game. Tested with Unity **2022.3.62f2**. Other builds may differ. The installer uses .NET Framework 4.x and needs no PowerShell scripts. [Installer notes](ModLoader/README.txt).

## Using BetterBack

| During normal story playback | What happens |
| --- | --- |
| First Back press | Restart the current scene. |
| Press Back again after the fade | Play the previous scene from the beginning. |
| Keep pressing after each fade | Step back one scene at a time. |
| Advance normally or load a save | The next press restarts the current scene again. |

There is no double-click deadline. Decisions appear at their usual point in playback. The game still limits input during fades, open choices and credits. Replay and guided play keep their original behavior.

BetterBack remembers up to 128 previous scene starts in memory. Loading a save or starting a game clears that history. Beyond the recorded history, the mod uses the game's own route data. Some story flags may not rewind exactly, and the game may have no earlier scene available. Keep a manual save before exploring a different route.

## Disable or remove

- **Disable BetterBack** by closing the game and moving `Mods\BetterBack` outside `Mods`. Move it back to re-enable it. You can also set `"enabled": false` in its `mod.json`.
- **Remove the loader** by closing the game and running `ModLoader\ModManager.exe` and pressing **U**. This restores the original Unity startup lists and removes the installed loader DLL. The two extracted folders remain for you to keep or remove.

The installer backs up `ScriptingAssemblies.json` and `RuntimeInitializeOnLoads.json` in `ModLoader\Original` before registering the loader in `School Days_Data\Managed`. Keep that backup and uninstall before updating the game. Removing a mod cannot undo saves or progress recorded during play.

## Building from source

Use Windows, PowerShell 7, the .NET Framework 4.x C# compiler and the game's managed libraries. Extract `lib/net472/0Harmony.dll` from [Lib.Harmony 2.3.3](https://www.nuget.org/packages/Lib.Harmony/2.3.3). Run this in a separate checkout, adjusting both paths.

```powershell
.\Package.ps1 -GameRoot 'D:\Games\School Days Remastered' -HarmonyPath 'D:\Dependencies\0Harmony.dll'
```

The script checks the Harmony DLL hash, builds both projects, and writes the release ZIP and a SHA-256 file to `dist\`. It reads the game's libraries as compiler references. No game files are distributed.

## Writing another mod

Place a dedicated folder under `Mods` containing your DLL and a `mod.json` like this one.

```json
{"api":1,"enabled":true,"assembly":"Example.dll","entry":"Example.Entry"}
```

Implement [SchoolDaysMods.IMod](ModLoader/Loader.cs) on a public class with a parameterless constructor. The loader calls `Load(GameObject host, string directory)` before the first scene and keeps the host alive across scene changes. See [BetterBack](Mods/BetterBack/BetterBack.cs) for an example. Folders load alphabetically on startup. Only use trusted mods, as each DLL executes inside the game.

BetterBack uses [Harmony](https://github.com/pardeike/Harmony) by Andreas Pardeike under its [MIT license](Mods/BetterBack/LICENSE). This project is unofficial and unaffiliated with the game's developers or publishers.
