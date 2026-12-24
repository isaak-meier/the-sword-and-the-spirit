# Changelog

## Unreleased

First run in Unity 6000.7.1f1 on an M1 MacBook Air, 2026-12-23.

### Added
- The mage, first try: Tab switches to her. First person, floating high above the arena, spell book in the left hand, right hand casting
- Three spells: a star that does damage, a stone that rises from the floor and blocks or launches, a spirit that fights by itself
- Super jump: charge it from guard with Space, steer and glide in the air, land with a shockwave
- Left click plays a three-strike combo: down, back across, then a heavier overhead
- Real footsteps: planted feet stay put, the body dips, sways and leans, and each cut steps in
- Footstep sounds
- Painted daylight stage: sky, stone arena, banners, cel shading, glow
- The swordsman as a real 3D figure, with cloth scarf and sash
- Slash trails, sparks, flashes and dust
- Tests for cut timing, reach, parrying and repeatability

### Fixed
- The floor no longer has a visible edge from high up
- The scarf and sash no longer thrash at high frame rates or flip over when moving sideways
- The daylight scene opened empty, because the art list was lost while the scene was being created
- Background rocks no longer hide the sky

### Changed
- Moved from a grey-box prototype to a full project on Unity's Universal Render Pipeline
- Work continues in Unity; the Unreal copy stays in the history

## Prototype, 2026-12-23

- Movement, three cuts, guard, parry and a sandbag, built in Unity and Unreal to compare feel
