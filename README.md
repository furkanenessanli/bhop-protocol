# BHOP PROTOCOL

![BHOP PROTOCOL](Docs/Images/social-card.jpg)

BHOP PROTOCOL is a Windows first-person movement game focused on bunny hopping, air strafing, momentum control, and repeatable speedrun routes. This repository is a source-code showcase for the systems developed for the game.

**Play the Windows build:** [mrtav.itch.io/bhop-protocol](https://mrtav.itch.io/bhop-protocol)

## Highlights

- Source-inspired bunny-hop and air-strafe movement
- Auto-bhop, crouching, checkpoints, fall recovery, and detailed run statistics
- Ten timed movement courses plus a freeplay arena
- Local personal bests and Unity Gaming Services global leaderboards
- Procedural maps, materials, audio, knife viewmodels, animations, and cosmetic previews
- Inventory, store, case-opening, and save-data systems
- Runtime-built UI, camera rig, managers, maps, and post-processing setup

## Screenshots

| Main menu | Aztec course |
| --- | --- |
| ![Main menu](Docs/Images/01-main-menu.png) | ![Aztec course](Docs/Images/02-aztec-course.png) |

| Cyber course | Freeplay arena |
| --- | --- |
| ![Cyber course](Docs/Images/03-cyber-sky.png) | ![Freeplay arena](Docs/Images/04-freeplay-arena.png) |

## Technology

- Unity `6000.5.4f1`
- C#
- Universal Render Pipeline `17.5`
- Unity Input System with legacy-input fallback
- Unity Authentication and Leaderboards

## Code map

- `Assets/Scripts/Player` — movement and camera systems
- `Assets/Scripts/Maps` — procedural courses, triggers, and materials
- `Assets/Scripts/Weapons` — viewmodel, knife animation, and procedural knife logic
- `Assets/Scripts/UI` — HUD, menus, previews, and the visual theme
- `Assets/Scripts/Shop` — economy, cases, and item handling
- `Assets/Scripts/Online` — anonymous authentication and global leaderboard integration
- `Assets/Scripts/Audio` — procedural gameplay audio
- `Assets/Scripts/Editor` — release, capture, hierarchy, and branding utilities

## About the development process

This was an AI-assisted learning and product-development project. It would not be accurate to claim that every line was written unaided.

My contribution centered on the game idea, feature decisions, movement feel, tuning, repeated playtesting, visual direction, integration choices, bug reporting, release decisions, and taking the project from an early prototype to a downloadable PC build. AI tools assisted with implementation, debugging, refactoring, documentation, and visual iteration.

The project taught me a great deal about turning feedback into concrete changes, testing player feel, managing scope, diagnosing Unity issues, and completing a release pipeline. See [AI_ASSISTED_DEVELOPMENT.md](AI_ASSISTED_DEVELOPMENT.md) for more detail.

## Repository scope

This is not a complete redistributable Unity project. Third-party Asset Store models, textures, skyboxes, generated build folders, and downloadable release archives are intentionally excluded. Their licenses do not permit republishing the raw asset files in a public source repository.

The playable build is distributed separately through itch.io. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Rights

Unless a file states otherwise, no open-source license is granted. The repository is shared for portfolio and source-review purposes. Third-party names and assets remain the property of their respective owners.

