# Mumbai – City of Dreams (Unity 6 LTS · URP · Android ARM64)

A modular, realistic open-world 3D Mumbai driving game project built in **C#** with **Unity 6 LTS (`6000.0.40f1`)**, **Universal Render Pipeline (URP 17)**, **Unity Input System**, **Cinemachine**, **Addressables**, and **Android ARM64 IL2CPP** build configuration.

> **Zero Web Technologies:** This project contains **no HTML, CSS, JavaScript, React, or Three.js**. It is a pure Unity C# / URP HLSL / Android project.

> **Geography Disclaimer:** The open world is a compressed, stylized, interconnected **Mumbai-inspired** coastal city designed for smooth mobile exploration and driving — it is **not** an exact 1:1 GIS reproduction of real-world roads.

> **Honest Build Status:** This project was authored inside an **Android aarch64 Termux** environment where **Unity Editor, .NET/C# compiler, Gradle, and the Android SDK/NDK are not installed**. Therefore, **no `.apk` was compiled or device-tested here**, and no fake APK links are provided. Follow the instructions below on a Windows/macOS/Linux PC with Unity 6 LTS (or via the included GitHub Actions workflow) to bake assets and generate the Debug & Release ARM64 APKs.

---

## Included Project Systems

### 1. Technology Stack & Config
- **Unity 6 LTS (`6000.0.40f1`)** (`ProjectSettings/ProjectVersion.txt`)
- **Packages** (`Packages/manifest.json`): URP `17.0.4`, Input System `1.11.2`, Cinemachine `2.10.3`, Addressables `2.3.16`, uGUI `2.0.0`, Vehicles/Terrain/Physics/Audio modules
- **Android ARM64 Configuration**: IL2CPP, `minSdkVersion 26`, `targetSdkVersion 35`, Landscape Left/Right auto-rotation, Vulkan + OpenGL ES 3.0, ASTC texture compression (`Assets/Plugins/Android/AndroidManifest.xml`, `mainTemplate.gradle`, `launcherTemplate.gradle`, `gradleTemplate.properties`, `Assets/Editor/MumbaiAssetPostprocessor.cs`)

### 2. Interconnected Mumbai-Inspired Open World (`Assets/Scripts/World/`)
All 10 districts exist in one seamless coastal map with chunk-based streaming (`WorldStreamer.cs`, Addressables-ready with procedural fallback):
1. **Marine Drive** (Hero District) — curving Queen's Necklace promenade, Art Deco apartment facades with cantilevered balconies, glowing amber streetlamps, palm trees, coastal concrete tetrapods
2. **Gateway of India** — Indo-Saracenic triple-arch pavilion, central lotus dome, four chhatri turrets, waterfront plaza, moored harbour ferries
3. **Bandra–Worli Sea Link** — sweeping elevated cable-stayed bridge with twin inclined A-frame pylons, fanned steel stay cables, crash barriers, beacons
4. **CSMT-inspired Terminus** — grand sandstone facade, octagonal ribbed dome, flanking wings, Gothic spires
5. **Bandra West** — café awnings, neon signs, residential lanes
6. **Colaba Markets** — heritage arcades, street vendor stalls with blue monsoon tarps
7. **Juhu Beach** — coastal sand strip, curved palm groves, food stalls
8. **Dharavi-inspired Neighbourhood** — dense multi-tier corrugated tin rooftops, alleys, rooftop water tanks
9. **Mumbai Local Railway Corridor** — raised concrete viaduct, dual tracks, overhead catenary gantries, suburban station platforms, **drivable/ambient 4-coach EMU Local Train**
10. **Worli Business District** — tapered glass curtain-wall skyscrapers with aviation beacons

### 3. Rendering, Shaders, PBR Assets & Cloth
- **Custom URP HLSL Shaders** (`Assets/Shaders/`):
  - `Mumbai/WetRoad` — wet puddle mask, rain ripple rings, planar reflection RT blending, fog, GPU instancing
  - `Mumbai/Water` — Arabian Sea Gerstner waves, scrolling wave normals, planar reflections, sun specular, shoreline foam
  - `Mumbai/Cloth` — double-sided Verlet cloth shader with micro shimmer & wrap subsurface backlighting
  - `Mumbai/EmissivePBR` — GPU-instanced PBR + night-scaled emissive windows/neon signage
- **Generated PBR Texture Sets** (`Assets/Resources/Textures/PBR/`, 27 PNG maps):
  - Wet road asphalt (double-yellow/white Indian markings, puddle/smoothness mask, normal)
  - Marine Drive promenade stone tiles, heritage sandstone, Art Deco lit facade, Worli glass curtain wall, corrugated roof metal, coastal concrete, Juhu sand, tire tread, ocean wave normals
