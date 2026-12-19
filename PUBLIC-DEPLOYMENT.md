# 그냥 저어 공개 4인 플레이

접속 주소: https://isin.kr/Jua

## 사용법

1. 한 사람이 페이지를 열고 `4인 협동` 또는 `경쟁 PVP` 모드를 선택합니다. 협동은 4명 고정, 2대2 경쟁은 4명을 선택합니다.
2. `초대 링크 복사`로 얻은 링크를 함께할 사람에게 전달합니다.
3. 각자 자신의 노트북에서 링크를 한 창씩 엽니다. 4/4 연결 후 첫 입장자가 `수동 경기 시작`을 누릅니다.
4. 게임 화면을 클릭하고 Space를 반복 입력하면 본인의 노를 젓습니다. 협동은 한 배의 왼쪽 두 명·오른쪽 두 명으로 공동 완주합니다. 2대2 경쟁은 두 배에 두 명씩 타고 먼저 완주하는 팀이 승리합니다.

항로에는 바위 6개가 있습니다. 바위에 닿으면 뒤로 밀리며 다시 노를 저어 회복할 수 있습니다. 강둑에 닿으면 기존처럼 탈락합니다.

각자 로비를 따로 열면 새 방 코드가 생성되므로 반드시 같은 초대 링크나 같은 방 코드를 사용해야 합니다.
경쟁 모드에서는 2인도 선택 가능하며 그 경우 각자 배 한 대를 A/D/Space로 조종합니다. 초대 링크에는 모드도 포함됩니다.

## 배포 구조

- Vercel `isin-public`의 경로 `^(/Jua(?:/.*)?)$`만 전용 Worker로 rewrite.
- 기존 `/forcodyssey`, `/marinedice` 라우트 유지.
- Cloudflare Worker `just-row-jua`: WebGL 정적 파일과 WebSocket 경로 `/rowing`.
- 실제 멀티 서버: `wss://just-row-jua.kfri-2-kfri.workers.dev/rowing`.
- 방별 SQLite-backed Durable Object `RowRoom`에서 공통 이동/충돌/완주 계산. 영구 저장 데이터는 없음.
- PC의 로컬 서버나 임시 터널을 사용하지 않으므로 이 PC를 꺼도 공개 서비스는 동작합니다.
- 유료 플랜 업그레이드나 결제 없음. 플랫폼 계정의 사용량 한도는 적용됩니다.
- 프로젝트 라우트 ID: `be9f6773-b41b-4ea1-851c-d195d6a2a3ed`.
- 배포 코드: `NetworkLab/cloud-worker.mjs`, `wrangler.jsonc`, `public-index.html`, `package-public.mjs`.

## 검증

- 공개 WSS 서버에 4개 독립 클라이언트 접속 성공.
- 350개 동일 tick 상태 일치, 충돌 1회, 23.27초에 두 배 모두 완주.
- RTT 중앙값 약 70ms, p95 약 104ms. 입력 ACK 중앙값 약 76ms.
- 이는 한 PC의 4개 테스트 클라이언트가 실제 클라우드 서버를 경유한 결과입니다. 서로 다른 장소의 노트북 4대 플레이를 대신하지 않습니다.
- 자세한 결과: `Evidence/public-network-results.json`.
- Chrome에서 `https://isin.kr/Jua` 로비 → 게임 입장 → WebGL 화면 렌더링과 클라우드 연결 1/4 확인. 테스트 접속은 종료하고 로비로 돌아왔습니다.
- HTML 자동 정규화가 `/Jua/client.html`을 루트 `/client`로 보내는 문제를 `assets.html_handling=none`과 명시적 index 매핑으로 수정했습니다.
- 협동 추가 Worker 버전: `45074313-1db5-441a-ab4b-fa65facd04e4` (2026-12-12).
- 협동 추가 검증: `Evidence/COOP-MODE-REPORT.md`, `Evidence/coop-local-results.json`, `Evidence/coop-public-results.json`.

## 범위

노 젓기/한 배 4인 협동 또는 두 배 경쟁/강둑 사망/배 충돌/완주 프로토타입. 퀴즈와 최종 챕터는 미포함.
한 명이 나가면 경기를 멈추며 재접속 후 방장이 재시작해야 합니다. 방 세션은 30분 후 재입장이 필요합니다.
다른 맵 또는 오프라인 대안은 구현하지 않았습니다.

## 갱신

WebGL 빌드 후 작업공간 루트에서:

```powershell
node '그냥 저어 온라인 실험/NetworkLab/package-public.mjs' wss://just-row-jua.kfri-2-kfri.workers.dev/rowing
npx wrangler deploy --config '그냥 저어 온라인 실험/NetworkLab/wrangler.jsonc'
```

Vercel 경로는 이미 고정되어 있으므로 게임 갱신 시마다 다시 게시할 필요가 없습니다.

## 장애물 업데이트 (2026-12-12)

바위 6개와 서버 판정 충돌 반동을 양 모드에 적용했습니다. 최신 Worker 버전은 `813bb518-1b75-4bbe-861b-a1efd88614aa`입니다. 검증: `Evidence/OBSTACLES-REPORT.md`, `Evidence/obstacles-public-results.json`.

## 튜토리얼 / 챕터 1 업데이트 (2026-12-12)

공개 로비는 밝은 2D 섬 지도입니다. 기본은 2인 협동이며, 각자 Space로 왼쪽/오른쪽 노를 맡습니다. 튜토리얼 완주 후 결과 화면에서 방장이 `챕터 1로 함께 이동`을 눌러 같은 방으로 넘어갑니다. 다음 챕터 준비 후 수동 경기 시작을 누르세요.

지도에서의 해금/완주 표시는 해당 브라우저에 저장됩니다. 자동 시연도 해금에 포함됩니다. 기존 2인 PVP와 4인 모드는 옵션으로 유지합니다. 상단의 이전 4인 고정 설명은 과거 버전 기준입니다.

검증 상세: Evidence/CHAPTERS-REPORT.md. 로컬 홈페이지는 항해 지도이며 예전 분할 실험 화면은 /lab.html로 이동했습니다.

최종 챕터/UI Worker 버전: `b3083623-c805-49c0-a944-8a242f82b582`. 공개 2인 협동의 튜토리얼→챕터 1 전환 및 완주 검증 통과.

## 현재 모드 인원 규칙

PVP는 2대2, 총 4명 고정입니다. 2명은 협동에서만 선택할 수 있습니다. 로비는 PVP 선택 시 자동으로 4명으로 변경하고 인원 선택을 잠급니다. 기존 2인 PVP 웹 링크는 4인 링크로 정규화하며, 서버는 직접 요청한 2인 PVP 연결을 거절합니다. 이전 1대1 설명은 과거 버전 기준입니다. 공개 역할 검증: NetworkLab/roles-test.mjs.
