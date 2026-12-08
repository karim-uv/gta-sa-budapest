# Gangster Néni: Budapest

Third-person open-world driving comedy in Unity 6.3 LTS (6000.3.30f1, URP), set in the real Budapest using **streamed** Google Photorealistic 3D Tiles via Cesium for Unity. Built live for the Devin × Unity meetup, Budapest, 8 Dec 2026. SA-style parody with original assets only — see `ASSETS.md`.

## Run
1. Unity Hub → open this folder with **6000.3.30f1**.
2. Put your Cesium ion token in `cesium_token.txt` at the project root (git-ignored) or set env `CESIUM_ION_TOKEN`. For player builds also copy it to `Assets/GangsterNeni/Resources/CesiumToken.txt` (git-ignored).
3. `Tools > Gangster Neni > Build World` (regenerates `Assets/Scenes/Budapest.unity`, URP asset, layers, mission asset). Press Play.
4. Builds: `Tools > Gangster Neni > Build Mac (Mono)` / `Build Windows`, or batch:
   `Unity -batchmode -quit -projectPath . -executeMethod GangsterNeni.EditorTools.BuildWorld.Build`

## Architecture
- Fixed georeference origin 47.5173 N, 19.0446 E, 148 m (`Geo.cs`); never moved at runtime.
- Vehicles never touch tile meshes: they drive on invisible OSM road ribbons whose heights are sampled from Cesium, median-filtered and smoothed, with bridges interpolated (`RoadNetwork.cs`). Building footprints become invisible wall colliders.
- Arcade raycast-suspension cars (`ArcadeCar.cs`), hero (`Hero.cs`), traffic/police AI (`CarAI.cs`), data-driven ScriptableObject missions (`Missions.cs`, sample mission "Cukor"), IMGUI SA-style HUD (`Hud.cs`).
- Fallback: if tiles fail, visible OSM roads + ground + flat Danube.

See `DEMO.md` for the stage script.
