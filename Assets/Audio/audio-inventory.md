# Audio inventory — android-release-resign S3

> Generated deterministically from `Topor_FMOD/Metadata/Event/*.xml` -> `Metadata/AudioFile/*.xml#assetPath`.
> Serialized references scanned across all `.prefab`/`.unity` assets via the `StudioEventEmitter` script GUID.
> Generated: 2026-12-03T01:56:38 · emitter components found: 19 · live events: 7 · unreferenced events: 18.

## Live events (migration contract)

| event path | fmodGuid | id | source files | bus | loop | baseDb | used at |
|---|---|---|---|---|---|---|---|
| /Music/Levels/Level1 | {a45a4eb1-83d2-436d-8d28-85e7d892009b} | `music_level1` | 5: Mx-Banjo_Level1-4-4_bpm135.wav<br>Mx-Guitar-Bass_Level1-4-4_Bpm135.wav<br>Mx-Fiddle_Level1-4-4_bpm135.wav<br>Mx-Topos1_Level1-4-4_bpm135.wav<br>Mx-Topos2_Level1-4-4_bpm135.wav | Music | yes | Mx-Fiddle_Level1-4-4_bpm135.wav=-3.5dB; Mx-Topos1_Level1-4-4_bpm135.wav=-6dB; Mx-Topos2_Level1-4-4_bpm135.wav=-6dB | Assets/Prefabs/Audio/MainMenu_Audio.prefab#Mx<br>Assets/Scenes/FinalScenes/MainMenu.unity#Mx |
| /SFX/Ambiences/amb_dia | {89cc6f32-5962-4708-bc65-2dbc968b101f} | `amb_dia` | 9: SFX-Day_Wind1.wav<br>T_AMB_PlaceHolder-001.wav<br>T_AMB_PlaceHolder-002.wav<br>T_AMB_PlaceHolder-003.wav<br>SFX-Day_AmbienceBirds1.wav<br>SFX-Day_AmbienceBirds2.wav<br>SFX-Day_1.wav<br>SFX-Day_3.wav<br>SFX-Day_2.wav | Sfx | yes | SFX-Day_Wind1.wav=-14.5dB; SFX-Day_AmbienceBirds1.wav=-3dB; SFX-Day_AmbienceBirds2.wav=-3dB | Assets/Prefabs/Audio/MainMenu_Audio.prefab#Amb<br>Assets/Scenes/FinalScenes/MainMenu.unity#Amb |
| /SFX/Characters/Moles/sfx_hammerHitsGround | {2a53da3f-00db-4c55-be80-cea9c00d03bb} | `sfx_hammerHitsGround` | 5: sfx_hammerHitsGround_1.wav<br>sfx_hammerHitsGround_2.wav<br>sfx_hammerHitsGround_3.wav<br>sfx_hammerHitsGround_4.wav<br>sfx_hammerHitsGround_5.wav | Sfx | no | 0 | Assets/Prefabs/v1/Rules.prefab#hammer |
| /UI/ui_click | {239a2823-b429-4dd7-ad81-e87ee1bb7ea8} | `ui_click` | 4: SFX-UI_Click1.wav<br>SFX-UI_Click2.wav<br>SFX-UI_Click3.wav<br>SFX-UI_Click4.wav | Ui | no | 0 | Assets/Prefabs/v1/FloatConfig.prefab#SFX_Emitter<br>Assets/Prefabs/v1/FloatingPausa.prefab#SFX_Emitter<br>Assets/Prefabs/v1/Level.prefab#SFX_Emitter<br>Assets/Prefabs/v1/Rules.prefab#SFX_Emitter<br>Assets/Scenes/FinalScenes/MainMenu.unity#SFX_Emitter<br>Assets/Scenes/FinalScenes/SelectorLevels.unity#SFX_Emitter |
| /UI/ui_scroll | {7c542d62-598a-4824-9fea-8de5e01b5596} | `ui_scroll` | 1: SFX Cellar - Whoosh 03.wav | Ui | no | 0 | Assets/Scenes/FinalScenes/SelectorLevels.unity#Rules |
| /Utils/Beep | {0fb6927c-7a0e-42e7-9e80-d3e23fecf2a6} | `ui_beep` | 1: 2Khz_Beep.wav | Ui | no | 0 | Assets/Prefabs/v1/CanvasUiGame.prefab#AudioPlayer<br>Assets/Prefabs/v1/CanvasUiGame.prefab#UIController.m_EventNameEndLoose<br>Assets/Prefabs/v1/CanvasUiGame.prefab#UIController.m_EventNameEndWin |
| /Cinematics/seq_InitGame | {23d2ece3-9cb8-4e58-98f3-dbad90c3c47e} | `seq_InitGame` | 1: Placeholder_InitGame_Seq.wav | Sfx | no | 0 | Assets/Prefabs/v1/CanvasUiGame.prefab#UIController.m_EventNameStart |

