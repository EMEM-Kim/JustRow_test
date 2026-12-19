# 그냥 저어 | Unity 공동 개발 명세서

뽀시락 팀 · 제1회 4주 해커톤 · 2026-12-16 · WebGL waterfall-906748ffb95c

## 01. 처음 합류한 팀원에게
두 명 또는 네 명이 각자 한쪽 노를 맡아 한 챕터의 결승에 도달하면 된다. 협동은 한 배, 대전은 네 명이 두 배에 나뉘는 2대2다. 튜토리얼에서 박자를 맞추고 굽이치는 강에서 조향을 익힌 뒤 첫 번째 석문에서 HTML 퀴즈를 푼다. 4분은 발표 예상 시간이며 게임 제한 시간이 아니다.

> 가장 먼저 기억할 것 · 배가 죽었는지는 NetworkLab/simulation.mjs가 결정한다. Unity는 결정된 상태를 받아 배, 인물, 물살, 파괴 장면을 그린다. 온라인 방장은 출항과 이동을 요청하며 서버가 권한을 확인한다.

### 어디에서 시작할까
|목적|위치와 기준|
|---|---|
|서비스|https://isin.kr/Jua|
|팀 저장소|https://github.com/codyssey-kr/4week-hackerton-Bbosirak|
|작업 루트|제1회4주 해커톤 게임/그냥 저어 온라인 실험/|
|Unity|6000.3.26f1 · WebGL Build Support · Windows에서 검증|
|웹과 통신|Node.js v24.19.0 확인 · 운영은 Cloudflare Workers와 Durable Objects|
|배포 기준|Builds/OnlinePublic/release.json · waterfall-906748ffb95c|
|공유 상태|비공개 저장소 생성 시 README만 등록. 이 명세의 기준은 로컬 프로젝트와 배포본이다.|

### 필요한 부분부터 읽기
|페이지|내용|추천 독자|
|---|---|---|
|02–04|설치, 실행, 구조, 조작과 화면|전원|
|05–07|서버, 통신 규약, 방장과 복귀|멀티플레이|
|08–12|운동, 충돌, 관문, 코스, 퀴즈|게임플레이와 레벨|
|13–15|Unity 렌더링, 예측, 캐릭터와 이펙트|Unity와 아트|
|16–18|웹 UI, 빌드, 배포와 복구|프론트엔드와 배포|
|19–23|검증, 장애 대응, 협업, 확장과 소스 색인|전원|

이 문서의 경로는 작업 루트 기준이다. 상위 폴더의 다른 게임 및 초기 실험과 구별한다. ‘제안’과 ‘미구현’ 표기는 앞으로 결정할 일이다. 코드를 수정한 뒤에는 새 빌드 버전과 검증 결과를 함께 기록한다.

## 02. 개발 환경과 첫 실행
### 소스 전달 전에 확인할 것
저장소에 README만 있는 상태에서는 아래 명령으로 게임을 시작할 수 없다. Unity 프로젝트와 형제 폴더 WebServer의 의존성 파일을 함께 전달하거나, 팀에서 ws 의존성을 NetworkLab으로 옮긴 뒤 시작한다. 유료 플러그인 원본을 전달하기 전에는 팀원별 사용 권한을 확인한다.

```text
제1회4주 해커톤 게임/
  WebServer/                       package.json, package-lock.json
  그냥 저어 온라인 실험/            Unity Hub에서 여는 경로
    Assets/                        소스, 모델, 플러그인, 씬과 .meta
    Packages/   ProjectSettings/    패키지 버전 및 Unity 설정
    NetworkLab/                    웹 페이지와 공용 시뮬레이션
    Builds/Web/                    Unity 빌드와 개발용 페이지
    Builds/OnlinePublic/           운영 패키지 출력
    Evidence/                      검사 결과와 과거 측정물
```

### PowerShell에서 개발 서버 시작
Unity Hub에 해당 버전과 WebGL 모듈을 설치한다. 아래 예시는 작업 루트에서 실행한다. Builds/Web/Build에 Web.data, Web.wasm, Web.loader.js, Web.framework.js가 없으면 17쪽의 빌드를 먼저 실행한다.

```powershell
node -v
npm ci --prefix ../WebServer
node --test NetworkLab/*.test.mjs
node NetworkLab/install-pages.mjs
$env:PORT = '8791'
node NetworkLab/server.mjs
```

### 성공 기준
1. http://127.0.0.1:8791/health 에서 ok와 rooms를 확인한다. 서버 창은 유지한다.
2. http://127.0.0.1:8791/ 에서 시작, 스킵, 로컬 협동 2명, 튜토리얼을 선택한다. 출항 후 A와 L을 함께 눌러 직진을 확인한다.
3. 온라인은 같은 초대 주소를 두 탭에서 열고 닉네임을 다르게 입력한다. 2/2명 표시와 첫 입장자의 출항 버튼을 확인한다. 테스트를 마치면 서버 창에서 Ctrl+C로 종료한다.

> 서버는 기본적으로 127.0.0.1에 바인딩된다. 다른 기기에서는 그 주소가 각 기기 자신을 뜻한다. 장치 간 검증은 승인된 테스트 URL을 사용한다. 파일 더블클릭으로는 모듈과 WebGL 로더를 검증할 수 없다.

## 03. 한 번의 노 젓기가 화면에 도착하기까지
### 온라인 경로
```text
Space 또는 터치 → OnlineRace.Stroke → RowPrediction.Push
                → RowNetSend → window.rowCommand → WebSocket
                → RowRoom.message → stroke → step → snapshot
                → RowingSocket.jslib → OnlineRace.OnNetwork → 3D
                                     → window.rowState → HUD와 결과
```
서버는 각 연결에 배와 좌우 자리를 배정한다. 브라우저가 노를 저었다고 보내면 서버가 해당 자리의 쿨다운과 배 상태를 확인한다. Unity는 자기 입력을 먼저 보여 주고 다음 서버 상태로 보정한다. 상태에는 배뿐 아니라 코스, 참가자, 진행도도 포함된다.

### 로컬 경로
한 기기에서는 local-play.mjs가 가상의 welcome과 state를 만들고 window.rowCommand를 연결한다. 키보드나 터치가 localInput을 보내면 동일한 simulation.mjs에서 계산한다. 브라우저 타이머 누적분은 한 번에 최대 0.1초까지만 받아 DT 단위로 처리한다. 탭이 오래 멈춘 뒤 장애물을 한 번에 건너뛰는 현상을 줄인다.

|수정 대상|소스 파일|함께 확인할 곳|
|---|---|---|
|강과 퀴즈|NetworkLab/courses.mjs|simulation.mjs, BuildCourse, 지도 설명|
|물리와 판정|NetworkLab/simulation.mjs|RowPrediction.cs, 충돌 회귀 테스트|
|방과 권한|room-navigation.mjs|server.mjs, cloud-worker.mjs, client.html|
|키와 조작|local-play.mjs, client.html|OnlineRace.cs, RowingSocket.jslib|
|3D 표현|Assets/JustRow/Online/OnlineRace.cs|RowingCharacter.cs, BoatWreck.cs|
|웹 로비|NetworkLab/public-index.html|art/ui, fonts, package-public.mjs|

### 구분해야 하는 프로젝트
실제 WebGL 빌드 대상은 Assets/JustRow/Online/OnlineRace.unity 하나다. Rowing.unity와 RowingPlayground.cs는 별도 프로토타입이며 Assets/RowBanner/Waterfall.unity는 시작 화면용 연출 작업에 쓰인 씬이다. NetworkLab/index.html은 설치 시 lab.html이 된다. 일반 방문자가 보는 첫 페이지 원본은 public-index.html이다.

> 멀티플레이는 같은 논리 공간을 각 브라우저가 따로 그리는 구조다. 영상 스트리밍, Unity Netcode, Unity Relay, Photon 또는 상시 실행 중인 Unity 서버 프로세스는 현재 게임 경로에 없다.

