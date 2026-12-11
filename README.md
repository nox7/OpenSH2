# OpenSH2

An open-source engine that is capable of playing Stronghold 2 running through Unity.

You must own the original game from Firefly Studios. This is simply an engine that runs files. In order to play Stronghold 2, you must legally own the game.

## Straying from Original Game

This engine will stray from the original game by fixing quirks, adding new settings for enemies (bigger kingdoms, more units, harder AI), etc. The intent is to stay "true enough" to the original game. Additionally, Lua modding will be supported (via Luau)

## Clean-Room Design

There have been no reverse engineering or decompilation processes in the making of this engine. This project follows a clean-room practice in studying and recreating an interoperable software which is protected under US and EU interoperability clauses in copyright law.

## Reimplementation Notes

Studies, such as research on the file formats, will be found in the `Notes` directory.

## Notes on LLM Usage

Much of the research for this was done by human hand and observations (nox7). Many of the introductory game code structure was done by human hand as well. Intermediate implementation steps are AI-assisted and LLMs are welcome; but fully vibe-coding is not. PRs, PR comments, code, and code comments, should be humanized and reviewed by you/a human. While LLMs can make a lot trivial, their context windows and general instruct set cannot always be accurate to future-proofing code. Generating code is fast and reviewing it is a slog, but it's necessary for a stable and fun end result.

## Current Status

The project currently has half the game selection UIs finished, .s2m files decoded and implemented, video players embedded, livery implemented, AI simulation partially implemented, maps fully rendered, animations implemented, some jobs and workers implemented, updated shaders and lighting.

<img width="1293" height="644" alt="image" src="https://github.com/user-attachments/assets/61124e41-80bc-4809-8834-6bde5ea2e765" />

<img width="1065" height="593" alt="image" src="https://github.com/user-attachments/assets/eacf8d45-f654-447c-9640-05630478fef4" />

<img width="1053" height="593" alt="image" src="https://github.com/user-attachments/assets/f9dde7ff-9357-467c-a678-a57b6feca9d1" />

<img width="1056" height="594" alt="image" src="https://github.com/user-attachments/assets/55cb9948-b2c6-46c4-87f6-b730e247d9b0" />

## Bugs Fixed - Or Will Be Fixed

The following bugs are known and will be fixed in OpenSH2.

### Map Editor

* The map editor shows the wrong lord name when using *Other Lord Kills* trigger. Olaf shows "Player"
* The map editor shows the wrong lord name when using *Specific Lord kills*. Lord Barclay shows as Olaf and Olaf shows as Player

  * This is similar to the above bug and most likely is reading from the wrong lords enum (as lord indices are different for different triggers). Not all enums have the Player available in the cases.
* The map editor doesn't correct save the right flag numbers in the *Redirect Village Output* action. The target flag number is saved as the source and vice versa.

## Getting Started Contributing

* Naturally, download Unity. Currently, this project uses  Unity 6000.4.7f1.
* Have Stronghold2 installed into `C:/Steam/steamapps/common/Stronghold 2`

  * Alternatively, you may edit `Assets/Code/Constants.cs` to change this game path
* Build the Granny2 converter with the `dotnet build` command:

  * `dotnet build ./Tools/Granny2MeshConverter/Granny2MeshConverter.csproj -c Release`
  * OpenSH2 will look for this in `./Tools/Granny2MeshConverter/bin/Release/net48` when loading models/animations.
* Build the embedded FFmpeg plug-ins for Bink file playing (Currently, only works on Windows)

  * First you have to make sure you have that Visual C++ Build Tools are installed. Installing with this Command: `winget install Microsoft.VisualStudio.2022.BuildTools --override "--wait --passive --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"`
  * `.\\Tools\\EmbeddedFFmpeg\\Setup.ps1` from PowerShell while in the OpenSH2 Directory

&#x09;In the Case you get an Unautherized Acccess Expression, you can Execute the Script with the following: `powershell -ExecutionPolicy Bypass -File .\\Tools\\EmbeddedFFmpeg\\Setup.ps1` this way the next PowerShell Script Execution goes through.

* Open Unity, then open the game's main scene found in `Scenes/GameMainScene` and you can run the game

**Note**: First time loading maps may incur a loading time because the .gr2 meshes are being converted for use in Unity when you load a map. These get cached and loads become faster.

### Contributing to UI - Unity UI

All UI should be made with Unity's UI Toolkit system which uses UXML and USS for styling. The syntax of this toolkit is easier to read and maintain.

