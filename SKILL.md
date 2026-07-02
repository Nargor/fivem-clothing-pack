---
name: fivem-clothing-pack
description: Build, fix, and debug FiveM addon ped clothing packs for ESX (mp_m_freemode_01 / mp_f_freemode_01) — meta/ymt/ydd/ytd structure, addon vs replace mode, and why a garment registers (slot count goes up) but renders invisible/transparent in-game. Use this whenever the user mentions clothing packs, addon clothes, EUP, grzyClothTool, YMTEditor, torso/pants slot numbers not showing up, "ชุดหาย"/"ชุดโปร่งใส" (clothing missing/transparent), or wants to inspect/patch a .ymt, .ydd, or .ytd file directly instead of using a GUI tool.
---

# FiveM Addon Clothing Packs

This skill captures a full debugging pass through a real broken clothing pack on this server (`D:\server\fivem`). Almost every "clothing doesn't show" report has one of a small number of causes — check them in order rather than re-deriving the file format from scratch each time.

## Do this first: check the hosting cap

**Before touching any file**, check `sv_maxclients` in `D:\server\fivem\txData\ESXLegacy_431993.base\server.cfg`. This server is hosted on Element Club, whose free tier silently refuses to stream custom assets to clients if `sv_maxclients` is set above **10** without a paid subscription — the resource still starts, component counts still increment via natives, but the garment renders invisible. This exact symptom cost an entire session of file-level debugging before the real cause was found. If it's above 10 and the user isn't on a paid plan, that's the fix — don't go further down this list.

## The two ways to add clothing

**Addon mode** (new slot appended to the end of the list) is the reliable, documented method — use this by default. **Replace mode** (overwriting an existing vanilla slot number) has been unreliable in testing on this project even with byte-perfect files; only attempt it if the user specifically wants to overwrite a numbered slot, and set expectations that it may simply not take effect for base freemode ped slots.

### Addon mode file layout

```
my_pack/
├── fxmanifest.lua
├── mp_m_freemode_01_mypack.meta      (ShopPedApparel XML)
└── stream/                            (MUST be flat, no subfolders)
    ├── mp_m_freemode_01_mypack.ymt    (CPedVariationInfo)
    ├── mp_m_freemode_01_mypack^jbib_000_u.ydd
    ├── mp_m_freemode_01_mypack^jbib_diff_000_a_uni.ytd
    └── ...
```

Naming pattern: outer files are `<pedname>_<dlcname>^<comp>_<drawable#>_<u|r>.ydd` and `<pedname>_<dlcname>^<comp>_diff_<drawable#>_<letter>_<variant>.ytd`. Component 3-letter codes: `head, berd, hair, uppr, lowr, hand, feet, teef, accs, task, decl, jbib` (indices 0-11; `jbib`=11 is the outer torso/jacket layer players usually mean by "torso").

**`stream/` must be flat.** FiveM's automatic stream-folder scanner only picks up files directly inside `stream/`, not `stream/male/jbib/`. grzyClothTool's default export puts files in nested folders — always flatten before deploying. This alone explains "slot count went up but nothing shows."

**fxmanifest.lua** must point `data_file 'SHOP_PED_APPAREL_META_FILE'` at the actual `.meta` XML file, never at a glob like `'stream/*.ymt'` (seen shipped broken this way by a real grzyClothTool export):

```lua
fx_version 'cerulean'
game 'gta5'
files { 'mp_m_freemode_01_mypack.meta' }
data_file 'SHOP_PED_APPAREL_META_FILE' 'mp_m_freemode_01_mypack.meta'
```

**The `.meta` file** needs `<pedComponents>` populated with one `<Item>` per drawable+texture combination. Full field reference and a fillable template are in `references/meta-and-ymt-templates.md`.

**The `.ymt`** (creature metadata, referenced by `<creatureMetaData>` in the meta) carries the actual `CPedVariationInfo` — `availComp`, `aComponentData3` (texture count + texIds per drawable), `compInfos`. Never hand-edit this binary; build/inspect it as XML with the bundled `ymtcli` tool (see below) and let CodeWalker serialize it.

Addon items always append to the **end** of the existing list in the ESX skinchanger menu — tell the user to check the highest number, not scroll from the start.

## Reading and writing binary GTA5 files directly

Don't ask the user to open YMTEditor/OpenIV for something you can do yourself — this project has a working toolchain for it, built once so it doesn't need re-deriving. See `references/codewalker-toolkit.md` for full API details; the short version:

- **`.ymt` ↔ XML**: use the bundled CLI — `scripts/ymtcli/ymtcli.exe toxml <in.ymt> [out.xml]` and `ymtcli.exe fromxml <in.xml> <out.ymt>`. Round-trips byte-for-byte; safe to inspect and rebuild.
- **`.ydd` / `.ytd` inspection and patching** (checking shader texture names, embedded texture names, dimensions, mip levels, or patching a wrong embedded name) isn't wrapped in a CLI yet — do it via PowerShell reflection loading the same `CodeWalker.Core.dll` bundled in `scripts/ymtcli/`. Full worked commands (load, inspect, patch-and-save, verify) are in `references/codewalker-toolkit.md`.

Both DLLs need `Unblock-File` run once if freshly copied/downloaded (Windows marks them as from the internet and .NET refuses to load them otherwise).

## Why a garment "registers but doesn't render" — check in this order

This is the most common failure mode: the slot count goes up (proving the ymt/meta merged correctly) but the character shows nothing, or shows transparent, at that slot. Two causes account for nearly every case seen on this project:

1. **Embedded texture name mismatch** (by far the most common). The game looks up textures by a name *hash baked inside the `.ytd`*, not by the filename. The `.ydd`'s shader can expect a completely different name than the outer filename suggests — e.g. a file named `..._000_a_uni.ytd` whose shader actually wants `jbib_diff_001_a_uni`. This will look completely fine in OpenIV (which is lenient about matching) and still be invisible in-game. Always cross-check the `.ydd`'s expected texture name(s) against what's actually embedded in each candidate `.ytd` before assuming the pack is correct.
2. **Invalid texture (not power-of-2, or missing mipmaps)**. GTA5 textures must be 512/1024/2048/4096 dimensions with a full mip chain (`Levels` > 1, typically 8-11 for that size range). A texture exported as e.g. 2000×2000 with only 1 mip level renders transparent/corrupted. This can only be fixed by re-exporting the source image at a correct size with mipmap generation enabled — it's not something to binary-patch.

Full diagnostic walkthrough (including the "extract a 100% vanilla asset from the game as a control test" technique, and the game-build-mismatch symptom which looks different — whole body broken, not just one invisible garment) is in `references/troubleshooting.md`.

## Existing tools on this machine

- `D:\Downloads\FiveM\63b61d-1.4.1_YMTEditor\1.4.1_YMTEditor\YMTEditor.exe` — GUI ymt editor the user already has. Fine for the user to build new drawable/texture entries visually; you can inspect/verify/patch what it produces with `ymtcli`/CodeWalker faster than describing GUI steps.
- `C:\Users\tomdi\AppData\Local\New Technology Studio\Apps\OpenIV\` — GUI archive browser, needed to extract assets from the actual encrypted retail game RPFs (game install: `D:\SteamLibrary\steamapps\common\Grand Theft Auto V`). CodeWalker.Core as bundled here can't decrypt retail RPFs (no NG keys) — extraction from the live game has to go through OpenIV's GUI, everything after that (packaging, patching, verifying) doesn't.
