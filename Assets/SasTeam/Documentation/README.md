# SasTeam: assets and setup

Unity 2022.3 LTS (2022.3.62f2), URP 14, Cinemachine 2.9, AI Navigation 1.1, TextMeshPro 3.

## 1. Build the project

1. Open the project in Unity 2022.3.62f2. Let it import and compile.
2. Run **SasTeam → Собрать проект** (SasTeam → Build project).
3. The builder creates:
   - URP asset and renderer in `Assets/Settings/`;
   - TMP font `Assets/SasTeam/Fonts/SasTeamSDF.asset` (needs a Cyrillic `.ttf`, see section 4);
   - `Assets/SasTeam/Resources/GameConfig.asset` with the seven training types and five leagues (`local`, `regional`, `national`, `international`, `world`);
   - placeholder character prefabs (`Trainer`, `Student`, `Opponent`, `CrowdPerson`) and an animator controller in `Assets/SasTeam/Animations/Character.controller`;
   - four scenes in `Assets/Scenes/`: `SasTeam_Menu`, `SasTeam_Gym`, `SasTeam_Arena`, `SasTeam_Airplane`;
   - build settings (scene order) and player settings (company and product `SasTeam`, Direct3D11 only, linear color space).
4. The builder can be run again. Existing assets are reused, so your edits to them are kept. Only the scene files are overwritten.

Placeholder characters are capsules and spheres. They are replaced in section 2.

Console check: after the build, read the Console and paste any errors back. The builder has not been run in a real Unity editor yet.

## 2. Characters (Mixamo)

Source: https://www.mixamo.com (free with an Adobe account).

Import rules:
- Character: download as FBX for Unity, "With Skin", T-pose. Place in `Assets/SasTeam/Characters/`.
- Rig: Humanoid. Put one character each for `Trainer`, `Student`, `Opponent`, and one for `CrowdPerson` (optional, a simple prefab is enough).
- Bone names: the scripts look up bones by plain names (`Hips`, `Spine`, `Chest`, `Head`, `UpperArm_L`, `Forearm_L`, `Thigh_L`, and so on). Mixamo names have a `mixamorig:` prefix. Remove it (rename the bones in the Animator Avatar, or in the FBX with a rename tool), or the procedural fallback will not find the bones. Humanoid mapping still works without the prefix.
- Replace the placeholder prefab by putting the Mixamo model under the prefab root, keeping `CharacterRig`, `TrainerController` (trainer), or `CharacterMover` (student) on the root.

Animations (Mixamo, download as FBX "Without Skin", 30 fps, Keyframe Reduction none). Each name in the Animator Controller must match the state name exactly.

| Animator state | Used for | Mixamo search suggestion |
|---|---|---|
| Idle | default loop | Idle, Boxing Idle |
| PunchLeft | jab | Jab, Punching |
| PunchRight | cross | Cross Punch |
| HookLeft / HookRight | hooks | Hook Punch |
| Uppercut | uppercut | Uppercut |
| Block | guard | Block, Blocking |
| DodgeLeft / DodgeRight | slips | Dodge, Slip |
| Hit | flinch | Hit Reaction, Head Hit |
| Knockdown | floor (holds pose) | Falling Back Death, Knocked Down |
| GetUp | rising | Get Up |
| Celebrate | win | Victory, Cheering |
| Sad | loss (holds pose) | Sad Idle, Defeated |
| Hug | embrace (holds pose) | Hug |
| Handshake | pre-fight | Handshake |
| Belt | championship (holds pose) | Victory Idle |

Set each clip's loop setting: Idle loops. Knockdown, Sad, Hug, and Belt hold their last frame (they are listed as hold states in `CharacterRig`). The rest play once.

Wiring: in the Animator Controller, each state has a trigger parameter with the same name. The builder already creates these parameters. Assign the Mixamo clip to each state's Motion.

## 3. Scene anchors and cameras

The builder places anchors and cameras. Keep their names when you replace the environment.