## 04. 플레이 규칙과 입력표
### 좌석은 0부터 센다
|slot|로컬 키|협동일 때|2대2일 때|모델|
|---|---|---|---|---|
|0|A|한 배 왼쪽|주황 배 왼쪽|Red|
|1|L|한 배 오른쪽|주황 배 오른쪽|Yellow|
|2|S|한 배 왼쪽|파랑 배 왼쪽|Orange|
|3|K|한 배 오른쪽|파랑 배 오른쪽|Green|

협동 2인은 0·1만 배정한다. 협동 4인은 같은 배에서 두 명씩 양쪽을 담당한다. 대전은 정원 4명으로 고정한다. 로컬 대전은 좌우 분할 화면이며 온라인 대전은 각자 자기 배를 따라간다. 두 팀은 같은 강 위에서 서로 밀 수 있다.

### 조작과 피드백
- 온라인은 각 기기에서 Space를 한 번씩 누른다. A·D와 방향키 입력 경로도 있지만 정상 방에서 서버는 연결에 배정된 쪽만 젓게 한다. 한 사람이 키를 바꿔 양쪽을 조종할 수 없다.
- 로컬은 A/L/S/K의 keydown을 받는다. 키를 계속 누르고 있을 때 나오는 반복 이벤트는 버린다. 4인 테스트에서는 키보드 동시 입력 제한도 확인한다.
- 터치는 pointerdown 시 즉시 한 번 보낸다. pointer capture로 눌림 상태를 관리한다. 같은 탭의 후속 클릭이 한 번 더 전송되지 않도록 분기한다. 로컬은 좌석별 버튼, 온라인은 본인 노 버튼이다.
- 왼쪽 노만 저으면 선수는 오른쪽을 향하고 오른쪽 노만 저으면 왼쪽을 향한다. 같은 시점 양쪽의 회전량이 상쇄되면 직진한다. 기존에 남은 회전 속도와 관성은 즉시 사라지지 않는다.

### 자동 시연
넘패드 * 또는 자동 시연 버튼을 사용한다. 온라인에서는 방장만 시작할 수 있다. 14틱마다 노를 젓고 6m 앞 중심선을 보며 퀴즈 구간에서는 정답 차선으로 조향한다. 조향 변화는 틱당 최대 2.6도다. 일반 코스의 대전에서 두 번째 배는 처음 2.5초 동안 젓기를 늦춘다.

> 시연은 경로와 동기화 검사용이다. 정답을 알고 조종하며 실제 플레이 난이도와 공정한 승률을 측정할 수 없다. 진행 중 자동 모드 전환과 시연 완주 기록도 가능하므로 향후 랭킹에서는 분리해야 한다.

## 05. 서버와 방의 수명
### 운영과 개발의 차이
|항목|운영|개발|
|---|---|---|
|진입점|NetworkLab/cloud-worker.mjs|NetworkLab/server.mjs|
|실행 환경|Cloudflare Workers, RowRoom|Node.js HTTP, ws 패키지|
|방 식별|ROOMS.idFromName(room)|프로세스의 Map에서 room 조회|
|정적 파일|ASSETS → Builds/OnlinePublic|Builds/Web, no-store|
|접속|WSS 별도 주소|페이지와 같은 호스트 /rowing|
|형식 불일치|핸드셰이크 400 또는 409|연결 후 오류 메시지 또는 close|
|상태 확인|/health의 서비스명과 모드|/health의 rooms 개수|

```text
https://isin.kr/Jua
wss://just-row-jua.kfri-2-kfri.workers.dev/rowing
?room=ROWTEST01&players=2&mode=coop&chapter=tutorial
```
위 마지막 줄은 소켓 주소에 붙이는 쿼리 예시다. 웹 페이지 링크에는 play=online을 추가한다. Cloudflare 설정은 NetworkLab/wrangler.jsonc에 있다. Worker가 /Jua 접두사를 제거하고 자산 요청을 전달한다. 별도 도메인 쪽 라우팅 설정은 이 파일만으로 복원할 수 없다.

### 서버가 받는 조건
- 방 코드는 영문 대소문자, 숫자, 밑줄, 하이픈으로 1~32자다. 정원 2 또는 4, 모드 coop 또는 pvp이며 pvp는 4명만 허용한다. 이미 열린 방은 정원과 모드가 일치해야 한다.
- 운영은 WebSocket Upgrade가 없으면 426, 허용되지 않은 Origin은 403을 반환한다. Origin을 보낸 경우 isin.kr, www.isin.kr의 HTTPS 주소와 Worker 자체 origin을 허용한다. Origin이 없는 요청을 일괄 차단하지 않는다.
- 운영은 문자열 길이 2,048 초과 또는 비문자열이면 1009로 닫고, 약 1초 단위 창에서 60건을 넘은 메시지를 무시한다. 개발은 ws maxPayload 2,048바이트와 송신 버퍼 128KiB 제한을 사용한다.
- 운영 타이머가 시작된 뒤 30분이 지나면 세션을 닫는다. 챕터 이동으로 타이머는 갱신되지 않는다. 빈 방에서 타이머를 다시 시작할 때 시작 시각을 새로 쓴다.

> Durable Object는 방마다 요청을 모아 처리한다. 현 구현은 경기 상태를 객체 메모리에 둔다. SQLite 클래스 선언이 있어도 스토리지에 경기 기록을 쓰지 않는다. 재배포나 객체 재시작 후 복구는 보장되지 않는다.

## 06. WebSocket 메시지와 상태 계약
### 연결에서 첫 입력까지
1. RowingSocket.jslib가 window.ROWING_RELAY 또는 같은 호스트의 /rowing으로 접속한다. 서버는 남은 자리 중 번호가 가장 작은 자리를 할당한다.
2. welcome을 받으면 브라우저가 nickname을 전송한다. 이후 서버가 state를 반복 송신한다. 브리지는 Unity OnNetwork와 브라우저 rowState로 같은 패킷을 전달한다.
3. 방장이 start를 보낸다. 참여자는 input을 보내고 ack와 이후 state를 받는다. 1초마다 ping을 보내며 pong 수신 시 performance.now() 차이로 왕복시간을 구한다.

```json
{"type":"welcome","slot":1,"boat":0,"side":1,"capacity":2,"mode":"coop"}
{"type":"nickname","nickname":"보라"}
{"type":"start","auto":false}
{"type":"input","side":2,"seq":17,"sent":13761.2}
{"type":"ack","sent":13761.2,"seq":17,"tick":118}
```

|종류|필드와 의미|
|---|---|
|start / resume|start.auto는 시연 여부. resume은 챕터 2 전멸 후 체크포인트 복귀|
|openMap / closeMap|동일 방의 지도 열기와 취소. 방장이 요청한다.|
|pickMap / travel|chapter 문자열. 선택 표시와 실제 경기 교체를 구분한다.|
|next|승자가 결정된 뒤 정해진 다음 챕터로 이동한다.|
|state 경기|chapter, mode, capacity, members, tick, time, running, paused, auto, winner|
|state 방|roster 배열의 slot, boat, side, nickname과 mapChoice, unlocked|
|state 공간|course의 points, finish, quizzes 및 최상위 obstacles, collisions, boats|
|boats 운동|x, z, heading, speed, turn, current, rowPulse, bounceX/Z, left, right, seats|
|boats 사건|impacts, impactX/Z, obstacleHits, dead, deathReason, arriving, finished, finishTime|
|boats 학습|quizIndex, gateOpen, attempts, checkpoint, hint|

### 호환성 원칙
한 줄은 독립적인 메시지 예시다. seq는 입력 순번, tick은 시뮬레이션 틱, time은 경기 시간(초), sent는 브라우저 기준 밀리초다. ack는 서버가 입력 경로를 처리했다는 뜻이다. 쿨다운으로 젓기가 거절돼도 올 수 있으므로 seats와 실제 이동을 대조한다. C# Packet은 일부 필드만 파싱한다. 새 속성을 추가할 때는 JS 직렬화와 C# 필드명·자료형을 함께 확인한다.

