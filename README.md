# Project Bastion

Project Bastion is an original 3D grid-based tower-defense vertical slice inspired by the strategic structure of Arknights. It is a portfolio project focused on Unity client engineering rather than a recreation of Arknights content or presentation.

## Status

Design approved. Implementation planning is the next stage.

## Target

- Unity `2022.3.57f1c2`
- Universal Render Pipeline `14.0.11`
- Windows PC, 16:9, 60 FPS target
- 8-10 weeks at 15-20 hours per week

## Planned Highlights

- 30 Hz fixed-step combat simulation
- Grid deployment, directional ranges and capacity-based blocking
- Stable multi-stage targeting and layered damage resolution
- Six original agents, six enemy archetypes and three missions
- Data-driven level, path and wave authoring
- UI Toolkit level editor with preflight validation
- EditMode and PlayMode test coverage
- Restricted Lua skill scripting with local development reload
- Local command replay and optional lightweight REST replay sharing
- URP low-poly industrial presentation

## Documentation

- [Approved design specification](docs/superpowers/specs/2026-07-24-project-bastion-design.md)

## Progress Policy

Progress is committed and pushed at verified milestones. Generated Unity folders, local caches, builds, secrets and local database files are excluded from version control.

## Legal Notice

This project does not use Arknights characters, names, art, audio, UI assets, maps or story content. Third-party assets must have documented redistribution and commercial-use permissions.
