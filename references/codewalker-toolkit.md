# Reading/writing .ydd and .ytd directly with CodeWalker.Core

`CodeWalker.Core.dll` (MIT-licensed, from the open-source CodeWalker project) is bundled at
`scripts/ymtcli/CodeWalker.Core.dll` alongside `SharpDX.Mathematics.dll` (a dependency). It reads
and writes the actual GTA5 RSC7-wrapped resource formats — this is the same library YMTEditor
uses internally. All the commands below are plain PowerShell using .NET reflection; no compilation
needed for read/inspect work (the `ymtcli.exe` CLI exists only because `.ymt` round-tripping needed
a compiled `out` parameter fix — `.ydd`/`.ytd` work fine straight from PowerShell).

First time using a freshly-copied DLL, unblock it (Windows flags anything that arrived via download
or copy from another machine, and .NET Framework refuses to load flagged assemblies):

```powershell
Get-ChildItem 'D:\server\fivem\.claude\skills\fivem-clothing-pack\scripts\ymtcli' | Unblock-File
```

Then in every script that follows:

```powershell
Add-Type -Path 'D:\server\fivem\.claude\skills\fivem-clothing-pack\scripts\ymtcli\SharpDX.Mathematics.dll'
$asm = [System.Reflection.Assembly]::LoadFrom('D:\server\fivem\.claude\skills\fivem-clothing-pack\scripts\ymtcli\CodeWalker.Core.dll')
```

## Check what texture name a .ydd's shader expects

This is the single most useful check — run it before trusting any clothing pack's textures.

```powershell
$ydd = New-Object CodeWalker.GameFiles.YddFile
$ydd.Load([System.IO.File]::ReadAllBytes('path\to\model.ydd'))
$shaders = $ydd.Drawables[0].ShaderGroup.Shaders.data_items
foreach ($sh in $shaders) {
  foreach ($p in $sh.ParametersList.Parameters) {
    if ($p.Data -ne $null -and $p.Data.GetType().Name -match 'Texture') {
      Write-Output "  $($p.Data.Name)"
    }
  }
}
```

You'll typically see the diffuse name repeated plus `givemechecker` (a built-in fallback/debug
texture, ignore it) and normal/spec map names (fine if those files are missing — the shader falls
back gracefully, only the diffuse match actually matters for basic visibility).

## Check what a .ytd's embedded texture is actually named

```powershell
$ytd = New-Object CodeWalker.GameFiles.YtdFile
$ytd.Load([System.IO.File]::ReadAllBytes('path\to\texture.ytd'))
$tex = $ytd.TextureDict.Textures.data_items[0]
Write-Output "Name=$($tex.Name) $($tex.Width)x$($tex.Height) levels=$($tex.Levels) format=$($tex.Format)"
```

Compare `$tex.Name` against what the shader expected above. **They must match exactly.** If they
don't, the garment will be invisible or wrong in-game — this is true even if the file opens and
looks fine in OpenIV's model viewer (OpenIV is lenient about within-dictionary name matching in a
way the actual game engine is not).

Also read off `Width`/`Height`/`Levels` here: dimensions must be power-of-2 (512/1024/2048/4096),
and `Levels` should be a full mip chain (>1, typically 8-11 for that size range). A texture with
`Levels=1` and/or non-power-of-2 dimensions renders transparent/corrupted in-game — this can't be
patched after the fact, it needs the source image re-exported correctly (resize to power-of-2,
enable "generate mipmaps" in whatever tool produces the `.ytd`).

## Patch a wrong embedded texture name (safe, doesn't touch pixel data)

Once you know the correct name (from the shader check above), fix it directly rather than asking
for a re-export — this only rewrites the name/hash metadata, the actual image data is untouched:

```powershell
$path = 'path\to\texture.ytd'
$ytd = New-Object CodeWalker.GameFiles.YtdFile
$ytd.Load([System.IO.File]::ReadAllBytes($path))
$tex = $ytd.TextureDict.Textures.data_items[0]

$correctName = "jbib_diff_001_a_uni"   # whatever the shader actually wants
$correctHash = [uint32][CodeWalker.GameFiles.XmlMeta]::GetHash($correctName)
$tex.Name = $correctName
$tex.NameHash = $correctHash
$ytd.TextureDict.Textures.data_items[0] = $tex
$ytd.TextureDict.TextureNameHashes.data_items[0] = $correctHash

# the dictionary's lookup cache also needs rebuilding
$d = $ytd.TextureDict.GetType().GetProperty('Dict').GetValue($ytd.TextureDict)
if ($d -ne $null) { $d.Clear(); $d.Add($correctHash, $tex) }

$saved = $ytd.Save()
[System.IO.File]::WriteAllBytes($path, $saved)

# always verify by reloading
$verify = New-Object CodeWalker.GameFiles.YtdFile
$verify.Load([System.IO.File]::ReadAllBytes($path))
Write-Output "verified: $($verify.TextureDict.Textures.data_items[0].Name)"
```

If a drawable has multiple texture variants (a/b/c...), every variant's `.ytd` should carry the
**same** embedded name (the one the shader wants) — the outer filename's `_a_`/`_b_`/`_c_` suffix
is what tells the game which physical file to bind for which `textureIndex`, not the internal name.
Patch each variant file the same way.

## Reading/writing .ymt (use the CLI, not raw reflection)

```
scripts\ymtcli\ymtcli.exe toxml   <in.ymt> [out.xml]
scripts\ymtcli\ymtcli.exe fromxml <in.xml> <out.ymt>
```

Round-trip is verified byte-identical on real files from this project. Edit the XML (drawable/
texture counts, texIds) with a normal text edit, then `fromxml` back. See
`references/meta-and-ymt-templates.md` for the XML structure and what each field means.

If you need to build the CLI again from scratch (e.g. porting to a machine without it), the source
is `scripts/ymtcli/YmtCli.cs` — compile with `csc.exe` (ships with .NET Framework at
`C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe` on Windows) referencing
`CodeWalker.Core.dll`, `SharpDX.Mathematics.dll`, `System.Xml.dll`, and `netstandard.dll` (also
under the same Framework64 folder — CodeWalker.Core targets .NET Standard 2.0). Copy both DLLs next
to the compiled `.exe` afterward — .NET Framework only probes the executable's own directory, not a
`lib/` subfolder, for dependencies.

## What this toolkit *can't* do: retail game files

Opening the actual shipped GTA5 `.rpf` archives (e.g. to extract a vanilla asset as a control test)
fails with a `NullReferenceException` inside `GTACrypto.GetNGKey` — the retail files are NG-
encrypted and this redistributed `CodeWalker.Core.dll` doesn't carry Rockstar's key tables (by
design; the full CodeWalker/OpenIV applications derive them from the user's own legitimately-owned
game executable at runtime, which isn't something worth reimplementing here). For that specific
need, use OpenIV's GUI (`C:\Users\tomdi\AppData\Local\New Technology Studio\Apps\OpenIV\`) to
export the files, then hand off to this toolkit for everything after.