## 07. 방장, 함께 이동, 연결 복구
### 권한 규칙
|상황|방장 slot 0|일반 참가자|
|---|---|---|
|정원 미달|초대 링크 복사, 입장 대기|입장 대기, 초대 링크 복사|
|정원 충족|출항, 자동 시연, 허용된 지도 열기|자기 노 입력, 상태 보기|
|지도 표시|섬 선택, 함께 이동, 닫기|선택 상태를 실시간으로 보기|
|완주|다음 챕터, 다시 도전, 지도|다음 항해 안내를 보며 대기|
|전멸|다시하기, 챕터 2 체크포인트|파괴 연출 후 대기|
|경기 중 이탈|인원 복구 뒤 이어서 출항|재입장 또는 대기|

### 챕터를 바꿀 때
- room-navigation.mjs의 roomView는 현재 챕터와 완주 여부로 열린 구간을 계산한다. 방에서 이미 열린 단계는 이전 섬으로 돌아가도 줄지 않는다. 새 방의 시작 챕터는 최초 요청에 따르며 개인의 완료 이력을 서버가 검증하지 않는다.
- openMap이 오면 현재 챕터를 mapChoice에 넣는다. 지도 중에는 tick만 늘고 경기 시간과 이동은 멈춘다. client.html이 같은 출처의 지도를 대화상자에 띄운다. pickMap은 열린 섬만 선택한다.
- travel의 chapter가 현재 선택과 같고 잠금이 풀려 있어야 한다. 성공하면 makeRace로 경기만 다시 만든다. 기존 연결, 명단, 모드, 정원, 배와 자리는 유지한다. 새 코스에서 방장이 다시 출항한다.
- next는 winner가 -1이 아니고 다음 챕터가 있어야 한다. 참가자가 버튼을 우회해 요청해도 서버 경로에서 무시한다. 대전 한 팀이 탈락하고 나머지가 항해 중이면 승자가 나오기 전까지 지도 이동과 재시작을 막는다.

### 나갔다가 들어올 때
진행 중 승자 확정 전 한 명이 나가면 지도를 취소하고 paused로 전환한다. 설정에서 같은 방 초대 링크를 복사한다. 빈자리가 채워지면 방장이 start를 auto=false로 보내 기존 경기를 이어 간다. 전원 이탈 시 일시정지 상태만 최대 120초 동안 메모리에 남기도록 타이머를 둔다.

> 방장 권한은 계정이 아니라 자리 번호에 묶인다. 0번이 비면 다음 입장자가 방장이 될 수 있다. 빈 자리가 여러 개면 기존 참가자의 원래 좌석도 보장되지 않는다. 연결을 유지한 챕터 이동과 재접속을 구분해야 한다.

## 08. 노 젓기, 관성, 물살의 수식
### 단위와 좌표
X는 오른쪽, Z는 진행 방향, Y는 3D 연출 높이다. 거리는 m, 시간은 초, heading은 도, turn은 도/초로 계산한다. heading 0은 +Z, 양의 회전은 +X 방향이다. simulation.mjs의 DT는 1/30초다. 게임 물리는 브라우저 프레임 수와 독립적인 고정 간격으로 진행한다.

|값|계산과 의미|
|---|---|
|power|협동은 2 / 정원, 대전은 1. 4인 협동만 개인 출력 0.5|
|입력 간격|좌석별 0.22초. 30Hz 정시 틱만 보면 다음 가능 시점은 약 7틱 뒤|
|한 번의 추진|1.15 × power 중 65%는 speed에 즉시, 35%는 rowPulse에 더한다.|
|한 번의 회전|왼쪽 +32, 오른쪽 -32에 power를 곱한다. turn은 ±85 안으로 제한|
|상한|speed 수동 7, 시연 5.5, rowPulse 3. 물살이 더해진 지면 속력은 더 높을 수 있다.|
|감쇠|펄스 방출 18, 전진 0.42, 회전 2.5, 반동 2.8을 지수감쇠 계수로 쓴다.|

```text
push = rowPulse × (1 - exp(-18 × dt))
speed = min(상한, speed + push) × exp(-0.42 × dt)
turn = turn × exp(-2.5 × dt)      heading += turn × dt
a = heading × pi / 180
x += (sin(a) × speed + bounceX) × dt
z += (cos(a) × speed + current + bounceZ) × dt
```

### 가만히 있어도 움직이는 이유
튜토리얼 기본 current는 0.55, 챕터 1과 석문 일반 구간은 1.0이다. 퀴즈 활성 구간은 0.4로 시작해 20초 후 초당 0.025씩 증가하며 최대 0.85다. 암초나 기둥에 튕긴 뒤 1초 동안 최대 0.12로 줄어든다. 정지 중이나 출항 전에는 step이 이동을 계산하지 않는다.

### 양쪽 박자 보너스
양쪽의 가장 최근 ready 시각 차이를 사용한다. sync는 max(0, 1 - 차이 / 0.35)다. 두 쪽 모두 젓고 회복 중이 아니며 다음 퀴즈 활성 전일 때 gain × fade × sync × max(0, cos(a)) × speed를 물살에 더한다. gain은 튜토리얼 0.19, 그 외 0.47이다. 퀴즈 활성 전 마지막 6m에 걸쳐 fade가 0으로 줄어든다.

## 09. 충돌의 기준과 계산 순서
### 선체를 위에서 본 판정
배의 중심과 방향으로 회전 직사각형(OBB)을 만든다. 모든 배의 반폭은 1.15m이고 정원 4명인 협동에서만 반길이가 3.55m다. 2인 협동과 2대2의 각 배는 2.57m다. 캐릭터 팔, 노 끝, 그림자, 놀라는 포즈는 선체 범위에 포함되지 않는다.

|대상|판정하는 도형|닿았을 때 결과|
|---|---|---|
|강둑|네 모서리 각각의 Z에서 강 중심과 반폭 비교|경계와 같아도 bank 사망|
|암초|회전 선체와 원의 최근접점 거리|반경 미만이면 분리 후 반동|
|오답 문|회전 선체와 축 정렬 직사각형의 4축 검사|겹치면 wrongGate 사망과 오답 기록|
|기둥|오답 문과 같은 축 검사|겹친 깊이가 가장 작은 방향으로 분리|
|정답 통로|중심 X, 회전된 앞뒤 범위, gateOpen|문 열기와 통과를 따로 기록|
|다른 배|두 배 중심 사이의 평면 거리|2.5m 미만이면 양쪽을 밀고 감속|
|목표선|배 중심 Z와 문항 진행도|입력 차단 후 0.1m 더 이동|
|캐릭터|서버 선체 계산에서 제외|인물끼리 충돌해 배를 밀지 않음|

### 한 틱 안에서 일어나는 순서
1. tick을 증가시킨다. running이 꺼졌으면 경기 시간은 늘리지 않는다. 사망·완주한 배는 제외하고 arriving은 별도 처리한다.
2. 자동 입력, 펄스와 감쇠, 회전, 물살, 위치 이동을 계산한다.
3. 현재 퀴즈의 오답 문부터 검사한다. 사망하면 뒤의 암초·강둑 검사를 건너뛴다. 생존하면 기둥 분리, 정답 진입과 후미 통과를 계산한다.
4. 암초를 배치 순서대로 처리한 뒤 네 모서리로 강둑을 검사한다. 모든 배의 개별 처리가 끝나면 배끼리 분리하고 마지막으로 도착과 승패를 계산한다.

> 연속 충돌 검사가 아니다. 배끼리 밀린 뒤 강둑 검사는 다음 틱에 이뤄질 수 있다. 속력이나 벽 두께를 바꿀 때는 고속, 비스듬한 진입, 코너 접촉, 한 틱에 두 장애물과 겹치는 경우를 다시 시험한다.