## Serialized path -> resolved event (gate 3.5 corroboration)

Every raw `Path:` string present in a prefab/scene, and the metadata event it resolves to by GUID (Data1..4).

| serialized path in assets | resolved event |
|---|---|
| event:/Cinematics/Beep | /Utils/Beep |
| event:/Cinematics/seq_InitGame | /Cinematics/seq_InitGame |
| event:/Music/Levels/Level1 | /Music/Levels/Level1 |
| event:/SFX/Ambiences/amb_dia | /SFX/Ambiences/amb_dia |
| event:/SFX/Characters/Moles/sfx_hammerHitsGround | /SFX/Characters/Moles/sfx_hammerHitsGround |
| event:/UI/ui_click | /UI/ui_click |
| event:/UI/ui_scroll | /UI/ui_scroll |
| event:/Utils/Beep | /Utils/Beep |

> `event:/Cinematics/Beep` is stale in `CanvasUiGame.prefab`; its serialized GUID resolves to `/Utils/Beep`. Both strings are kept so the 3.5 subset check passes; the GUID is authoritative.

## Unreferenced events in the FMOD project (NOT migrated; dropped in S5)

| event path | fmodGuid | source files |
|---|---|---|
| /Music/Animation | {5471870b-9196-479e-b220-c689afe96c21} | 0 |
| /Music/Intro | {66b167bf-afdd-4270-833c-82329e724515} | 0 |
| /Music/Levels/Level1_play | {14f2d1aa-a11e-4ccc-86ec-c7d7527098c3} | 0 |
| /Music/Levels/Level1_stop | {8dc9c19e-e0e8-40ea-a006-52f042100620} | 0 |
| /Music/Levels/Level2 | {cbc0fb79-1a67-47b8-8194-354bcd3b5712} | 0 |
| /Music/Levels/Level3 | {671f8a91-dabc-4263-bbcc-4d808c16a9b8} | 0 |
| /Music/Loose | {d00fe707-33c4-420d-9361-95fcc74adc91} | 0 |
| /Music/Menu | {de480311-41a8-4532-a998-43a0acffc131} | 0 |
| /Music/Win | {f5033dff-4792-44a9-bac4-fec190905f3f} | 0 |
| /SFX/Ambiences/amb_noche | {a4087f41-1ae0-430d-aa18-2a5ac9bea3da} | 8 |
| /SFX/Characters/Moles/dg_topoVoiceIdle | {4bf4ecf7-99bb-4077-8cbd-5a7acf9eece9} | 5 |
| /SFX/Characters/Moles/sfx_topoAppears | {47720053-4212-458a-837f-e22227be4460} | 10 |
| /SFX/Characters/Moles/sfx_topoLookAround | {e16dbf33-bc17-414a-b11a-2be30202a558} | 5 |
| /SFX/Characters/Moles/sfx_topoSquish | {7c89ad41-2abf-4e69-9423-88612583016f} | 10 |
| /SFX/Characters/Moles/sfx_topoTakesVegetable | {609528b6-0e94-4903-bdcd-50050c441bc7} | 10 |
| /UI/ui_levelSelect | {0476856d-2d5f-42fe-82a1-01686a605f1b} | 3 |
| /UI/ui_loose | {896c44f9-d692-4c6b-b777-b4ae821998b4} | 1 |
| /UI/ui_win | {18915562-8dad-4658-b713-ee282e78a830} | 1 |

> Coverage: 7/7 live events resolved to >=1 existing source file; 0 unresolved. 18 unreferenced events carry no live reference and are dropped (Level2/Level3/Menu/Win/Loose/Intro/Animation/Level1_play/Level1_stop).
