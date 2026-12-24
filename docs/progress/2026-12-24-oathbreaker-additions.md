**Newer engine features in Oathbreaker.** Torsten asked which of the engine's recent additions the game can use and chose four. There is no roadmap item for it.

- `Night/Storm.cs` draws [lightning bolts](../weather.md#lightning-bolts) that light the snow with shadows. The cue `lightning` says where one strikes. The opening, the first sight of the castle, the first steps on the walls and Radu's rise use it. `Art/sound/Air.cs` makes the thunder, and it follows after the time that sound needs.
- `Story/Photo.cs` is a [photo mode](../rewind.md#photo-mode), reached through "Take a picture" in the pause menu.
- `Chambers.cs` lists rooms and openings once, for the reverb and for the vampires' hearing in `Foes/Ears.cs`. A fight carries through open doors and stairs, a shut door muffles it, and a vampire that hears one from another room looks for it at the door. `Art/foes/ears.cs` checks it.
- The settings have two new lines, smooth edges and HDR. For them the engine got `CommandGame.HdrOutput` and `CommandGame.SmoothEdges`, which the desktop and browser hosts follow between frames, as described in [playability](../playability.md#keep-menus-responsive-during-pause).

Verify with `dotnet run tests/oathbreaker-prepared.cs`, `dotnet run samples/Oathbreaker/Art/foes/ears.cs` and `dotnet run tests/playability-smoke.cs`, which checks both properties in a window and in a browser. The way through the crypt was played with four seeds before and after the change to the hearing: he fell once in the four runs after it and never before it, against the brother in the chapel.

Pictures were checked with software rendering on Linux. Nobody has listened to the thunder yet, and HDR on a real screen, frame times on graphics hardware, Windows and macOS have not been tried.

Floor mirrors and smoke shadows were tried and made almost no visible difference, so they were left out. Hair and soft bodies do not fit people in plate. Swords that split the furniture are possible and were not chosen.
