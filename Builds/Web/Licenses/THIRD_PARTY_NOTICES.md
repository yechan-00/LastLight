# LAST LIGHT — Third-Party Notices

Last updated: 2026-12-03

This file lists third-party software and content notices relevant to redistributing or publishing Last Light.  
It is **not** a project-wide open-source license. Choosing to make a GitHub repository Public is separate from granting an open-source license to the whole game.

---

## 1. Noto Sans KR

| Field | Value |
| --- | --- |
| Font name | Noto Sans KR |
| File used | `NotoSansKR-Regular.otf` (SubsetOTF/KR Regular) |
| Weight | Regular |
| Version | 2.004 (`Version 2.004;hotconv 1.0.118;makeotfexe 2.5.65603`; unique ID `2.004;GOOG;NotoSansKR-Regular;ADOBE`) |
| Copyright | © 2014-2021 Adobe (http://www.adobe.com/). (from font name table); distributed via Google Noto / notofonts |
| Package notes | Official `notofonts/noto-cjk` Sans SubsetOTF KR; see `Assets/Art/Fonts/NotoSansKR/DOWNLOAD_INFO.txt` |
| Official source | https://github.com/notofonts/noto-cjk — path `Sans/SubsetOTF/KR/NotoSansKR-Regular.otf` |
| License | SIL Open Font License 1.1 |
| License text in project | `Assets/Art/Fonts/NotoSansKR/OFL.txt` |
| Game use | Korean / Latin UI text via TextMeshPro Font Asset `Assets/Art/UI/LastLightKorean.asset` |

OFL allows use, study, modification, and redistribution (including bundling with software and web embedding) provided the font is not sold by itself and reserved font names are respected. Keep `OFL.txt` with distributed font files.

---

## 2. Unity packages

Source of truth: `Packages/manifest.json` (and lockfile when present). Licenses below are the usual Unity Package Manager terms; individual package `LICENSE.md` / Unity terms apply. This list does **not** invent a single license for all packages.

| Package | Version (manifest) | Purpose in Last Light | License note |
| --- | --- | --- | --- |
| `com.unity.render-pipelines.universal` | 17.6.0 | URP / Renderer2D | Unity Companion / Unity package license (see package) |
| `com.unity.inputsystem` | 1.20.0 | Player input (WASD, mouse hold fire, ESC) | Unity package license |
| `com.unity.ugui` | 2.6.0 | uGUI canvas UI | Unity package license |
| `com.unity.2d.sprite` | 1.0.0 | 2D sprites | Unity package license |
| `com.unity.2d.animation` | 16.0.0 | 2D animation support | Unity package license |
| `com.unity.2d.spriteshape` | 16.0.0 | 2D SpriteShape | Unity package license |
| `com.unity.2d.tilemap` | 1.0.0 | Tilemap support | Unity package license |
| `com.unity.2d.tilemap.extras` | 9.0.0 | Tilemap extras | Unity package license |
| `com.unity.2d.psdimporter` | 15.0.0 | PSD import | Unity package license |
| `com.unity.2d.aseprite` | 6.0.0 | Aseprite import | Unity package license |
| `com.unity.2d.tooling` | 4.0.0 | 2D tooling | Unity package license |
| TextMeshPro (via ugui / Unity TMP) | bundled with project TMP assets under `Assets/TextMesh Pro/` | Korean/Latin text rendering | Unity / TMP package terms |
| `com.unity.timeline` | 6.6.0 | Timeline (if used) | Unity package license |
| `com.unity.visualscripting` | 1.9.12 | Visual scripting package present | Unity package license |
| `com.unity.test-framework` | 1.8.0 | Tests | Unity package license |
| `com.unity.ide.rider` / `visualstudio` | 3.0.38 / 2.0.26 | Editor IDE integration | Unity package license |
| `com.unity.collab-proxy` | 2.13.6 | Version control proxy | Unity package license |
| `com.unity.learn.iet-framework` | 6.0.7 | In-Editor Tutorial framework | Unity package license |
| `com.unity.ai.assistant` | 2.20.0-pre.1 | AI assistant package present | Unity package / preview terms |
| `com.unity.ai.inference` | 2.6.1 | AI inference package present | Unity package license |
| `com.unity.pipeline` | 0.8.0-exp.1 (if locked) | Editor pipeline / MCP-related | Experimental Unity terms |
| `com.unity.modules.*` | built-in | Engine modules (audio, physics2d, etc.) | Unity Editor / Runtime terms |

Unity Editor version for this project: **6000.6.0f1**.  
Redistribution of Unity runtime/player builds must comply with the Unity Terms of Service / EULA applicable to the licensee.

---

## 3. Game art / images

**Author confirmation (2026-12-03):** Game images were **created for this project** (AI-generated). They are **not** external download or purchased asset-store content.

| Field | Value |
| --- | --- |
| Creation method | AI-generated (user confirmed) |
| Generation tool | **Still needs confirmation** — do not invent a tool name |
| Redistribution / commercial / public-hosting rights | **Depend on the AI tool’s terms** — not automatically cleared by “AI-generated” alone |
| Details | See `ASSET_SOURCES.md` |

---

## 4. Audio

BGM and sound effects are **not implemented**. The author chose to submit without adding audio. No third-party audio licenses apply.

---

## 5. AI assistance (development process)

The following tools were used during development (roles as recorded in project work logs). This section documents process assistance, not a copyright assignment.

| Tool | Role |
| --- | --- |
| ChatGPT | Planning, system design, issue analysis, implementation instruction drafting |
| Cursor AI | C# authoring/edits, project analysis, documentation drafting |
| Unity MCP / Pipeline | Editor automation and test support where available |

Image generation tools (if any beyond the above) remain **to be named by the author** for art-terms compliance.

---

## 6. Course / class example materials

**Author confirmation:** Professor-provided example **code and assets were not directly used** in this project. Class concepts were applied; example files were not copied in.

---

## 7. Intentionally omitted

- A root `LICENSE` file granting open-source rights to the entire game was **not** created in this step.
- GitHub Public and itch.io **public** upload remain separate decisions; confirm AI image-tool terms before broad public redistribution.
