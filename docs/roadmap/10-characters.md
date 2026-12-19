# Characters, physics and gameplay systems

[Roadmap](../roadmap.md#high-end-3d) · [Current animation](../animation.md) · [Worlds and physics](03-worlds.md) · [Audio](../audio.md) · [Showcases](11-showcases.md)

**Goal.** A character can climb, carry equipment, respond to an impact and navigate a changing environment. Test motion and contact in gameplay, close-ups and crowds. Evaluate established open-source physics and navigation libraries against licensing, replay behavior, CPU-only deployment, target support and measured cost.

## Character animation

- [x] `ANIM-01` Support multi-mesh rigs, GPU skinning and animated bounds. Compare positions, normals and silhouettes with the CPU reference at known poses. Measure hundreds of independently animated characters, including culling, uploads, memory and pose cost. [Evidence](../../tests/skinning-smoke.cs)
- [ ] `ANIM-02` Author animation state machines, directional blend spaces and layered masks. Walk, run, crouch, jump and reload while turning. Inspect foot sliding and transition continuity, including after a replay seek.
- [ ] `ANIM-03` Retarget clips between skeletons of different proportions. Apply root motion with collision constraints, verify distance and foot contact, and keep gameplay movement reproducible without drawing.
- [ ] `ANIM-04` Evaluate motion matching against authored transitions on stops, pivots and changes of direction. Record pose discontinuities, planted-foot drift, search cost and memory.
- [ ] `ANIM-05` Support full-body inverse kinematics and foot placement. Solve steps, uneven ground, ladders and two-handed interactions. Report contact errors and handle unreachable targets smoothly.
- [ ] `ANIM-06` Import morph targets for facial animation and customization. Blend expressions with skeletal motion and synchronize dialogue mouth shapes. Check close-ups, normals, bounds and replay timing.
- [ ] `ANIM-07` Blend animation into ragdoll physics on impact and recover to a valid standing pose. Test stairs, interrupted recovery and separation of authoritative contacts from cosmetic motion.
- [ ] `ANIM-08` Simulate cloth for coats and flags with wind, attachments and collision. Verify stable behavior during teleport, pause, replay seek and transitions to cheaper distant representations.
- [ ] `ANIM-09` Render hair, fur and skin with appropriate shadows, transparency and subsurface scattering. Review a moving portrait in front light and backlight, then compare close and distant quality costs.

## Physics and traversal

- [ ] `PHYS-01` Exercise convex and compound rigid bodies, stacks, sleeping, continuous collision detection and high-speed impacts. Record penetration, tunneling, settling, reproducibility and CPU cost on each supported runtime.
- [ ] `PHYS-02` Add hinges, springs, ropes and joint limits. Run a suspended load and swinging door through stress, breakage and recovery. Bound drift and verify saved constraints restore correctly.
- [ ] `PHYS-03` Fracture a structure and remove supporting elements. Update structural integrity, colliders, debris, shadow casters, navigation and lighting. Verify persistent damage after streaming out and back.
- [ ] `PHYS-04` Drive a wheeled vehicle over uneven terrain. Measure traction, braking, suspension travel and body contacts, then replay the same controls at different render rates.
- [ ] `PHYS-05` Extend the character controller to climbing, mantling, ledges and interrupted traversal. Repeat successful, blocked and cancelled attempts against moving obstacles. Compare headless outcomes with animation contacts.

## AI, sound and camera direction

- [ ] `AI-01` Build navigation meshes with local updates, dynamic obstacles and crowd avoidance. Open a shortcut by breaking a wall, close the original route and verify agents reroute without crossing remaining geometry.
- [ ] `AI-02` Expose behavior trees, perception and decision traces. Have a guard investigate a noise, lose sight behind a wall and resume a patrol. Inspect the observation and rule behind each transition on replay.
- [ ] `AUDIO-01` Stream music, dialogue and environmental sound within bounded buffers. Walk between outdoors and a reverberant room, then open a door. Check occlusion, attenuation, transitions, underruns and silent headless execution.
- [ ] `CAM-01` Provide reusable camera rigs, follow and aim constraints, collision avoidance, blends and cuts. Orbit in a tight doorway and check for clipping, jitter and stale temporal history.
- [ ] `CAM-02` Sequence shots, character clips, sound, lighting and effects on a cinematic timeline. Seek, skip, resume and return control to the player. Compare sync, event order and gameplay state with uninterrupted playback.

Use [Pelagic](../../samples/Pelagic) as the small CPU skinning reference. Follow with a licensed humanoid rig and an uneven path for [The Expedition](11-showcases.md#showcase-checklist). Preserve headless access to any joint or root transform needed by the simulation.
