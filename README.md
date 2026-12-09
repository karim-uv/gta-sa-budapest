# Gangster Néni: Budapest

Third-person open-world driving comedy in Unity 6.6 (6000.6.12f1, URP), set in the real Budapest using **streamed** Google Photorealistic 3D Tiles via Cesium for Unity. Built live for the Devin × Unity meetup, Budapest, 8 Dec 2026. SA-style parody with original assets only — see `ASSETS.md`.

## Showcase

**[Watch the full gameplay run (MP4)](https://github.com/karim-uv/gta-sa-budapest/releases/download/v1.0-hackathon/gangster-neni-budapest-gameplay.mp4)**: the complete "Cukor" mission, from carjack to MISSION PASSED, in streamed photoreal Budapest. All assets are on the [v1.0-hackathon release](https://github.com/karim-uv/gta-sa-budapest/releases/tag/v1.0-hackathon).

![Mission passed](https://github.com/karim-uv/gta-sa-budapest/releases/download/v1.0-hackathon/mission-passed.png)
![Streaming Budapest in Unity 6.6](https://github.com/karim-uv/gta-sa-budapest/releases/download/v1.0-hackathon/budapest-streaming.png)

## Run on Mac (5 steps)
1. `git lfs install && git clone https://github.com/karim-uv/gta-sa-budapest && cd gta-sa-budapest && git lfs pull`
2. Token: `echo "YOUR_CESIUM_ION_TOKEN" > cesium_token.txt` in the project root (git-ignored, never commit it). The token needs access to asset 2275207 (Google Photorealistic 3D Tiles) in your Cesium ion account.
3. Unity Hub → Add → this folder → open with **6000.6.12f1**. First import takes a few minutes. If prompted: "Gsplat URP Feature" → Yes; "Input System backend" → Enable & Restart.
4. `Tools > Gangster Neni > Build World` (regenerates `Assets/Scenes/Budapest.unity`), then open that scene and press **Play**. Click the Game view to capture mouse/keyboard.
5. Optional build: `Tools > Gangster Neni > Build Mac (Mono)`; for a player build also copy the token to `Assets/GangsterNeni/Resources/CesiumToken.txt` (git-ignored).

**Stage backup: Auto Demo.** `Tools > Gangster Neni > Play Auto Demo` (or press **F11** in Play mode) plays the whole "Cukor" mission hands-free, from the carjack to MISSION PASSED (about 90 s). Use it if keyboard input fails on stage.

No tiles? It falls back to visible OSM roads + flat Danube; F9 toggles road overlay. Controls are in `DEMO.md` (F10 shows help in game).

## Architecture
- Fixed georeference origin 47.5173 N, 19.0446 E, 148 m (`Geo.cs`); never moved at runtime.
- Vehicles never touch tile meshes: they drive on invisible OSM road ribbons whose heights are sampled from Cesium, median-filtered and smoothed, with bridges interpolated (`RoadNetwork.cs`). Building footprints become invisible wall colliders.
- Arcade raycast-suspension cars (`ArcadeCar.cs`), hero (`Hero.cs`), traffic/police AI (`CarAI.cs`), data-driven ScriptableObject missions (`Missions.cs`, sample mission "Cukor"), IMGUI SA-style HUD (`Hud.cs`).
- Fallback: if tiles fail, visible OSM roads + ground + flat Danube.

See `DEMO.md` for the stage script.