- **Generated Cinematic Artwork** (`Assets/Resources/Textures/UI/`):
  - `Mumbai_Menu_BG.jpg` (Marine Drive golden-hour monsoon twilight key art)
  - `Mumbai_Loading_Art.jpg` (Sea Link & Gateway misty key art)
  - `Mumbai_AppIcon.jpg` (Android game icon)
- **Planar Reflections** (`PlanarReflection.cs`) scaled per preset (`Low`: off, `Medium`: 256px@15Hz, `High`: 512px@30Hz, `Ultra`: 768px@60Hz)
- **Day/Night Cycle & Monsoon Weather** (`DayNightCycle.cs`, `WeatherSystem.cs`) driving sun angle, shadows, fog mist, night window emissions, Queen's Necklace lamps, rain particles, and dynamic wet-road grip
- **Real-Time Cloth Simulation** (`ClothSimulator.cs`) — mobile-optimized Verlet particle grid with wind gusts, velocity drag, body capsule collision, substep scaling, and distance sleep

### 4. Vehicles & Physics (`Assets/Scripts/Physics/`, `Assets/Scripts/Geometry/`)
Real `Rigidbody` + `WheelCollider` physics with wet/dry friction modulation, anti-roll bars, Ackermann steering, automatic gears + Reverse toggle, Handbrake drift slip, aerodynamic downforce, headlights/brake/reverse lights, vertex dent deformation on crashes, wet water spray, horn alerting AI, and first-person interior dashboard + steering wheel:
- **Kaali-Peeli Classic Taxi** (Premier Padmini-inspired)
- **Mumbai Auto-Rickshaw** (3-wheel geometry + balanced tilt-lean physics)
- **BEST Red Double-Decker Bus**
- **Indian Hatchback**
- **Modern Executive Sedan**
- **Urban SUV**
- **Sports Coupe** (unlockable via credits earned from missions/discovery)
- **Western Line EMU Local Train** (boardable/drivable rail vehicle)

### 5. Rigged Character, AI Traffic & Pedestrians
- **Player Character** (`CharacterMeshBuilder.cs`, `PlayerController.cs`, `PlayerAnimator.cs`, `VehicleInteraction.cs`): articulated joint hierarchy, camera-relative walk/run/jump, procedural Idle/Walk/Run/Jump/Driving pose blending, flowing real-time Verlet scarf cloth, walk-up Enter/Exit for any road vehicle or the Local Train
- **AI Traffic** (`TrafficManager.cs`, `TrafficVehicleAI.cs`, `TrafficLightController.cs`): left-hand Indian lane driving with taxis, autos, BEST buses, cars, and motorcycles; obstacle raycast braking & synchronized Red/Amber/Green signal lights
- **Pedestrians** (`PedestrianManager.cs`, `PedestrianAI.cs`): articulated sidewalk NPCs with stride animation & horn dodge

### 6. Mobile Controls, Gameplay & UI (`Assets/Scripts/UI/`, `Assets/Scripts/Gameplay/`)
- Dark charcoal (`#101216`) + translucent glass + orange accent (`#FF6B1A`) landscape UI, Android safe-area aware
- **Main Menu:** `PLAY`, `FREE ROAM`, `GARAGE`, `CHARACTER`, `SETTINGS`, `EXIT`
- **Multi-Touch Driving HUD:**
  - Left: Switchable **Virtual Steering Wheel** / **Smooth Joystick** (or **Tilt** in Settings)
  - Right: **Gas**, **Brake**, **Reverse**, **Handbrake**, **Camera Switch**, **Horn**, **Headlights**
  - Top/Center: **Mini-map** (tap for Full-Screen Map & Fast Travel), **Enter/Exit**, **Speedometer**, **Gear**, **Missions**, **Garage**, **Pause**, **District Banner**, **Credits**, optional **FPS Counter**
- **5 Playable Missions:** Queen's Necklace Sprint, Sea Link Monsoon Express, Gateway Harbour Valet, Bandra Cafe Curb Park, City of Dreams Tour
- **Garage & Character Customization** with persistent JSON save/load (`SaveSystem.cs`)
- **Procedural 3D Audio** (`MumbaiAudioSynthesizer.cs`, `AudioManager.cs`, `VehicleAudio.cs`): engine RPM loops per vehicle class, 2-stroke auto-rickshaw putt, dual-tone Indian horn, gear shift, tire screech, crash impacts, Arabian Sea waves (proximity-scaled), monsoon rain, footsteps, city ambience

