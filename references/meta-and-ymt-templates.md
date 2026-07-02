# .meta and .ymt templates

## ShopPedApparel .meta

This is the XML file registered via `data_file 'SHOP_PED_APPAREL_META_FILE'`. Component 3-letter
codes and their index: `head`=0, `berd`=1, `hair`=2, `uppr`=3, `lowr`=4, `hand`=5, `feet`=6,
`teef`=7, `accs`=8, `task`=9, `decl`=10, `jbib`=11. In this project's ESX skinchanger, "Torso"
in the menu maps to `PV_COMP_JBIB` (11) — confirm against the specific skinchanger's config if
working on a different framework, since the menu label ↔ component mapping is framework-defined,
not a GTA5 constant.

```xml
<?xml version="1.0" encoding="UTF-8"?>
<ShopPedApparel>
	<pedName>mp_m_freemode_01</pedName>
	<dlcName>mypack</dlcName>
	<fullDlcName>mp_m_freemode_01_mypack</fullDlcName>
	<eCharacter>SCR_CHAR_MULTIPLAYER</eCharacter>
	<creatureMetaData>MP_CreatureMetadata_mypack</creatureMetaData>
	<pedOutfits>
	</pedOutfits>
	<pedComponents>
		<Item>
			<lockHash>0</lockHash>
			<cost value="0"/>
			<textLabel />
			<uniqueNameHash>CLO_MYPACK_JBIB_0_0</uniqueNameHash>
			<eShopEnum>CLO_SHOP_NONE</eShopEnum>
			<locate value="-99" />
			<scriptSaveData value="0" />
			<restrictionTags>
			</restrictionTags>
			<forcedComponents />
			<variantComponents />
			<drawableIndex value="0" />
			<localDrawableIndex value="0" />
			<eCompType>PV_COMP_JBIB</eCompType>
			<textureIndex value="0" />
			<isInOutfit value="false" />
		</Item>
		<!-- one <Item> per drawable+textureIndex combination; copy the block above,
		     bump drawableIndex/localDrawableIndex for a new garment, or textureIndex
		     for an additional color of the same garment -->
	</pedComponents>
	<pedProps>
	</pedProps>
</ShopPedApparel>
```

Notes learned the hard way:
- Use `mp_f_freemode_01` / `SCR_CHAR_MULTIPLAYER_F` for the female ped.
- `<dlcName>`/`<fullDlcName>` must be unique across every resource simultaneously ensured on the
  server — two resources both claiming `fullDlcName = mp_m_freemode_01_tomson` will collide. If
  iterating on the same pack under a new folder name, give it a distinct dlc name too, or retire
  the old resource first.
- An empty `<pedComponents>` (some export tools, e.g. grzyClothTool, ship it empty by default) has
  *not* reliably blocked the drawable count from incrementing via natives in testing here — but
  populate it anyway to match the documented format and cover any script/UI that does read it.

## CPedVariationInfo .ymt (creature metadata)

Build/inspect this as XML via `ymtcli` rather than editing binary — see
`references/codewalker-toolkit.md`. This is the XML CodeWalker round-trips (verified byte-identical
against real files from this project):

```xml
<?xml version="1.0" encoding="UTF-8"?>
<CPedVariationInfo name="mypack">
 <bHasTexVariations value="true" />
 <bHasDrawblVariations value="true" />
 <bHasLowLODs value="false" />
 <bIsSuperLOD value="false" />
 <availComp>255 255 255 255 255 255 255 255 255 255 255 0</availComp>
 <aComponentData3 itemType="CPVComponentData">
  <Item>
   <numAvailTex value="2" />
   <aDrawblData3 itemType="CPVDrawblData">
    <Item>
     <propMask value="1" />
     <numAlternatives value="0" />
     <aTexData itemType="CPVTextureData">
      <Item>
       <texId value="0" />
       <distribution value="255" />
      </Item>
      <Item>
       <texId value="1" />
       <distribution value="255" />
      </Item>
     </aTexData>
     <clothData>
      <ownsCloth value="false" />
     </clothData>
    </Item>
   </aDrawblData3>
  </Item>
 </aComponentData3>
 <aSelectionSets itemType="CPedSelectionSet" />
 <compInfos itemType="CComponentInfo">
  <Item>
   <hash_2FD08CEF>none</hash_2FD08CEF>
   <hash_FC507D28>none</hash_FC507D28>
   <hash_07AE529D>0 0 0 0 0</hash_07AE529D>
   <flags value="0" />
   <inclusions>0</inclusions>
   <exclusions>0</exclusions>
   <hash_6032815C>PV_COMP_HEAD</hash_6032815C>
   <hash_7E103C8B value="0" />
   <hash_D12F579D value="11" />
   <hash_FA1F27BF value="0" />
  </Item>
 </compInfos>
 <propInfo>
  <numAvailProps value="0" />
  <aPropMetaData itemType="CPedPropMetaData" />
  <aAnchors itemType="CAnchorProps" />
 </propInfo>
 <dlcName>hash_00000000</dlcName>
</CPedVariationInfo>
```

Field notes:
- **`availComp`**: 12 numbers, one per component index (see mapping above). `255` = component
  unused. Any other value is the index into `aComponentData3` that holds this component's data
  — e.g. if `jbib` (index 11) = `0`, then `aComponentData3[0]` is the jbib entry.
- **`numAvailTex`**: how many textures this drawable has (must match the number of `.ytd` variant
  files, and the number of `<Item>` entries inside `aTexData`).
- **`aTexData` → `texId`**: sequential per texture variant — first texture `texId=0`, second
  `texId=1`, etc. (a real grzyClothTool-generated `.ymt` was seen shipping `texId=0` for *both*
  entries when there were 2 textures — that's a bug, fix it to `0, 1, 2...` when hand-building).
- **`compInfos` → `hash_D12F579D`**: the actual component index (11 for jbib, 4 for lowr, etc.).
  `hash_6032815C` showing `PV_COMP_HEAD` on every entry regardless of the real component is normal
  — that's the tool's default/placeholder value for that particular field, not a bug (confirmed by
  comparing against a working reference pack that behaved the same way).
- **`<dlcName>` at the bottom** is a hash placeholder, not the human-readable name — leave as
  `hash_00000000` unless you have a specific reason to change it.
