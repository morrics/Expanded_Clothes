# Expanded Clothes — Fork Changelog

## 2026-12-08 — Configurable Dirtiness, Sweat, and Heat

This entry documents the feature work on the `develop` branch after base commit `d818320`. This fork proposes an extension to the original author's functionality: selected gameplay parameters can be adjusted dynamically through MSCLoader, while the original gameplay behavior is preserved at the default slider positions.

### AI disclosure

This feature work and this changelog were developed with AI assistance through Copilot. The exact model name and version were not recorded in the repository or available session metadata, so no specific model is attributed. The source changes should be reviewed and tested in-game by a maintainer.

### Settings UI and value mapping

- Added a visible, collapsible **Dirtiness and Sweat** section in `Mod_Settings`. Its header is explicitly visible by default; this corrects the earlier configuration that hid it.
- Added sliders for sweat thresholds, sweat-based clothing transfer, body/clothing dirt transfer, sweat-based body dirt accumulation, and clothing-related heat contributions.
- All sliders use a normalized position from `0` to `100`, with position `50` as the original/default value. Mapping is piecewise linear around the default:
  - `0–50`: interpolate from the minimum to the default.
  - `50–100`: interpolate from the default to the maximum.
- Added a reset button covering the new sliders. MSCLoader persists their selected positions.
- The minimum and maximum body-sweat rates are constrained so `max >= min`. When the two sliders cross, the slider that was not just moved is adjusted.
- Shortened labels to fit MSCLoader's single-line layout. Each slider also displays its current effective game value.

### Slider IDs, ranges, and defaults

Rates are expressed in units per second on the game's `0–100` dirtiness scale.

| Setting ID | Runtime value range | Default at position 50 |
|---|---:|---:|
| `dirt_global_rate` | `0–0.111111` units/s | `0.055556` units/s |
| `dirt_clothes_sweat_threshold` | `0–100` sweat units | `20` |
| `dirt_clothes_sweat_multiplier` | `1×–100×` | `10×` |
| `dirt_body_sweat_threshold` | `0–100` sweat units | `20` |
| `dirt_clothes_from_body_rate` | `0–0.111111` units/s | `0.055556` units/s |
| `dirt_body_from_clothes_rate` | `0–0.111111` units/s | `0.055556` units/s |
| `dirt_body_sweat_min_rate` | `0–0.04` units/s | `0.02` units/s |
| `dirt_body_sweat_max_rate` | `0–0.16` units/s | `0.08` units/s |
| `dirt_heat_jacket` | `0–1` | `0.5` |
| `dirt_heat_coverall` | `0–3.6` | `1.8` |
| `dirt_heat_no_clothes` | `0–0.05` | `0.025` |
| `dirt_heat_dirty_multiplier` | `0–1` | `0.4` |

### Runtime behavior

The settings are registered and converted to game values in [Expanded_Clothes.cs](./Expanded_Clothes.cs), then consumed by [Dirty.cs](./Dirty.cs):

- Body-to-clothing transfer uses its configured base rate. Above the clothing sweat threshold, that rate is multiplied by the configured sweat multiplier. A multiplier of `1×` means no extra acceleration; it does not disable transfer.
- Clothing-to-body transfer uses its own rate and is not affected by the sweat multiplier.
- Sweat-based body dirt accumulation interpolates between the configured minimum and maximum rates from the body sweat threshold to sweat level `100`. A threshold of `100` disables this effect because the condition is `sweat > threshold`.
- Heat calculation selects the configured jacket, coverall, or no-clothing base contribution. It multiplies that base by a factor interpolated from `1.0` at zero dirtiness to the configured dirty-clothing multiplier at dirtiness `100`, then assigns the result to `BodyheatAdd`.
- Dirtiness values remain clamped to `0–100`; rate calculations continue to use `Time.deltaTime`.
- Zero is allowed for rates, thresholds, and heat contributions where it has a defined meaning. The sweat-to-clothing multiplier has a minimum of `1×` so the base transfer is not accidentally disabled.

### Global dirtiness-rate control

- The first slider, `dirt_global_rate`, sets a reference rate from `0` to twice the original `100 / 1800` rate. Its multiplier is calculated relative to that original rate, so positions `0`, `50`, and `100` correspond to `0×`, `1×`, and `2×`.
- The multiplier scales the four configured dirt-accumulation rates: body-to-clothing transfer, clothing-to-body transfer, and the minimum/maximum body-sweat rates. The heat settings, sweat thresholds, and sweat multiplier are not scaled.
- `Dirty.LateUpdate` compares the current `PlayerDirtiness` with the previous frame's value. It scales the **net positive frame-to-frame change**, then clamps the result to `0–100`. This affects positive changes from both the game and the mod; decreases are not scaled. It is not source-specific, so increases and decreases occurring in the same frame are treated as one net change.
- Slider labels for rates marked as globally scaled show the effective rate after applying the global multiplier.

### Implementation notes and repository contents

- The slider model and its Unity UI control can become unsynchronized when settings are reset or adjusted programmatically. `Expanded_Clothes.cs` uses reflection to update MSCLoader's private UI binding, avoiding a direct compile-time dependency on the Unity UI control type.
- The existing setting IDs were retained; the global slider uses the new ID `dirt_global_rate`.
- The project targets .NET Framework 3.5. The built mod is kept at [Builds/Expanded Clothes.dll](<./Builds/Expanded Clothes.dll>).
- `Examples/` contained reference mod binaries/configuration used during implementation, not runtime dependencies, and has been removed. The completed internal `TODO.md` checklist has also been removed; this changelog records the resulting behavior.

The implementation was built and the compiled DLL is present in `Builds`. The `PlayerDirtiness` `LateUpdate` behavior has not been independently verified in a live game as part of this changelog update.