## 10. 강둑과 암초, 배끼리 부딪힐 때
### 강둑 사망을 재현하는 방법
riverAt은 4m 간격의 두 표본에서 중심 X와 반폭 width를 선형 보간한다. 선체의 좌우·앞뒤 부호 sx, sz를 각각 -1과 +1로 두고 네 조합을 계산한다. L은 반길이, a는 라디안이다.

```text
cx = x + cos(a) × sx × 1.15 + sin(a) × sz × L
cz = z - sin(a) × sx × 1.15 + cos(a) × sz × L
bank = abs(cx - riverAt(course, cz).x) >= riverAt(course, cz).width
```

한 모서리라도 경계를 넘거나 중심 Z가 -8 미만이면 죽는다. 예를 들어 챕터 2 직선에서 정면을 보는 배의 중심 X가 7.85라면 오른쪽 모서리는 9.00이므로 사망한다. 굽은 구간은 선수와 선미가 서로 다른 강 중심을 참조하므로 중앙에 보여도 회전 중 닿을 수 있다.

### Easy Wall Collider가 하는 일
OnlineRace.BankWall은 각 강변에 경계 메시와 EasyWallCollider를 만든다. 입력선은 중심 X에 좌우 부호 × (width + 0.1)을 더한다. radius 0.1, heigth 1, depth 0.2, loop=false다. 자동 재생성을 끄고 MakeAllEdgeColliders와 MakeAllCornerColliders를 호출한다. 실제 사망을 바꾸려면 simulation.mjs와 courses.mjs를 먼저 확인한다.

### 암초가 계속 떨리는 경우
암초 중심을 선체 로컬 좌표로 바꿔 양 축을 반폭과 반길이로 제한한다. 최근접점 거리 d가 반경 이상이면 통과한다. 안쪽이면 반경 - d + 0.08m만큼 밀어낸다. 중심이 선체 내부라 거리 계산이 0에 가까우면 짧은 탈출 축을 선택해 반경과 내부 깊이까지 분리한다.

rebound는 속력과 펄스를 0으로 하고 회전을 절반으로 줄인다. 암초 2.4, 기둥 2.8의 법선 방향 속도를 준다. 종류별로 0.8초 동안 새 충격을 중복 발생시키지 않는다. 이 시간에도 위치 분리는 수행한다. obstacleHits는 암초만, impacts는 기둥과 배 충돌도 센다.

### 대전의 접촉
배 중심 거리가 2.5m 미만이면 양쪽을 (2.5 - 거리) / 2 + 0.001m씩 민다. 최초 접촉 때만 속력을 55%로 줄이고 반대 방향으로 0.8씩 더한다. 거리가 2.7m를 초과하거나 사망·완주하면 contact를 해제한다. 대전의 앞뒤 접촉은 직사각형 전체보다 관대하다.

## 11. 석문, 사망, 체크포인트, 결승
### 석문을 위에서 본 X 구간
|구간|X 중심과 폭|Z 기준 및 동작|
|---|---|---|
|좌우 바깥 기둥|-8.4, +8.4 / 각 1.4m|문 중심에서 앞뒤 0.5m, 반동|
|왼쪽 통로|-4.5 / 6.4m|선택지 0, 보라색|
|중앙 기둥|0 / 2.6m|문 중심에서 앞뒤 0.5m, 반동|
|오른쪽 통로|+4.5 / 6.4m|선택지 1, 분홍색|
|오답 차단면|정답과 반대편 중심 / 6.4m|문 중심에서 앞뒤 0.175m, 사망|

gateContact는 세계 X·Z와 선체의 가로·세로, 총 4축에 두 도형을 투영한다. 한 축이라도 겹침이 0 이하이면 통과한다. 모두 겹친 경우 가장 얕은 축의 바깥 법선과 깊이를 반환한다. 기둥은 그 깊이에 0.08m를 더해 분리한다. 오답 면과 기둥이 동시에 겹치면 오답을 먼저 처리한다.

### 접근과 통과는 두 사건이다
```text
extentZ = abs(cos(a)) × 반길이 + abs(sin(a)) × 1.15
열림 = abs(x - 정답 중심) < 3.2 그리고 z + extentZ >= 문 Z - 1.5
통과 = gateOpen 그리고 z - extentZ > 문 Z + 0.5
```
처음 열릴 때 정답 시도를 기록한다. Unity는 해당 문을 위로 5m 이동시킨다. 후미가 완전히 지나야 quizIndex를 1 늘리고 gateOpen을 해제하며 체크포인트를 문 Z + 8에 둔다. 문이 열린 직후에도 오답 차선으로 꺾으면 별도의 오답 충돌이 가능하다.

### 다시하기와 이어하기
다시하기는 start로 새 경기 전체를 만든다. resume은 챕터 2에서 우승자 없이 전멸했고 일시정지가 아닐 때만 가능하다. 배별로 시작 X와 checkpoint Z에 놓고 방향, 속도, 회전, 반동과 펄스를 지운다. 기존 경과 시간, 시도 기록과 통과한 문제는 남는다. 문 열림 상태와 일부 타이머도 유지되므로 문을 연 직후 사망하는 경우를 별도 검사한다.

### 결승선
퀴즈 코스는 현재 quizIndex가 정확히 3이어야 한다. 중심이 finish에 도달하면 finishTime을 저장하고 arriving으로 바꿔 입력과 일반 충돌을 멈춘다. 0.2m/s로 약 0.5초 동안 0.1m 더 간 뒤 finished가 된다. 같은 틱 동시 도착은 -2, 미결은 -1, 그 외 winner는 배 ID다. 나머지 배가 살아 있으면 running은 더 이어질 수 있다.

## 12. 코스 데이터와 퀴즈 설계
### 공개된 세 항로
|코스|결승 / 기본 반폭|선형과 좁은 구간|
|---|---|---|
|tutorial · 출발 항구|104m / 7m|Z 24~76의 사인 곡선, 진폭 3. Z 80~96 표본 반폭 4.2|
|chapter1 · 굽이치는 강|164m / 6.5m|Z 8 이후 76m 주기로 72m 굽이, 진폭 3.5. Z 116~136 반폭 4.8|
|chapter2 · 첫 번째 석문|240m / 9m|중심 X=0의 직선. 폭 18m에 두 선택 통로와 세 기둥|
|legacy · 시험용|110m / 별도 bank 함수|course=null. 초기 네트워크 시험용이며 공개 지도의 섬이 아니다.|

### 암초 좌표를 옮길 때
튜토리얼과 챕터 1은 (Z, 강 중심에서 X 오프셋)을 사용한다. 챕터 2는 절대 좌표다. 아래 표는 비교하기 쉽게 모두 Z를 먼저 적었다. 암초를 이동할 때는 courses.mjs에서 수정하면 BuildRocks가 상태의 좌표와 지름을 읽는다.

|코스|Z와 X의 쌍|반지름|
|---|---|---|
|튜토리얼|(62,-3.8), (74,+3.8)|0.85m|
|챕터 1|(36,-3.8), (56,+3.8), (80,-3.5), (100,+3.5), (144,±3.8)|1.05m|
|챕터 2|(76,-4), (84,+4), (148,+4), (156,-4)|1m|

### 챕터 2 문항과 복습
|질문|활성 / 문 / 복귀 Z|왼쪽 0|오른쪽 1|정답|
|---|---|---|---|---|
|주요 본문|20 / 56 / 64|`<main>`|`<header>`|왼쪽|
|주요 탐색 링크|92 / 128 / 136|`<article>`|`<nav>`|오른쪽|
|문서나 구역 바닥글|164 / 200 / 208|`<footer>`|`<section>`|왼쪽|

