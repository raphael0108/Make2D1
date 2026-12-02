# Make2D1 Complete Production Asset Pack — Unity Guide

## Source integrity
- The two supplied reference sheets are copied unchanged to `00_Source_References`.
- Every category atlas is a crop from one of those two reference sheets.
- No reference art has been silently replaced.

## Frame naming
Use `Group_Asset_Animation_F##.png` for individually exported frames.
Example: `PLR_Common_White_Idle_F00.png`, `GACHA_Machine_Shake_F03.png`.
Frame numbering is zero-based. The CSV/JSON manifest lists frame ranges as `00-05`.
The current source images are overview/reference sheets, not clean isolated production sprites. Therefore the per-group PNGs are categorized reference atlases; the frame ranges and clip names are an implementation map, not a claim that every frame has already been cut out.

## Suggested Unity import
- Texture Type: Sprite (2D and UI) for UI; Sprite (2D) for world sprites.
- Sprite Mode: Multiple for atlases, Single for already isolated sprites.
- Filter Mode: Point (no filter).
- Compression: None.
- Mip Maps: Off.
- Pixels Per Unit: choose a project-wide scale. For 16x16 world sprites, 16 PPU is a simple 1 pixel = 1 unit convention; if your player is drawn at 16x16 pixels but occupies a larger world size, set PPU consistently across all world sprites.
- Sprite Editor: slice using manual rectangles or grid by cell size only after source art has been cleaned to a true pixel grid.
- Pivot: player/enemy bottom-center; floating pickups center; UI center; portals/checkpoints bottom-center.
- UI Canvas: use Canvas Scaler (Scale With Screen Size), preserve aspect ratio.

## Animator / clip defaults
- Player Idle: loop, 8 FPS.
- Player Jump: non-loop, 10 FPS; trigger on launch.
- Player Land: non-loop, 12 FPS; trigger on ground contact then return to Idle.
- Enemy Idle: loop, 6 FPS.
- Enemy ApproachJumpAttack: non-loop, 10 FPS; trigger when player enters aggro radius.
- Boss attacks: use Telegraph -> Attack -> Recovery. Telegraph clips must finish before hitbox/projectile activation.
- UI button state changes are generally driven by Unity Selectable transitions (Normal/Highlighted/Pressed/Disabled); add Animator only for animated scale/glow.
- HUD heart loss should be event-driven by health change; don't animate the heart count by guessing.
- Gacha: Idle -> Shake -> Spin -> Eject -> Open -> Reveal rarity -> Result. Legendary reveal can use a longer VFX/sound cue.
- Portal: Idle -> Charge -> Open -> Close; checkpoint: Idle -> Activate -> Saved -> Respawn.

## Important production caveat
The two reference sheets do not contain clean transparent individual frames for every animation listed. Where the manifest says "additional frames required", draw or generate those frames before treating the clip as production-ready. Do not stretch a static illustration into a fake animation. The reference atlas and manifest provide the complete organization and implementation checklist.
