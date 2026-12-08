# DEMO — 3-minute stage script

Pre-flight: token in `cesium_token.txt` (project root, git-ignored) or env `CESIUM_ION_TOKEN`; open `Assets/Scenes/Budapest.unity` (or run `Tools > Gangster Neni > Build World`), press Play. Gamepad or keyboard.

| t | Action | Fallback |
|---|---|---|
| 0:00 | Intro: camera descends from the sky onto Puzl CowOrKing, Óbuda. Cognition × Unity billboard beside the venue. | If tiles don't stream in 15 s the game auto-switches to the OSM fallback city. |
| 0:20 | Walk to the Bravura (WASD), **F** to carjack. Radio on — **Q** cycles Rádió Pogácsa / Mulatós Drift FM / Localhost 127.0. | **R** rescues if stuck. |
| 0:45 | Drive towards the Danube (yellow blip). **F2** fast travel to Margaret Bridge if traffic is slow. | F9 shows the invisible road colliders. |
| 1:05 | Snowball ambush → paprika wanted meter → police chase. LMB fires snowballs back. | |
| 1:25 | **F3** Parliament. | |
| 1:40 | **F4** St Stephen's Basilica market. Get out (**F**), walk to stall, **E** → chimney-cake cutscene → SUGAR RUSH. | |
| 2:20 | Back in the car, **Shift** nitro across the Chain Bridge to Buda (**F5** puts you on the Pest end). | |
| 2:50 | **MISSION PASSED!** | |

Keys: F1–F6 fast travel · F7 fidelity Low/High/Showcase · F9 roads · F10 help · Esc pause · Tab weapon (snowballs / chimney-cake bazooka).

**Stage backup: Auto Demo.** `Tools > Gangster Neni > Play Auto Demo` (or press **F11** in Play mode) plays the whole "Cukor" mission hands-free, from the carjack to MISSION PASSED (about 90 s). Use it if keyboard input fails on stage.

