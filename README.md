# Civilization: Antiquity — 3D Merchant Vertical Slice

A standalone playable 3D third-person Bronze Age trade vertical slice built alongside **Civilization: Antiquity (v1.4.1 b1443)** without modifying `WorldScene.unity`, `ProjectSettings` release version/build settings, or existing release APKs.

---

## Build Locations

- **Windows PC (x64 Mono)**: `build/merchant_vertical_slice/Windows/CivilizationAntiquityMerchant.exe`
- **Android (ARM64 IL2CPP, ASTC, OpenGLES3)**: `build/merchant_vertical_slice/Android/CivilizationAntiquity-MerchantSlice.apk`
- **Scene**: `Assets/Scenes/MerchantVerticalSlice.unity`

---

## Mission: The Merchant's Journey

Starting Treasury: **200 Deben** | Starting Location: **Thebes South Settlement**

1. **Speak to the Thebes Merchant**: Walk to the market stall (`[Gold Marker]`) and press **E** (or tap **USE**).
2. **Buy Grain & Timber**: Purchase **Emmer Grain** (12d) and **Cedar Timber** (20d) — or click the quick starter bundle (`2 Grain + 2 Timber = 64d`) — and optionally **Copper Ingots** (34d).
3. **Load & Drive the Ox-Cart**: Approach the Ox-Cart east of the plaza, press **E** (**USE**) to load cargo from your satchel onto the cart, press **F** (**BOARD**) to mount the cart, and follow the stone trade road east to **Thebes Harbor**.
4. **Transfer Cargo & Board the Nile Felucca**: Dismount (`E` / `F` / **BOARD**), interact with the Harbor Master (`E` / **USE**) to transfer cargo from the cart into the Nile Boat hold, then board the Nile Cargo Boat (`E` / `F` / **BOARD**).
5. **Sail North Up the Nile**: Navigate north along the Nile channel (`[x: 42..98, z: 112..276]`) toward the glowing Memphis Harbor docking zone beside **Memphis Northern Pier** (`"Approaching Memphis Dock"` alerts when near).
6. **Dock, Unload & Sell**: Sail anywhere inside the glowing 28m × 36m Memphis Harbor arrival zone (`x: 41..69`, `z: 247..283`) to trigger arrival automatically, disembark (`E` / `F` / **BOARD**), unload cargo onto Memphis Pier (`E` / **USE**), then walk to the **Memphis Market Buyer** and sell your cargo (`Grain 22d`, `Timber 38d`, `Copper 54d`) plus receive a **+50 Deben** exact-once completion bonus.

---

## Controls

### Windows PC
- **Move / Drive Cart / Sail Boat**: `W A S D` or Arrow Keys
- **Sprint (On Foot)**: `Left Shift`
- **Camera Orbit**: Hold **Right Mouse Button** and drag
- **Interact / Trade / Unload / Exit Vehicle**: `E`
- **Board / Dismount Nearest Vehicle**: `F`
- **Vehicle Brake**: `Space`
- **Pause / Help / Audio Mute / Restart**: `Esc` or click top-right **MENU**

### Android Touch
- **Move (On Foot)**: Bottom-left **Virtual Joystick** (push to edge to run)
- **Drive Cart / Sail Boat**: Bottom-left **< LEFT / RIGHT >** steering pedals and bottom-right **GO / SAIL** & **REV** pedals
- **Camera Orbit**: Drag anywhere on the right half of the screen
- **Interact / Trade / Transfer**: **USE** button
- **Board / Exit Vehicle**: **BOARD** button
- **Pause / Audio Mute / Restart**: Top-right **MENU** button

*(Touch controls can also be toggled in the **MENU** modal on PC.)*

---

## Curated CC0 Audio Credits

All legacy procedural audio synthesis was removed from runtime playback and replaced with curated CC0 Public Domain audio assets stored in `Assets/Resources/Audio/` (documented in full in `Assets/Resources/Audio/ATTRIBUTION_AND_LICENSES.txt`):
- Egyptian background music (*Egyptian Meditation Music*, *Hidden Temple*, *Desert Run / Drum Theme* — OpenGameArt CC0)
- Environmental loops (*Vistula River Flow*, *Windy Ambient Noise*, *Bird Chirping*, *Crowd Ambience* — OpenGameArt CC0)
- Foley & UI (*Fantozzi's Sand & Stone Footsteps*, *Kenney 50 RPG Sounds*, *Kenney Interface Sounds*, *100 CC0 SFX v2* — CC0)

---

## Known Limitations

- **Single Vertical Slice Economy**: Uses isolated `MerchantTradeSession` pricing in Thebes and Memphis rather than mutating the grand-strategy world economy save files (`WorldScene`).
- **Windows Host Execution**: Built cleanly on Linux using Unity 2022.3.40f1 `WindowsStandaloneSupport` (`PE32+ x86-64` verified via `file`), not executed directly on a native Windows machine.
- **Physical Android Device**: Verified live on Android 14 emulator (`civ_verify_34`, `arm64-v8a` on x86-64 with OpenGL ES 3.0 SwiftShader); not run on a physical Android handset because no USB device was attached during final packaging.