문제는 문 36m 전에 표시한다. attempts에는 quiz, choice, correct, time을 누적한다. UI는 시도한 문항만 세며 문항별 첫 선택의 정답 수와 전체 시도 순서, 정답, 해설을 배별로 보여 준다. 오답 후 체크포인트에서 맞혀도 첫 선택 결과는 바뀌지 않는다.

> 현재 문항 원본은 courses.mjs의 QUIZZES 배열이다. 서버 snapshot은 어느 배든 시도하기 전까지 answer와 explanation을 제외한다. 시도 후 두 팀에 공개되며 로컬 실행용 모듈에도 답이 들어 있다. 비공개 시험이나 부정행위 방지 용도로 설계되지 않았다.

## 13. Unity 씬과 경량 렌더링
### 시작할 때 만들어지는 것
OnlineBuild.Build는 빈 씬에 OnlineRace를 추가해 저장한다. OnlineRace.Start가 조명, 수면, 통나무, 좌석, 노, 카메라를 만들고 네트워크를 연결한다. 첫 state에서 BuildCourse가 강, 숲, 암초, 석문, 결승선을 만든다. 다른 챕터를 받으면 코스 루트를 교체한다. 동일 챕터 재시작은 tick 감소로 프레임과 카메라 상태를 초기화한다.

> 생성되는 OnlineRace.unity에 직접 소품을 배치하면 다음 빌드에서 덮어쓸 수 있다. 반복 배치는 BuildCourse, 수치와 충돌 대상은 courses.mjs, 모델은 Resources 원본을 수정한다. 씬 작업을 실험하려면 별도 테스트 씬을 사용한다.

### 구성 요소와 성능 기준
|항목|현재 설정|변경 시 관찰할 것|
|---|---|---|
|목표 프레임|60fps 목표, vSync 0, AA 0, 이방성 필터 끔|모바일 실측과 프레임 편차|
|조명|방향광 1개, 강도 0.54, 단색 환경광|숲의 명암과 캐릭터 가독성|
|그림자|Hard, 1024, 거리 24m, 캐스케이드 1|두 시점 렌더링 비용, 깜박임|
|원거리 제외|far 80m, 레이어 18은 45m, 19는 65m|새 오브젝트의 실제 레이어|
|수면|높이 -0.14, 수면·물살·Finish의 그림자 투사 제외|노 입수와 선체 마찰처럼 보이는지|
|흰 물살|진행 중 -Z로 16m/s, 대기 중 4m/s|문 쪽에서 카메라 쪽으로 흐르는지|

거리 컬링은 멀리 있는 대상의 그리기를 줄인다. 레벨 전체의 생성 비용과 메모리까지 자동으로 없애는 기능은 아니다. BuildCourse에서 양쪽 강변의 식생을 고정 시드로 생성한다. 튜토리얼은 먼 숲 배치를 줄인다. 좌우 모래띠와 풀밭은 Shore에서 생성한다.

### 에셋과 재질
Assets/JustRow/Resources 아래 Cenji는 통나무와 구조물 등, KayForest는 식생, ThumbBuddy는 캐릭터, RowingMotion은 노 동작, Wreck은 충돌 연출에 쓰인다. 프로젝트의 맵은 Legacy Shaders/Diffuse, 인물은 부드럽게 계산한 법선과 Specular를 사용한다. lilToon은 현재 게임 렌더링 경로에서 제외됐다. 셰이더 제거 최적화 시 OnlineBuild의 포함 목록과 실제 WebGL에서 분홍색 재질이 생기는지 확인한다.

## 14. 멀티플레이 지연과 3인칭 카메라
### 네 가지 시간 척도
|단계|기준|관찰 포인트|
|---|---|---|
|공용 시뮬레이션|초당 30틱|한 틱 약 33.3ms. 서버 타이머 지연은 별도다.|
|온라인 상태 전송|2틱마다 1회, 약 15Hz|일반 간격 약 66.7ms. 명령 직후 추가 송신도 있다.|
|보간|최근 최대 8개 상태, 목표 100ms 과거|원격 배 및 예측하지 않는 상태의 흔들림 완화|
|내 배의 예측|수동 온라인 조작 중|키를 누르는 즉시 먼저 표시하고 서버를 따라간다.|

예측은 Assets/JustRow/Online/RowPrediction.cs가 맡는다. Push는 마지막 동기화에서 0.45초 넘게 지났거나 쿨다운 중이면 입력을 받지 않는다. 허용하면 seq와 입력 시각을 저장하고 실제 운동과 같은 추진·회전 계산을 한다. 로컬, 자동 시연, 사망, 도착 중에는 이 수동 예측을 적용하지 않는다.

### 새 서버 상태를 받았을 때
1. 기존 예측을 현재 시각까지 진행하고 서버의 위치, 방향, 속력, 물살, 반동을 복사한다. ack 이하 순번과 0.6초가 지난 입력을 빼고 나머지 입력을 다시 적용한다.
2. 위치 오차는 지수 계수 12로 줄인다. 충격 횟수가 바뀌거나 마지막 동기화가 0.45초보다 오래됐거나 평면 오차가 1.5m를 넘으면 누적 오차를 즉시 지운다.
3. 서버 상태 이후 최대 0.18초까지만 예측하고 내부 적분 간격을 1/30초 이하로 나눈다. 퀴즈 정오답과 충돌·도착을 예측으로 확정하지 않는다.

### 멀미 방지 기준
|화면|카메라 오프셋 X, Y, Z|조준점 X, Y, Z|시야각|
|---|---|---|---|
|기본|0, 4.65, -6.35|0, 1, 1.32|49도|
|4인 협동|0, 5.85, -8.15|0, 1, 0.45|49도|
|로컬 대전 각 시점|0, 6.6, -10|0, 1, 2.5|56도|

FollowStableCamera는 LateUpdate에서 X만 SmoothDamp 0.32초로 추적하고 Z는 현재 배 위치를 사용한다. 카메라 높이와 각도는 고정한다. 초기화 또는 X 차이 20m 초과 시 앵커를 재설정한다. 배의 상하 움직임, 기울기나 선수 회전을 카메라 부모로 전달하지 않는다.

## 15. 캐릭터, 노, 하체와 파괴 연출
### 좌석과 움직임
RowingCharacter.Build가 ThumbBuddy 네 색의 FBX를 읽는다. 배 로컬 좌표에서 좌우 X는 ±0.49, 일반 배 Z는 1.04 - 1.55 × 좌석 번호, 긴 배는 1.95 - 1.24 × 좌석 번호다. 배 루트 스케일은 1.12다. 앞뒤로 엇갈려 서며 반폭과 반길이는 별도 판정값이다.

|움직임|구현 및 조정 기준|
|---|---|
|노 젓기|RowingMotion/Paddling 데이터에서 상체와 팔을 적용한다. 한 동작 0.46초, 손 위치로 노를 맞추고 입수 시 몸을 최대 36도 기울인다.|
|대기 호흡|색 순서대로 3.2, 4.1, 3.53, 3.84초 주기와 서로 다른 위상. 척추 높이 변화는 최대 0.038이다.|
|하체 고정|Legs Animator의 NoRaycasting 모드로 갑판 기준 발목 목표를 사용한다. 발이 밀리면 Balance와 모델 뼈 이름부터 확인한다.|
|배 반동|좌석별 젓기 기울기 0.34초, 충격 감쇠 연출 0.65초. 카메라 Y축과 분리한다.|
|캐릭터 재질|RowingArtImport가 ThumbBuddy의 법선을 145도 기준으로 계산한다. 색상과 광택은 RowingCharacter에서 확인한다.|

### Magica Cloth 2를 수정할 때
RowingCharacter.LowerBody.cs는 BoneSpring과 MeshCloth를 함께 쓴다. 뒤쪽 상단 안쪽은 Move, 주변부는 Fixed, 나머지는 Invalid다. 하단의 추가 스프링 영향 계수는 상단의 12%에서 시작한다. 하단을 자유 천으로 풀지 않는다. 노 진행률 13%와 54%에서 서로 다른 충격을 주며 마지막 젓기 뒤 SettleSeconds=0.52초 동안 감쇠한다.