### 7. Graphics Presets (`QualitySettingsManager.cs`)
- **LOW** (target 30 FPS): 0.72x render scale, 32m shadows, planar reflections off, reduced traffic/peds/chunks
- **MEDIUM** (target 45 FPS): 0.85x scale, 68m shadows, 256px@15Hz planar reflections
- **HIGH** (target 60 FPS): 1.0x scale, 115m shadows, 512px@30Hz planar reflections
- **ULTRA** (target 60 FPS): 1.0x scale, 175m shadows, 768px@60Hz planar reflections, max particles/traffic
- Includes **Auto-Recommend** hardware detection and adaptive **Dynamic Resolution Scaling**

---

## How to Build the Installable Android ARM64 APK

### Option A: Unity Hub GUI (Windows / macOS / Linux)
1. Install **Unity 6 LTS (`6000.0.40f1`)** with **Android Build Support** (Android SDK, NDK, OpenJDK 17).
2. Open this folder (`MUMBAICITY`) in Unity Hub.
3. Once imported, run top menu:
   - **`Mumbai -> 1. Build Entire Project (URP + Scenes + Android Config)`**
     *(generates version-matched URP Low/Medium/High/Ultra assets, wires quality levels, binds app icon, and saves persistent `MainMenu.unity` and `MumbaiCity.unity`)*
   - **`Mumbai -> 4. Validate Project Health`**
   - **`Mumbai -> 2. Build Android Debug APK (ARM64)`** -> outputs `Builds/Android/MumbaiCityOfDreams-Debug.apk`
   - **`Mumbai -> 3. Build Android Release APK (ARM64)`** -> outputs `Builds/Android/MumbaiCityOfDreams-Release.apk`

### Option B: CLI Batchmode Scripts
- **Linux / macOS:**
  ```bash
  UNITY_BIN=/path/to/Unity ./build_android.sh debug
  # or release (set MUMBAI_KEYSTORE_PATH, MUMBAI_KEYSTORE_PASS, MUMBAI_KEY_ALIAS, MUMBAI_KEY_PASS):
  UNITY_BIN=/path/to/Unity ./build_android.sh release
  ```
- **Windows PowerShell:**
  ```powershell
  .\build_android.ps1 -Mode debug -UnityPath "C:\Program Files\Unity\Hub\Editor\6000.0.40f1\Editor\Unity.exe"
  ```

### Option C: GitHub Actions Cloud Build (No Local PC Required)
Push this repository to GitHub, add `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` (and optional keystore secrets for release), and manually run `.github/workflows/android-build.yml` to download the compiled ARM64 `.apk` artifact.

### Install on Android Device
```bash
adb install -r Builds/Android/MumbaiCityOfDreams-Debug.apk
```

---

## Controls (Touch & Editor Keyboard)
| Action | Android Touch | Keyboard (Unity Editor) |
|---|---|---|
| Steer / Move | Virtual Wheel / Joystick / Tilt | `A`/`D` or Arrow Keys |
| Gas / Brake | `GAS` / `BRAKE` Pedals | `W`/`S` or Up/Down |
| Handbrake / Drift | `DRIFT HB` | `Space` (Jump on foot) |
| Reverse Toggle | `REV` | `R` |
| Enter / Exit Vehicle or Train | `ENTER` / `EXIT VEHICLE` | `E` or `F` |
| Camera Switch (Chase/Cockpit/Orbit) | `CAM` | `C` |
| Horn | `HORN` | `H` |
| Headlights | `LIGHTS` | `L` |
| Full Map & Fast Travel | `MAP` (or tap minimap) | `M` |
| Pause | `PAUSE` | `Esc` |

---

## Development Stages Implemented
- **Stage 1:** Unity 6 project setup, player controller, Kaali-Peeli taxi, mobile controls, road network — **Implemented**
- **Stage 2:** 10 Mumbai-inspired districts, landmarks, multi-vehicle physics, left-hand AI traffic & signals — **Implemented**
- **Stage 3:** Rigged articulated character, pose blending, PBR textures, custom URP shaders, day/night, fog, planar reflections, Verlet cloth — **Implemented**
- **Stage 4:** 5 expandable missions, garage & customization, main menu/loading/HUD UI, procedural 3D audio, save/load — **Implemented**
- **Stage 5:** ARM64/IL2CPP/ASTC optimization, Gradle/Manifest templates, Editor build pipeline, CI workflow — **Configured; requires Unity 6 + Android SDK environment to compile & device-test APKs**

## Licensing
All procedural 3D geometry builders, C# scripts, URP shaders, PBR textures, synthesized audio, and generated UI artwork in this repository are original project assets. No copyrighted third-party brand logos or ripped game assets are included.
