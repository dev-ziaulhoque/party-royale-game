# Phase 8: Performance, tutorial, audio, release prep

Date: 2026-11-30 · Status: **DONE** (device profiling is manual).

## What was built
- **Quality tiers and frame rate**: Settings has Graphics Low/Med/High (particles: off / half / full, already honoured by every mini-game), a **30 / 60 fps** setting (battery on low-end phones), Show FPS. VSync off, target frame rate applied from settings.
- **Tutorial (first match, 3 tips)**: (1) at the first intro "Move your finger to steer", (2) 3 s into the first round "Tap Boost for a dash", (3) at the first round result "Win coins, then buy skins". Once ever, saved (`TutorialFlow`), logged as `tutorial_step`.
- **Sound**: `SfxPlayer` synthesizes the effects (countdown, go, boost, collect, hit, fall, win, lose, UI click) once at start, no audio files; the Sound setting mutes everything. `SfxPlayer.SetMusic(clip)` is the BGM hook (no music ships yet).
- **GC audit**: tests prove Arena/Race/Bazar steps and state export allocate **0 bytes**. Pooling: particles, items, obstacles, score pops and player views are created once.
- **Canvas splitting**: the match HUD, toast, hint, FPS label and ad overlay each have their own nested canvas; static screens are not rebuilt when the timer changes.
- **Textures**: ASTC for Android. Art is generated flat shapes (3 tiny sprites); a sprite atlas would not reduce draw calls (same material, batched), so none was added.
- **Settings persistence**: everything is saved in the save file (sound, language, quality, sensitivity, FPS, frame rate).

## Size report (2026-11-30)
- `build/PartyRoyale.aab` **56.4 MB**, `build/PartyRoyale.apk` **56.6 MB** (arm64, IL2CPP, Firebase + AdMob + IAP). Under the 80 MB target; Play's AAB limit is far higher. Biggest part is the Firebase App package (about 58 MB of native libraries before compression).
- To shrink later: managed stripping High (needs a test pass over Firebase link.xml) and removing unused template packages (visual scripting, collab-proxy, multiplayer center).

## Profiler checklist (do on the real phones, not the editor)
1. Build a Development APK with Autoconnect Profiler, run a full Solo match on the low-end 2 GB phone.
2. CPU: frame time under 16.6 ms (60 fps) or 33 ms (30 fps) in all three mini-games; check `Update` of `ArenaGame`, `RaceGame`, `BazarGame`.
3. GC: the GC Alloc column should be 0 per frame during play (UI screens may allocate on refresh).
4. Memory: total under about 300 MB; Rendering: draw calls under 100 in a match.
5. Turn on "Show FPS" in Settings and note min/avg over a match on Low and High.
6. Thermals: 10 minutes of play on the low-end phone; switch to 30 fps if it throttles.

## Bangla text evaluation
- Current state: the UI uses TextMeshPro with Liberation Sans, which has no Bangla glyphs and does no complex-script shaping. **Bangla strings are not shipped** (`Localization.BanglaEnabled = false`); the Bangla button shows "arrives after font testing".
- What the 6.3 docs say (read 2026-11-30): UI Toolkit's **Advanced Text Generator** uses HarfBuzz, ICU and FreeType for "comprehensive Unicode support and text shaping" (enable in Project Settings → UI Toolkit → "Enable Advanced Text Generator"; per element `-unity-text-generator: advanced`). It does not name Bengali, and no page says uGUI/TextMeshPro uses it. So Bangla shaping is **unverified**.
- Proposed test (about an hour, needs a Bengali font such as Noto Sans Bengali, SIL OFL, which I did not download): show "ক্ষ", "শ্রী", "বাংলা" in (a) TextMeshPro with a dynamic Bengali font asset and (b) UI Toolkit with the Advanced Text Generator, and compare against a correct rendering. If neither shapes conjuncts correctly, use pre-rendered Bangla images for the few fixed labels (nav, buttons) and keep names in English.
- Recommendation: launch English only (the guide agrees), decide Bangla after that test.

## Verification (2026-11-30)
- EditMode **117/117** (new: 0-allocation tests, tutorial flow, frame-rate setting and tutorial persistence, every SFX defined), PlayMode **5/5**, backend 18/18.
- Screenshots of every screen checked, including Settings with the new frame-rate row.

## TRACEABILITY
T11 (settings), T29 (performance items except the real-device profile), T30, T31, T33, T34 (release docs: RELEASE_CHECKLIST.md). T32 (Bangla evaluation) done as above (decision: English first).

## Known issues
- No music; no real sound assets (synthesized beeps like the prototype).
- Low-end device performance is unmeasured: no 2 GB phone was available. The test guide asks you to report FPS.
