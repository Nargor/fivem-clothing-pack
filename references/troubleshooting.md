# Troubleshooting workflow

Symptoms sort into two very different buckets — figure out which one first, it determines where to
look.

## Bucket A: one specific garment is invisible/transparent, everything else on the ped is fine

This is the common case: you add a new torso/pants/etc., the slot count in the menu goes up
(proof the `.meta`/`.ymt` merged into the ped's variation data correctly), but selecting that slot
shows nothing, or shows through to whatever's underneath.

Check in this order — cheapest/most-likely first:

1. **`sv_maxclients` on this host.** See SKILL.md's "do this first" section. This was the actual
   root cause after an entire session chasing file-level bugs on this project — check it before
   anything else.
2. **`stream/` folder nesting.** `ls`/`find` the resource's `stream/` folder — every `.ydd`/`.ytd`/
   `.ymt` must be directly inside it, no subfolders. grzyClothTool's default export nests them
   under `stream/male/jbib/` or similar; FiveM's stream scanner silently ignores anything not at
   the top level, so the model/texture files never reach the client even though the `.ymt` (which
   usually does sit flat) loads fine and increments the count.
3. **`fxmanifest.lua`'s `data_file 'SHOP_PED_APPAREL_META_FILE'` target.** Must point at the
   `.meta` XML file. A real export was seen pointing it at `'stream/*.ymt'` instead — that's wrong,
   fix it to the `.meta` filename.
4. **Embedded texture name vs. shader expectation.** By far the most common *content* bug (as
   opposed to structural bug) — see `references/codewalker-toolkit.md` for the exact commands.
   The `.ydd`'s shader wants a specific texture name; the `.ytd`'s embedded name must match it
   exactly, and it frequently doesn't (assets get reused/renamed sloppily by whoever built the
   pack, e.g. a jacket texture file was found shipping with a teeth-texture's embedded name from
   an unrelated asset that got copy-pasted as a template). This looks completely normal in OpenIV
   and is only visible by actually reading the shader's texture parameter names.
5. **Texture validity (power-of-2 + mipmaps).** Also in `references/codewalker-toolkit.md`. Causes
   specifically a *transparent/see-through* look rather than fully invisible — the RAGE engine's
   streaming assumes power-of-2 dimensions and a full mip chain, and a texture missing either reads
   garbage data for whatever mip level the engine requests. Fixable only by re-exporting the source
   image correctly, not by patching the existing file.

### The control-test technique, if all of the above check out and it's still broken

Extract a **100% vanilla, unmodified** garment straight from the user's own game install via OpenIV
(steps: OpenIV → open the game path → Ctrl+F search e.g. `freemode_01^jbib_000_u.ydd` → export the
matched `.ydd`+`.ytd` pair), then package *that* through the exact same addon pipeline (fresh
unique dlc name, `ymtcli`-built `.ymt`, populated `.meta`, correct `fxmanifest.lua`). Vanilla assets
are guaranteed internally consistent (verified: shader name and embedded texture name always
matched exactly on every vanilla file checked this way) — if even a vanilla asset fails to render
through the pipeline, the problem is proven to be server/hosting-side, not anything about the
specific custom pack that started the investigation. This is what surfaced the `sv_maxclients`
cause on this project after every file-level possibility had been exhausted and fixed.

Retail game `.rpf` files are NG-encrypted and can't be opened by the bundled `CodeWalker.Core.dll`
directly (see `references/codewalker-toolkit.md`'s last section) — the OpenIV export step has to
happen via its GUI, everything downstream of that (renaming, packaging, patching) can be done
directly.

## Bucket B: the whole ped body is broken — missing torso/legs, floating disconnected pieces

This is a different failure mode from Bucket A and points somewhere else entirely: a mismatch
between the game build the server enforces (`sv_enforceGameBuild` in `server.cfg`) and whatever
game version the asset's skeleton/rig was authored against. Newer DLCs have occasionally extended
the ped skeleton; an asset exported against a newer skeleton than the server enforces can produce
exactly this look (bones don't map, parts of the mesh render broken/disconnected).

Check the current list of FiveM-supported builds (search `forum.cfx.re "list of all current
supported game build"` — new ones ship regularly, don't rely on a hardcoded list) and try setting
`sv_enforceGameBuild` to something recent rather than whatever legacy value is already there.
**Do not use this as a first guess for Bucket A symptoms** — on this project, cycling through many
different `sv_enforceGameBuild` values produced identical results every time for a Bucket-A-style
single-invisible-garment problem, because the real cause was unrelated (`sv_maxclients`). Reserve
this check specifically for the whole-body-broken symptom.

Changing `sv_enforceGameBuild` requires every connected player's game to be updated to at least
that build (Steam/Epic/Rockstar Launcher) or they won't be able to connect — flag this to the user
before changing it on a live server, it's disruptive to anyone not already updated.

## Replace mode: overwriting an existing numbered slot instead of adding a new one

Tested repeatedly on this project (multiple different packs, multiple different slot numbers,
byte-verified-correct files after fixing every Bucket-A issue above) and **never once got a custom
garment to actually replace a base-game freemode slot** — the vanilla item just kept showing. Addon
mode worked (or at least got much further) with the identical, fixed asset files. Set the user's
expectations accordingly if they specifically want to overwrite a number rather than add a new
slot: it may simply not be reliable for base freemode ped components with this server's setup, even
though it's a commonly-documented technique for other kinds of replacements (vehicles, weapons,
non-multiplayer peds). If attempting it anyway:
- Drop the dlc-name segment from filenames: `mp_m_freemode_01^jbib_010_u.ydd` (no
  `_dlcname` before the `^`), and no `.meta`/`.ymt`/`data_file` needed at all — just the stream
  files.
- Pick a drawable number that resource has genuinely never used before, even across earlier failed
  attempts. FiveM's client-side cache has been observed serving a stale cached copy when the exact
  same outer filename gets reused with different content between test iterations.
