# Characters, physics and gameplay systems

[Roadmap](../roadmap.md#high-end-3d) · [Current animation](../animation.md) · [Worlds and physics](03-worlds.md) · [Audio](../audio.md) · [Showcases](11-showcases.md)

**Goal.** A character can climb, carry equipment, respond to an impact and navigate a changing environment. Test motion and contact in gameplay, close-ups and crowds. Evaluate established open-source physics and navigation libraries against licensing, replay behavior, CPU-only deployment, target support and measured cost.

## Character animation

- [x] `ANIM-01` Support multi-mesh rigs, GPU skinning and animated bounds. Compare positions, normals and silhouettes with the CPU reference at known poses. Measure hundreds of independently animated characters, including culling, uploads, memory and pose cost. [Evidence](../../tests/skinning-smoke.cs)
- [ ] `ANIM-02` Author animation state machines, directional blend spaces and layered masks. Walk, run, crouch, jump and reload while turning. Inspect foot sliding and transition continuity, including after a replay seek.
- [ ] `ANIM-03` Retarget clips between skeletons of different proportions. Apply root motion with collision constraints, verify distance and foot contact, and keep gameplay movement reproducible without drawing.
- [ ] `ANIM-04` Evaluate motion matching against authored transitions on stops, pivots and changes of direction. Record pose discontinuities, planted-foot drift, search cost and memory.
- [ ] `ANIM-05` Support full-body inverse kinematics and foot placement. Solve steps, uneven ground, ladders and two-handed interactions. Report contact errors and handle unreachable targets smoothly.

  [The Bridge Wakes](../progress/2026-12-20-bridge-materials.md) fits a single racing suit to fixed pegs and grips. The elbows follow the suspension and the sleeves blend across the joints. Terrain contacts and a reusable full-body solver remain open.

- [ ] `ANIM-06` Import morph targets for facial animation and customization. Blend expressions with skeletal motion and synchronize dialogue mouth shapes. Check close-ups, normals, bounds and replay timing.
- [ ] `ANIM-07` Blend animation into ragdoll physics on impact and recover to a valid standing pose. Test stairs, interrupted recovery and separation of authoritative contacts from cosmetic motion.
- [ ] `ANIM-08` Simulate cloth for coats and flags with wind, attachments and collision. Verify stable behavior during teleport, pause, replay seek and transitions to cheaper distant representations.
- [ ] `ANIM-09` Render hair, fur and skin with appropriate shadows, transparency and subsurface scattering. Review a moving portrait in front light and backlight, then compare close and distant quality costs.

## Physics and traversal

- [ ] `PHYS-01` Exercise convex and compound rigid bodies, stacks, sleeping, continuous collision detection and high-speed impacts. Record penetration, tunneling, settling, reproducibility and CPU cost on each supported runtime.
- [ ] `PHYS-02` Add hinges, springs, ropes and joint limits. Run a suspended load and swinging door through stress, breakage and recovery. Bound drift and verify saved constraints restore correctly.
- [ ] `PHYS-03` Fracture a structure and remove supporting elements. Update structural integrity, colliders, debris, shadow casters, navigation and lighting. Verify persistent damage after streaming out and back.

  The [bridge sample](../progress/2026-12-20-bridge-colossus.md) stages an uneven collapse with five hinged pieces. Structural stress, collider updates, navigation and persistence remain open.
- [ ] `PHYS-04` Drive a wheeled vehicle over uneven terrain. Measure traction, braking, suspension travel and body contacts, then replay the same controls at different render rates.
- [ ] `PHYS-05` Extend the character controller to climbing, mantling, ledges and interrupted traversal. Repeat successful, blocked and cancelled attempts against moving obstacles. Compare headless outcomes with animation contacts.

## AI, sound and camera direction

- [ ] `AI-01` Build navigation meshes with local updates, dynamic obstacles and crowd avoidance. Open a shortcut by breaking a wall, close the original route and verify agents reroute without crossing remaining geometry.
- [ ] `AI-02` Expose behavior trees, perception and decision traces. Have a guard investigate a noise, lose sight behind a wall and resume a patrol. Inspect the observation and rule behind each transition on replay.
- [ ] `AUDIO-01` Stream music, dialogue and environmental sound within bounded buffers. Walk between outdoors and a reverberant room, then open a door. Check occlusion, attenuation, transitions, underruns and silent headless execution.
- [ ] `CAM-01` Provide reusable camera rigs, follow and aim constraints, collision avoidance, blends and cuts. Orbit in a tight doorway and check for clipping, jitter and stale temporal history.
- [ ] `CAM-02` Sequence shots, character clips, sound, lighting and effects on a cinematic timeline. Seek, skip, resume and return control to the player. Compare sync, event order and gameplay state with uninterrupted playback.

  [The Bridge Wakes](../../samples/BridgeWakes) exercises a directed 4,500-tick sequence, cue order, pause and replay in a dedicated player. The [upper city checks](../progress/2026-12-20-bridge-heights.md) cover steering continuity, close-up stability and ten points of comparison between the CPU replay and the browser. The [Colossus cut](../progress/2026-12-20-bridge-colossus.md) checks the six limbs, two strikes, sound, lighting and staged fracture at 24 browser checkpoints. The [Pursuit cut](../progress/2026-12-20-bridge-pursuit.md) adds a four-legged charge, three evasions, eight impacts and an orbit through the near miss, with 39 browser checkpoints. The [Instinct cut](../progress/2026-12-20-bridge-instinct.md) adds a climb from below the deck, 87 damaged panels and a sustained shot of the eight impacts. It expands the replay comparison to 53 browser checkpoints. The [Breach cut](../progress/2026-12-20-bridge-breach.md) adds helmet tracking, eight removable covers, wider shots and 76 checkpoints. The [Wrath cut](../progress/2026-12-20-bridge-wrath.md) adds two recovery steps, a lower charge, persistent damage effects, falling hardware, stereo sound and 84 checkpoints. The [Redline cut](../progress/2026-12-20-bridge-redline.md) tests the bracket handoff, trailing abdomen, six linked gear shifts, curved train crossings and 97 browser checkpoints. The [implosion cut](../progress/2026-12-20-bridge-implosion.md) adds a timed charge and checks that the bike can move before the detailed textures arrive. The [final jump](../progress/2026-12-20-bridge-eclipse.md) adds a single shot for all eight rockets, a tail ejector, a 2.1-second struggle with four timed anchor failures and a scrolling breakdown. The replay checks contact between the moving feet, torn trusses and road shoulders. A reusable timeline, clip controls and handing control back to gameplay remain open.

Use [Pelagic](../../samples/Pelagic) as the small CPU skinning reference. Follow with a licensed humanoid rig and an uneven path for [The Expedition](11-showcases.md#showcase-checklist). Preserve headless access to any joint or root transform needed by the simulation.