LimitTravel은 시뮬레이션 뒤 양쪽 보조 뼈 높이 차이의 절반을 반대 부호로 적용한다. 수직 ±0.185m, 평면 0.109m로 제한한다. 다른 좌석이 젓거나 배가 떠내려갈 때 정지한 캐릭터의 반동이 계속되면 remaining과 fabric 블렌드 가중치를 확인한다. 인물끼리의 충돌로 배 운동을 계산하지 않는다.

### 사망에서 재시작까지
dead가 켜지면 BoatWreck이 현재 자세를 저장하고 Legs Animator를 잠시 끈다. WaterfallPoses.json의 개별 자세로 전환하며 Wreck/Hit 2 파티클과 부품을 움직인다. 1.55초 연출 후 wrecksDone 비트가 전달되면 client.html이 보이는 배의 연출 완료와 경기 종료를 확인하고 결과를 연다. 살아나면 원래 부품 위치와 자세를 복원한다. 암초 반동에는 폭발을 재생하지 않는다.

## 16. 웹 화면, 모바일, 소리와 저장 데이터
### 첫 화면에서 출항까지
public-index.html의 시작 화면에서 게임 시작을 누르면 screening 상태로 전환하고 음소거된 start.webm 또는 start.mp4를 재생한다. 스킵 버튼, Esc, 영상 종료, 재생 오류가 finishIntro로 모인다. 로딩이 멈추면 10초 타이머가 동작한다. setup 쿼리가 있으면 시작 화면을 건너뛴다. Unity 로고와 이 영상은 독립적이다.

플레이 설정에서 로컬/온라인, 키보드/터치, 협동/대전, 인원과 닉네임을 선택한다. 항해 지도에서 섬을 골라 client.html로 간다. 새 방 코드는 난수 4바이트를 8자리 대문자 16진수로 만든다. 온라인은 닉네임 제출 후 Unity 로딩을 시작한다.

### 닉네임과 재초대
닉네임은 NFC로 정규화하고 제어 문자와 꺾쇠를 지운 뒤 공백을 정리해 12 UTF-16 코드 단위로 자른다. 빈 값은 기본 이름으로 대체한다. Unity의 RowNamePositions가 좌석별 화면 좌표와 카메라 번호를 전한다. DOM 이름표에는 textContent를 쓰며 본인은 ‘나’로 표시한다.

설정 아이콘에서 현재 room, players, mode, chapter와 play=online만 담긴 링크를 복사한다. 닉네임이나 본인 조작 환경은 공유하지 않는다. 클립보드 권한이 없으면 선택된 링크를 직접 복사할 수 있다. 공유 지도는 setup=1과 partyMap=1을 사용하며 부모 창이 선택을 전달한다.

|저장 위치|키|무엇이 유지되는가|
|---|---|---|
|localStorage|just-row-chapters-v1|브라우저별 챕터 완료 표시. 계정 동기화 없음|
|localStorage|row-music-muted|조용히 설정|
|sessionStorage|row-music-time|페이지 전환 시 음악 재생 위치|
|sessionStorage|row-nickname, row-local-names|온라인 본인 이름과 로컬 이름 배열|
|sessionStorage|row-setup, row-controls|플레이 설정과 조작 선호|

### 아트와 모바일
art/ui/type.css는 제목·버튼에 Bagel Fat One, 일반 문구에 Jua, 이름에 Dongle Bold를 쓴다. forest.css와 atlas.css가 자연 배경과 섬 지도를 담당한다. sound.js가 lu-roro.mp3를 볼륨 0.32로 반복하며 지도 iframe에서는 중복 재생을 막는다. 모바일은 control 쿼리, 저장값, 포인터 또는 660px 이하 화면 순으로 판단한다. 터치 렌더 배율은 최대 1.5, 일반은 1이다. 작은 화면에서 패널, 이름표, 터치 영역의 겹침을 점검한다.

## 17. Unity WebGL 빌드 절차
### 변경한 파일에 따라 작업을 고른다
|변경|필요한 단계|
|---|---|
|C#, .jslib, 모델, 재질, Unity 설정|Unity 빌드 → 페이지 설치 → 서버 재시작 → 브라우저 확인|
|HTML, CSS, 음원, 지도 이미지|페이지 설치 후 브라우저 새로고침. 운영은 별도 패키징 필요|
|simulation, courses, local-play|단위 검사, 페이지 재설치와 Node 재시작. 예측 또는 3D 상수가 바뀌면 Unity도 빌드|
|방 이동, 서버 코드|두 서버 구현과 권한 검사. 서버를 다시 띄우고 별도 방에서 검증|

### PowerShell 예시
작업 루트에서 실행한다. 동일 프로젝트가 에디터에 열렸으면 먼저 변경 사항을 저장하고 닫는다. 아래 첫 줄은 이 PC의 경로이므로 각자 설치 위치에 맞춘다. 단순히 에디터에서 Play만 눌러서는 WebGL 브리지와 브라우저 통신을 검증할 수 없다.

```powershell
$unity = 'D:\Program\Unity\Unity Hub\Edit\6000.3.26f1\Editor\Unity.exe'
$root = (Get-Location).Path
$arg = '-batchmode -nographics -quit -projectPath "' + $root + '" ' +
       '-buildTarget WebGL -executeMethod JustRow.PredictionBuild.Run ' +
       '-logFile "' + $root + '\web-build-team.log"'
$p = Start-Process -FilePath $unity -ArgumentList $arg -WindowStyle Hidden -Wait -PassThru
if ($p.ExitCode -ne 0) { throw 'Unity build failed' }
Select-String ROW_ONLINE_WEB_BUILD_SUCCESS web-build-team.log
Get-Content Evidence/web-build.txt
node NetworkLab/install-pages.mjs
```

### 빌드가 하는 일
PredictionBuild.Run은 입력 예측과 카메라를 검사한 뒤 RowingLeanBuild.Run으로 네 색상 동작을 점검한다. OnlineBuild.Build가 대상 씬을 생성하고 WebGL을 Builds/Web에 쓴다. 초기 메모리는 128MB, 최대 512MB로 지정하며 Unity 자체 압축과 압축 해제 폴백은 꺼 둔다. 압축은 다음 단계의 운영 패키지에서 담당한다.

> Unity 기본 로고는 ProjectSettings/ProjectSettings.asset의 m_ShowUnitySplashScreen과 m_ShowUnitySplashLogo를 모두 0으로 둔다. 새 빌드 뒤에는 항상 install-pages를 다시 실행한다. Builds/Web/index.html을 직접 수정하면 다시 설치할 때 사라진다.

## 18. 운영 패키지와 장애 복구
### 배포 담당자용 순서
일반 개발 검증은 로컬에서 마친다. 아래 마지막 명령은 실제 서비스 교체다. 배포 권한이 있는 담당자가 작업 전 현재 릴리스와 이전 Worker 버전을 기록한다. 운영 중인 방이 있다면 세션이 끊길 수 있음을 알리고 배포 시간을 조율한다.

```powershell
$base = 'wss://just-row-jua.kfri-2-kfri.workers.dev/rowing'
node NetworkLab/package-public.mjs $base
if ($LASTEXITCODE -ne 0) { throw 'Packaging failed' }
Get-Content Builds/OnlinePublic/release.json
Set-Location NetworkLab
npx wrangler whoami
npx wrangler deploy --name just-row-jua
Set-Location ..
```

### 배포할 파일이 달라지는 이유
package-public.mjs는 Web.wasm과 Web.data를 gzip 레벨 9로 압축해 .bin 파일을 만들고 원본 둘은 .assetsignore에 등록한다. Worker는 원래 파일명 요청을 .bin으로 연결하고 Content-Encoding을 gzip으로, WASM은 application/wasm으로, 데이터는 application/octet-stream으로 응답한다.

