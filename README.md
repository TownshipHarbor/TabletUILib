# TabletUILib for Quest

Smoothie's TabletUILib 1.2.0, built for the Quest client: mod bubbles on the quick access wheel, mod pages on the social tablet, and now server buttons too.

Original: https://github.com/SmoothieBrain/TabletUILib

## Install

Headset: put `TabletUILib.dll` in the headset's Mods folder, or take it from the Download board. Remove Smoothie's `TabletUILib-Quest.dll` if you have it, so only one copy runs.

```
/sdcard/Android/data/com.Alta.ATownshipTale/files/MelonLoader/com.Alta.ATownshipTale/Mods/
```

Server: Smoothie's PC `TabletUILib-PC.dll` 1.2.0 with TavernLib, as always, plus whichever mods add the buttons. A Quest is never a server, so this build is the player side only.

## For modders

Same API as the PC 1.2.0 release: `TabletUI.AddBubble`, `.App`, `.Action`, `.Toggle`, `.Bubble`, `.Image`, `.NeedsServer`, `.ServerAction`, `.ServerToggle`, `.ServerApp`, `TabletUI.AddServerApp`, `Page` with `ServerButton` and `ServerToggle`, and `ServerMods.Has`, `Can`, `State`, `Call`. Build your Quest mod against this DLL and add

```csharp
[assembly: MelonAdditionalDependencies("TabletUILib")]
```

`.ServerAction` and `ServerMods.On` only name the button on a headset. The code runs in your PC mod on the server, which must add the same bubble.

## Differences from Smoothie's Quest DLL

| Smoothie's Quest 1.2.0 | This build |
|---|---|
| No server stuff yet | Asks the server what it has (messages 180 to 183, the same as PC 1.2.0), so `.NeedsServer`, `.ServerAction`, `.ServerToggle` and `.ServerApp` work |
| Wheel buttons are copied submenus, with patches on every submenu's checks and on the bubble press | Wheel buttons are their own action type; no patches on the wheel |
| Wheel lists built from managed arrays | Built as game arrays |
| Labels drawn with TextMesh, whose settings the Quest build leaves out | Labels are a copy of the wheel's own title text |
| Tablet page switch changes the game's argument in place | Calls the game's own switch with the mod page |
| Copied tablet buttons get new event objects | Their saved events are switched off; Home while a page shows goes to the mod's home page |

Server buttons need the Quest bridge build of the game (8 bit message types); on another build they stay hidden and the log says why. If adding the bubbles ever stops the game, the next start keeps them off; delete `UserData/TabletUILib/wheel.try` to try again.

## Building

`build.ps1` builds the Quest DLL into `build\`. Put LemonLoader's `net8` folder and its generated `Il2CppAssemblies` in `lemon\`.

## Credits

TabletUILib is by Smoothie, under the MIT licence. Quest port by Shadow.

This is an unofficial, fan made mod for A Township Tale. It is not affiliated with or endorsed by the owners or developers of A Township Tale.
