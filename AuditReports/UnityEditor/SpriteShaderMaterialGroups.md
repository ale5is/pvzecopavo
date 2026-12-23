# Sprite shader/material groups

## Ownership

- `AMaterial_P2Lit` → `LitPlantShader`: plant sprites and plant/vegetative layers inside hybrid zombie prefabs. Keeps the URP 2D lighting, masks, eye texture and normal-map passes.
- `AMaterialBaseLit` → `LitBaseShaderRadians`: zombie body sprites (excluding the special overlays below) and other base animated sprites. Uses the direct-radian angle contract without changing the plant shader.
- `Sprite-Lit-Default`: the hybrid zombies' `Zombie_seaweed_*` and `Zombie_Flag*` overlays remain in their own default URP 2D-lit material group.
- `AMaterial_P2Lit2` → `LitPlantShader2`: the special 3D-rotated plant layers in `GloomShroom` and `SplitPea`.
- `CollectibleSunLitRadians` → `LitPlantShader2`: the collectible sun's three layers retain 3D radian animation and the URP 2D passes required by its `Light2D`.
- Coins remain on their dedicated `LitBaseShaderRadians` material and do not share the plant/sun materials.

## Hybrid prefab checks

- `SunflowerZombie`: 20 `SUNFLOWER_*` SpriteRenderers use `AMaterial_P2Lit`, 20 zombie body renderers use `AMaterialBaseLit`, and 6 seaweed/flag overlays use `Sprite-Lit-Default`.
- `CabbagepultZombie`: 18 `CABBAGEPULT_*`/`PEASHOOTER_*` SpriteRenderers use `AMaterial_P2Lit`, 20 zombie body renderers use `AMaterialBaseLit`, and 6 seaweed/flag overlays use `Sprite-Lit-Default`.
- Each checked SpriteRenderer has exactly one material assignment in `m_Materials`; the plant, zombie body and special overlay groups do not overwrite each other.

## Validation

- Unity Editor batch audit: `LitPlantShader2` compiled without shader errors; the collectible Sun prefab retained its three dedicated material assignments, `Sun`, `Light2D`, `Animator`, and `SUN3` radian rotation curves.
- `ProjectAuditRunner.RunBatch`: exit code 0; the project asset/reference audit completed.
- Static regression tests: `Tools/test_collectible_sun_material.py` and `Tools/test_sprite_shader_material_groups.py`; these are included in `.github/workflows/pvz-static-audit.yml`.
- Visual confirmation of the Sun is still pending: the Unity GUI session opened the temporary preview scene, but its viewport stayed blank. No visual pass or full game build is claimed.