운영 client.html에는 ROWING_RELAY와 빌드 파일 버전 쿼리를 넣는다. 버전은 WASM, 데이터, 주요 웹·서버 코드, UI와 폰트 등의 해시에서 만든다. 별도 release.json에는 버전과 지원 모드·챕터가 들어간다. /health의 고정 version 문자열과 실제 배포를 구별한다.

### 배포 후 통과 기준
1. https://isin.kr/Jua/release.json 과 로컬 release.json의 version을 비교한다. client.html과 압축이 풀린 Web.data, Web.wasm의 내용을 패키지 원본과 대조한다.
2. 시크릿 창에서 인트로, 스킵, 음소거와 로컬 플레이를 본다. 별도 온라인 방에서 닉네임 2개로 동시에 입장하고 방장 전용 이동, 재초대와 석문을 검증한다.
3. 4인 협동과 2대2는 실제 기기로 터치·키 입력과 두 팀의 화면, 재접속까지 확인한다. 운영 방 코드는 테스트에 재사용하지 않는다.

### 장애가 발생하면
대규모 접속 실패나 잘못된 판정이 확인되면 신규 배포를 멈추고 Worker 배포 기록에서 직전 정상 버전과 정적 자산의 일치 여부를 확인한다. 호환성을 검토한 뒤 이전 정상 배포로 복구하고 위 검사를 반복한다. 배포 버전 ID는 d9310c28-a1ab-42d1-9067-9f010f458bed다.

## 19. 자동 검사와 확인된 결과
### 재현 명령
02쪽의 서버가 8791에서 실행 중인 상태로 다른 PowerShell을 열고 작업 루트에서 실행한다. 테스트마다 기본 포트가 다르므로 ROWING_TEST_SOCKET을 꼭 맞춘다. 보고서 이름을 바꾸면 과거 측정값을 보존할 수 있다.

```powershell
node --test NetworkLab/*.test.mjs
$env:ROWING_TEST_SOCKET = 'ws://127.0.0.1:8791/rowing'
New-Item -ItemType Directory -Force Evidence | Out-Null
$env:ROWING_TEST_REPORT = 'team-chapters.json'
node NetworkLab/chapter-test.mjs
$env:ROWING_TEST_REPORT = 'team-stone.json'
node NetworkLab/chapter2-network-test.mjs
node NetworkLab/travel-check.mjs
node NetworkLab/reconnect-check.mjs
```

### 문서 작성 시 다시 실행한 결과
별도 Node 서버의 18961 포트에서 실행했다. 아래 수치는 해당 실행의 기록이다. 자동 조향을 사용한 완료 시간은 신규 이용자의 목표 시간으로 쓰지 않는다.

|검사|관찰한 결과|
|---|---|
|*.test.mjs|28건 통과, 실패 0. 운동, 코스, 석문, 충돌과 방 이동 포함|
|chapter-test|튜토리얼 16.60초 / 일치 246건, 챕터 1 20.87초 / 313건|
|chapter2-network-test|38.67초 / 일치 564건. 나루와 보라의 좌석 유지, 정답 3개|
|travel-check|2인 협동, 4인 협동, 2대2 각 3회 전환. 참가자 명령 차단과 명단 유지|
|reconnect-check|4인 대전 빈자리 복귀와 시간 보존, 상대 항해 중 재시작 차단|

### Unity에서 남긴 검사 자료
Evidence/lean-motion-check.txt에는 네 색상 × 49단계의 자세 검사와 최대 손잡이 오차 약 0.000000155m가 기록됐다. RowingLeanBuild는 손과 발의 오차 0.002m, 노 입수·복귀와 루프 이음새를 검사한다. row-prediction.txt의 첫 16.7ms 이동량은 일반 0.01410m, 4인 협동 0.00705m다. 네트워크 실측 지연값은 아니다.

> roles-test.mjs는 기본 주소가 운영 Worker이고 잘못된 정원의 HTTP 400을 기대한다. Node 개발 서버는 연결 후 닫는 방식이어서 같은 결과를 기대하면 안 된다. 실제 노트북 네 대와 모바일 기기 조합은 이번 문서 작성 중 재시험하지 않았다.

## 20. 팀 플레이테스트와 오류 진단
### 병합 전 수동 체크리스트
|재현 절차|통과 기준|
|---|---|
|첫 방문 후 시작, Esc, 다시 시작|기본 Unity 로고가 없고 자체 인트로를 건너뛸 수 있다. 음원이 겹치지 않는다.|
|두 사람이 한쪽만, 양쪽 동시에 젓기|담당 좌석만 젓고 회전 방향이 맞는다. 대기자는 호흡만 한다.|
|챕터 2 출항 후 아무 키도 누르지 않기|배가 +Z로 밀리고 흰 표시가 -Z로 빠르게 지난다. 퀴즈 전후 속도가 달라진다.|
|암초에 정면·사선 접촉 후 연타|사망 없이 튕긴다. 접촉 유지 중 매 프레임 충격이 중복되지 않는다.|
|강둑에 선수 모서리만 대기|bank 사망. 폭발과 다른 포즈가 끝난 뒤 재시작 창이 나온다.|
|문 중앙 기둥에 걸린 뒤 정답으로 이동|기둥에서 반동 후 조향할 수 있다. 후미까지 지난 뒤 체크포인트가 바뀐다.|
|오답 후 복귀하고 정답으로 재통과|오답 기록이 남고 리뷰에 시도 순서, 첫 선택 점수와 해설이 보인다.|
|결승선에서 계속 입력|선체가 10cm 더 이동하고 고정된다. 끝난 배가 다시 회전하지 않는다.|
|온라인에서 참가자와 방장이 각각 지도 조작|참가자는 선택 불가. 방장이 이동하면 같은 인원과 좌석이 유지된다.|
|2대2 한 배 탈락, 팀원 이탈 및 재접속|상대가 진행 중이면 리셋할 수 없다. 인원 복구 후 방장이 이어서 출항한다.|

### 증상으로 원인 좁히기
- 흰 화면이나 파일 404가 뜬다. Builds/Web/Build 유무, install-pages 실행 여부, /Jua 기준 경로, WASM MIME과 gzip 헤더를 차례로 확인한다.
- 배가 늦게 움직인다. 키 입력과 0.22초 쿨다운, ack 왕복, state 수신 간격, 예측 활성, 모바일 프레임 저하를 따로 본다. ping 전송 주기 1초는 입력 지연 시간과 다르다.
- 벽이 보이기 전에 죽는다. 캐릭터 발 위치 대신 네 모서리의 cx·cz와 해당 Z에서 보간한 강폭을 기록한다. 긴 배와 짧은 배를 같은 각도에서 비교한다.
- 결과 창이 안 뜬다. winner, 모든 배의 dead, visibleMask, wrecksDone, paused 순서로 확인한다. 한 팀만 탈락한 대전에서는 기다리는 동작이 정상이다.

## 21. 세 명이 동시에 작업하는 방법
### 제안하는 분업
아래는 충돌을 줄이기 위한 작업 단위다. 실제 담당자는 팀에서 정한다. 한 사람이 여러 영역을 수정하면 PR에 양쪽 영향과 확인 결과를 남긴다.

|영역|주요 수정 파일|다른 담당자와 합의할 내용|
|---|---|---|
|Unity와 아트|Assets/JustRow, 모델, 재질, 카메라, Editor 검사|판정 크기, 입력 예측, 화면 좌표와 연출 완료 신호|
|게임 규칙과 서버|courses, simulation, room-navigation, server, cloud-worker|상태 필드, 서버 권한, 단위와 오류 응답|
|웹 UI와 QA|public-index, client, art/ui, local-play, 테스트 시나리오|입력 규약, 모드 조합, 지도 잠금과 모바일 레이아웃|

