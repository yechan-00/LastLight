# LAST LIGHT

강남대학교 게임프로그래밍 기말 개인 프로젝트 — 2D 탑다운 생존 슈팅 (Unity 6000.6.0f1 / URP 2D).

## 웹 플레이 (에디터 불필요)

사전 빌드된 WebGL 산출물:

- 폴더: `Builds/Web/`
- ZIP: `Builds/Distribution/LastLight-Web.zip`

로컬 실행 예:

```bash
cd Builds/Web
python3 -m http.server 8765 --bind 127.0.0.1
```

브라우저에서 <http://127.0.0.1:8765/> 접속. `index.html`을 `file://`로 직접 열지 마세요.

## 문서

- `ASSET_SOURCES.md` — 에셋 출처
- `THIRD_PARTY_NOTICES.md` — 제3자 고지 (Noto Sans KR OFL 등)

## Unity에서 열기

Unity Hub → Add → 이 저장소 폴더 → Editor **6000.6.0f1** → `Assets/Scenes/GameScene.unity`