- Gym: `Spawn_Trainer`, `Spawn_Student`, `Spawn_Newcomer`, `Spawn_Door`, `Exit_Gym`, `Station_<TrainingType>` (each with children `Trainer` and `Student`), `Pad_Left`, `Pad_Right`, `Pad_Uppercut`, `Interact_PC`, `Interact_Board`, `Interact_Wall`, `Wall_Frame_0…7`. Cameras: `CamRecruit`, `CamBag`.
- Arena: `Ring_Center`, `Corner_Student`, `Corner_Opponent`, `Corner_Trainer`, `Ring_Entry`, `Crowd_Rows` (children `Row_0…Row_5`), `Arena_Spots` (children `Spot_0…Spot_3`), `Arena_Screen`. Cameras: `CamRing`, `CamCorner`, `CamHug`, `CamLoss`, `CamBelt`, `CamPhoto`.
- Airplane: `Seat_Trainer`, `Seat_Student`, `Clouds`. Camera: `CamPlane`.

Cutscene cameras must be Cinemachine Virtual Cameras with default priority (10). The `CameraDirector` raises the active one.

## 4. Fonts (Cyrillic)

The game is in Russian. The TMP font must include Cyrillic.

- Download a free font with Cyrillic. Suggested: Roboto or Open Sans from https://fonts.google.com (SIL Open Font License).
- Put the `.ttf` in `Assets/SasTeam/Fonts/`. Import settings: default, "Include Font Data" on (TTF default).
- Run the builder again. It creates `SasTeamSDF` from the first font found in that folder. It falls back to a system font (Arial) if none is found, which works on Windows but may not be redistributable.

## 5. Audio

Put clips in `Assets/SasTeam/Resources/Audio/` with exactly these file names (any of `.wav`, `.ogg`, `.mp3`). Missing files only produce a warning in the Console.

Music: `Music_Menu`, `Music_Gym`, `Music_Arena`, `Music_Champion` (loop, 2D).
Ambience: `Ambient_Gym`, `Ambient_Arena` (loop, low volume).
UI: `UI_Click`, `UI_Open`, `UI_Close`.
Fight: `Punch_Light`, `Punch_Heavy`, `Punch_Miss`, `Bell`, `Crowd_Cheer`, `Crowd_Gasp`, `Crowd_Boo`, `Knockdown`, `Whistle`.
Other: `Plane` (engine loop), `Camera_Shutter`.
Voices (short lines, subtitles are shown by the game): `Dialogue_Trainer`, `Dialogue_Student`, `Dialogue_Opponent`, `Dialogue_Announcer`.

Sources for free clips: freesound.org (check the license of each clip, prefer CC0 or CC-BY with credit listed here), or Unity Asset Store free packs (check their license terms).

## 6. Tutorial hints

Each hint is shown once per save. Turn hints off in Settings with the "Подсказки" toggle; "Показать все подсказки заново" shows them again. Each id is in `TutorialManager` (`Tutorial/TutorialManager.cs`):

`move`, `interact`, `pc_desktop`, `pc_newcomers`, `newcomer_take`, `pc_fighter`, `pc_world`, `world_broadcasts`, `world_offers`, `training_board`, `train_Pads`, `train_Sparring`, `train_HeavyBag`, `train_JumpRope`, `train_Defense`, `train_Running`, `train_Strength`, `train_Default` (fallback), `fight_advice`, `fight_round`, `news_photo`, `wall_memory`, `pause`.

To add a hint, add an entry to the catalog with a title and text in Russian, then call `TutorialManager.Instance.Hint(id)` from the code path that should show it.

## 7. Known open items

- The project has not been compiled in Unity yet. Expect a few compile or runtime errors on first open. Paste the Console output into the project notes so they can be fixed.
- Balance values (league viewers and prizes, unlock thresholds for trainings) are starting values in `SasTeamBuilder.cs`. Edit them in the `GameConfig`, `LeagueData`, and `TrainingData` assets.
- The first fight is held in the lowest league (`local`, the last entry after sorting by tier). New careers start in `regional` (see `Progress.CurrentLeagueId`).