### 첫 소스 등록 제안
- 현재 비공개 저장소는 codyssey-kr/4week-hackerton-Bbosirak이다. 이전 확인 시 netrunnerr25는 쓰기 권한, EMEM-Kim은 초대 대기였다. 작업 시작 전 실제 수락 여부와 패키지 사용 범위를 다시 확인한다.
- Assets와 짝이 되는 .meta, Packages의 매니페스트와 잠금 파일, ProjectSettings, NetworkLab 원본, 문서와 필요한 라이선스 고지를 포함한다. 외부 WebServer 참조를 유지한다면 상대 경로가 맞도록 배치한다.
- Library, Temp, Obj, Logs, UserSettings, node_modules, Builds, 자동 생성 로그, 개인 설정, 토큰과 .env는 일반 소스 커밋에서 제외한다. Evidence는 필요한 검사 요약만 골라 공유한다. 원본 편집 파일과 대용량 바이너리는 버전 정책을 합의한다.
- Magica Cloth 2, Legs Animator, Easy Wall Collider, Toon Projectiles 등은 구매 계정, 팀원별 이용 자격과 원본 공유 허용 범위를 확인한다. 설치가 필요한 경우 패키지 버전과 로컬 수정 내역을 남긴다. 음악 및 폰트도 출처와 배포 조건을 함께 관리한다.

### 병합 순서 제안
1. 최신 main에서 기능별 브랜치를 만든다. 예를 들어 feat/river-03, fix/gate-contact처럼 작업을 나눈다. 동일한 FBX, 씬, 프리팹은 수정자를 먼저 합의한다.
2. PR에 목적, 수정 파일, 로컬·온라인 영향, 재현 경로, 예상 결과, 테스트 로그, 화면 변경 전후를 첨부한다. 패킷 변경은 구버전 탭 처리도 적는다.
3. 다른 팀원이 깨끗한 사본에서 설치와 빌드를 재현한다. 병합 뒤 한 명이 배포하고 버전과 복구 기준을 기록한다. 이 문서 작성 과정에서는 GitHub에 게임 소스나 문서를 올리지 않았다.

## 22. 다음 챕터 개발과 남은 기획
### 기능 범위를 혼동하지 않기
|현재 구현|추가 설계가 필요한 부분|
|---|---|
|튜토리얼, 굽이치는 강, 첫 번째 석문|후속 챕터의 코스, 난이도, 아트와 새로운 학습 주제|
|고정 HTML 3문제와 통과 후 해설|완료 미션 개별 선택, 미션 코드 기반 문항 DB, 출제 조합|
|브라우저별 완료 표시와 경기 중 기록|로그인, 팀 기록 영속화, 동일 정원·미션 조합의 명예의 전당|
|방 코드와 빈자리 배정|계정 기반 방장 소유, 고정 자리 복귀, 명시적 방장 위임|

### 챕터 3을 추가한다면
1. courses.mjs의 CHAPTERS와 makeCourse에 고유 ID와 코스를 추가한다. 첫 표본은 시작 전, 마지막 표본은 결승 뒤까지 4m 간격으로 둔다. 결승 Z를 표본에 맞춰 선과 배너 중심도 확인한다.
2. 문항은 ID와 배열 순서를 정렬하고 activate, z, question, options, answer, explanation을 채운다. 두 선택지를 유지한다면 차선마다 선체 폭과 회전 여유를 검토한다. 통과 후 복귀 Z + 8 주변에 암초가 겹치지 않게 한다.
3. simulation.mjs의 quizIndex===3, 챕터 2 전용 물살과 resume 조건을 코스 데이터 기반으로 바꾸는 방안을 검토한다. 출제 수가 3이 아닌 경우 UI의 /3 표기와 결과 조건도 같이 수정한다.
4. local-play.mjs의 nextChapter, room-navigation.mjs의 order, client.html의 names·nexts, public-index.html의 섬 버튼·chapters, atlas.css의 위치, package-public.mjs의 릴리스 목록을 맞춘다.
5. OnlineRace.BuildCourse의 석문 폭과 X 좌표, 표지판, 숲 배치를 점검한다. 문이 굽은 강 위에 있다면 현재 고정 X 방식 대신 서버와 Unity 양쪽에서 같은 중심과 회전을 사용하도록 설계한다.
6. 2인 협동, 4인 협동, 2대2를 각각 로컬과 온라인에서 검증한다. 자동 주행으로 통과 가능성을 확인한 뒤 처음 하는 두 사람이 설명 없이 완주할 수 있는지 직접 관찰한다.

### 다음 회의에서 정할 세 가지
- 소스 전달 방식과 플러그인 설치 절차를 확정하고 팀원 PC에서 첫 빌드를 만든다.
- 대전에서 상대팀 정답 공개 시점, 자동 시연의 기록 인정 여부, 첫 완주 이후 남은 배의 처리 기준을 정한다.
- 다음 미션의 학습 목표와 문제 수를 먼저 정하고 문 사이 거리, 물살, 실패 후 복귀 지점을 조정한다.

기준 자료 · ProjectSettings, Assets/JustRow, NetworkLab 소스와 테스트, Builds/OnlinePublic/release.json, Evidence의 출력물을 대조했다. 과거 실험 문서의 2인 대전, 110m 기본 강, 하체 감쇠값은 현재 공개 규칙과 구분한다.

## 23. 기능별 소스 색인
줄 번호는 2026년 12월 16일 작업 사본 기준이다. 파일이 바뀌면 표의 함수나 변수명을 검색한다. 웹 파일은 NetworkLab/, Unity 파일은 Assets/JustRow/ 아래에서 찾는다.

### 웹과 규칙
|바꿀 내용|파일|검색어와 시작 줄|
|---|---|---|
|문제와 물길|courses.mjs|QUIZZES 2, makeCourse 7, riverAt 33|
|경기와 복귀|simulation.mjs|makeRace 10, startRace 22, resumeRace 37|
|추진과 반동|simulation.mjs|stroke 42, gateContact 56, rebound 68|
|게임 진행|simulation.mjs|step 84, b.current 108, wrong 125|
|충돌과 결승|simulation.mjs|rock 144, cx 162, touching 171, arriving 182|
|상태 전달|simulation.mjs|snapshot 189, attempted와 정답 제외 로직|
|운영 방|cloud-worker.mjs|RowRoom 34, broadcast 37, fetch 38, message 65|
|공유 지도|room-navigation.mjs|roomView 4, roomNavigation 10|
|터치와 초대|client.html|paddle 130, refreshInvite 151|
|지도와 결과|client.html|syncMap 183, rowState 242, displayQuiz 285, 결과 293 이후|
|배포|package-public.mjs|version 16, gzipSync 17, ROWING_RELAY 25|

### Unity 표시와 제어
|바꿀 내용|파일|검색어와 시작 줄|
|---|---|---|
|브라우저 연결|Online/RowingSocket.jslib|RowNetConnect 6, RowNetSend 26|
|배 생성과 입력|Online/OnlineRace.cs|Start 40, OnNetwork 97, Stroke 134|
|시점과 코스|Online/OnlineRace.cs|FollowStableCamera 209, BuildCourse 294|
|강변과 암초|Online/OnlineRace.cs|BankWall 364, Shore 395, BuildRocks 406|
|예측과 보정|Online/RowPrediction.cs|Push 18, Sync 31, Advance 49|
|인물과 노|RowingCharacter.cs|Build 44, BeginFall 117, PosePaddling 176|
|하체와 천|RowingCharacter.LowerBody.cs|LimitTravel 20, Recoil 45, Balance 199|
|파괴와 복원|Online/BoatWreck.cs|Settled 19, Step 62|

> 예시 · 암초가 억울하게 닿는다는 제보가 오면 courses.mjs의 반경, simulation.mjs의 144행 근처 최근접점, OnlineRace.cs의 BuildRocks가 그린 크기를 같은 좌표로 비교한다. 수정한 뒤 contact-regression.test.mjs와 양쪽 화면을 확인한다.
