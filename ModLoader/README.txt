School Days Remastered Mods 1.0.1 for Windows

1. Close School Days and keep a manual save before trying a new route.
2. Extract both ModLoader and Mods into the folder containing School Days.exe.
3. Open ModLoader and double-click ModManager.exe. Press I to install. Wait for the success message.
4. Launch School Days.exe normally. Check ModLoader\Latest.log for "Loaded: BetterBack".

If the old installer reported that scripts are disabled, extract this ZIP
over the failed installation. Use ModManager.exe and ignore old .cmd files.
This version uses .NET Framework 4.x and needs no PowerShell scripts.

The first Back press restarts your current scene. After the fade, each
further press steps back one scene. Choices appear during normal playback.
See Mods\README.txt for details and limitations.

To disable only BetterBack, close the game and move Mods\BetterBack outside
Mods. Put it back to enable it. Changes take effect on the next launch.
Only install mods you trust. Each DLL runs with your game's permissions.

To remove the loader, close the game, run ModLoader\ModManager.exe and press U.

The installer backs up ScriptingAssemblies.json and RuntimeInitializeOnLoads.json
in ModLoader\Original. It registers SchoolDaysMods.dll in those startup lists
and places it in School Days_Data\Managed. Keep the backup folder until
removal succeeds. Uninstall restores the two lists and removes the installed
DLL. ModLoader and Mods are left in place so you can keep your other mods.

Uninstall before updating the game or replacing the loader. If the startup
files have changed, removal stops to protect them. Do not overwrite a new
game version's startup files with older backups. Use your distributor's
repair option if necessary.

Tested on the Windows Unity Mono build using Unity 2022.3.62f2. Other
versions may differ. This is an unofficial mod. No game files are included.
BetterBack uses Harmony 2.3.3. Its MIT license is in Mods\BetterBack\LICENSE.
Source and releases are at https://github.com/HWeebGamer/School-Days-Remastered-Mods
