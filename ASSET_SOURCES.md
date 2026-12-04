# LAST LIGHT — Asset Sources

Last updated: 2026-12-03 (user confirmation reflected)

This document records known provenance for art and media assets in the Last Light Unity project.

Judgment rule: only state creator, tool, download site, or license when there is direct evidence or an explicit author confirmation. File names and visual style alone are not treated as proof. **AI-generated images are not automatically cleared for redistribution** without the generating tool’s terms.

---

## Summary

| Group | Path | Provenance | License / terms | Build include | Web deploy | GitHub public (source) | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Korean UI font (Noto Sans KR) | `Assets/Art/Fonts/NotoSansKR/` | Official notofonts/noto-cjk | SIL OFL 1.1 | Yes (with OFL notice) | Yes (with OFL notice) | Yes (with OFL.txt) | CONFIRMED |
| Legacy AppleGothic | removed | Apple system font copy | Not confirmed | No | No | No | REMOVED |
| Game art / UI images | `Assets/Art/**` (non-font) | Author-confirmed: created for this project (AI-generated) | **Tool terms still need confirmation** | Conditional | Conditional | Conditional | USER-CONFIRMED origin; tool/license pending |
| Audio | (none implemented) | N/A — not implemented; submit without audio | N/A | N/A | N/A | N/A | N/A — intentional |
| Course example assets/code | — | Author-confirmed: **not directly used** | N/A | N/A | N/A | N/A | CONFIRMED unused |
| Unity packages | `Packages/` | Unity Package Manager | Per-package (see THIRD_PARTY_NOTICES.md) | As used | Per Unity ToS | Via UPM | CONFIRMED (packages) |

---

## 1. Fonts

### 1.1 Noto Sans KR Regular (CONFIRMED)

| Field | Value |
| --- | --- |
| Path | `Assets/Art/Fonts/NotoSansKR/NotoSansKR-Regular.otf` |
| License file | `Assets/Art/Fonts/NotoSansKR/OFL.txt` |
| Version | 2.004 |
| Source | https://github.com/notofonts/noto-cjk (`Sans/SubsetOTF/KR/NotoSansKR-Regular.otf`) |
| License | SIL Open Font License 1.1 |
| Game use | TMP `LastLightKorean` / Korean UI |
| Status | **CONFIRMED** |

### 1.2 AppleGothic (REMOVED)

Previously `Assets/Art/UI/AppleGothic.ttf`. Removed 2026-12-03. External backup only: `/tmp/LastLightBackup/final-font-license-cleanup/AppleGothic.ttf`.

---

## 2. Game images (author confirmation)

**User confirmation (2026-12-03):** Images used in the game were **created for this project**. They are **not** to be classified as arbitrarily downloaded or purchased third-party store assets.

| Field | Value |
| --- | --- |
| 이미지 제작 방식 | AI 생성 — **사용자 확인** |
| 생성 도구 | **추가 확인 필요** (도구명·버전·생성 일시가 프로젝트에 없음) |
| 외부 다운로드 / 구매 에셋 | 해당 없음 (사용자 확인) |
| 원본 및 파생 관계 | 실제 파일 기준 (아래 Source / Original 그룹) |
| 이용 조건 및 재배포 권한 | **해당 AI 생성 도구의 이용약관 확인 필요** — 자동으로 권리 확정으로 보지 않음 |
| Build / Web / GitHub | 제출용 웹 빌드 포함은 진행 가능하나, **공개 재배포(GitHub Public / itch 공개 등) 전 도구 약관 확인 권장** |
| Status | **USER-CONFIRMED (AI-created); tool & license terms PENDING** |

Applies to art under:

- `Assets/Art/Source/`
- `Assets/Art/Characters/`
- `Assets/Art/Bosses/`, `Assets/Art/Boss/`
- `Assets/Art/Weapons/`, `Assets/Art/SecondaryWeapons/`
- `Assets/Art/Backgrounds/`, `Assets/Art/Stages/`, `Assets/Art/Environment/`
- `Assets/Art/UI/` (excluding fonts), `UpgradeIcons/`, `Pickups/`, `Projectiles/`, `Effects/`, `Preview/`

### 2.1 Source sheets and Original folders (file relationships)

| Paths | Notes |
| --- | --- |
| `Assets/Art/Source/LastLight_AssetSheet.png`, `Items_Sheet.png`, `FX_Primary.png`, `FX_Reference.png`, `UI_Mockup.png` | Source / reference sheets; cuts may feed Characters, Weapons, Effects, UI |
| `Assets/Art/Bosses/Original/BossSheet_User.jpg` | Likely parent of boss sprites / sheets |
| `Assets/Art/SecondaryWeapons/Original/*.png` | Likely parents of processed secondary-weapon art |

Relationships above are **file-structure inferences**, not separate provenance claims.

---

## 3. Audio

| Field | Value |
| --- | --- |
| BGM / SFX | **Not implemented** |
| Author decision | Submit in current state **without** adding audio |
| Status | **N/A — intentional omission** |

Do not add audio assets in the web-build submission step.

---

## 4. Course / class example materials

| Field | Value |
| --- | --- |
| Professor-provided code/assets | **Not directly used** in this project (user confirmation) |
| Distinction | Applying Unity concepts learned in class ≠ copying provided example files |
| Status | **CONFIRMED unused (direct copy)** |

---

## 5. Remaining confirmation items

1. Which AI image tool(s) produced which art (name/version)?
2. Do that tool’s terms allow inclusion in a graded university submission, public web build, and/or public GitHub?
3. May `Assets/Art/Source/` and `*/Original/` sheets be published publicly, or only runtime-cut sprites?

Until tool terms are checked, treat **public** redistribution of art as **not fully cleared**, even though authorship/origin (created / AI-generated, not downloaded) is confirmed.
