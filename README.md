# 그냥 저어

제1회 4주 해커톤 · 뽀시락 팀의 실시간 협동 항해 퀴즈 게임

**[게임 플레이](https://isin.kr/Jua)** · [공동 작업 명세](명세/JustRow-Git-Team.md) · [장애물 제작](Docs/장애물-맵-제작.md) · [세이렌 모델 및 출처](Docs/세이렌-연출.md)

튜토리얼에서 양쪽 노를 맞춰 젓고, 챕터 1 세이렌 해협에서 정답 터널 5개를 통과합니다. 협동은 한 배에 2명 또는 4명, 대전은 두 배에 2명씩 탑승합니다.

## 내 컴퓨터에서 실행

Node.js 24와 npm을 설치한 뒤 아래 명령을 실행합니다. 저장소에 WebGL 빌드가 포함되어 있어 이 단계에서는 Unity를 설치할 필요가 없습니다.

~~~sh
git clone https://github.com/codyssey-kr/4week-hackerton-Bbosirak.git
cd 4week-hackerton-Bbosirak
npm ci
npm start
~~~

[로비](http://127.0.0.1:8791/) 또는 [2인 튜토리얼](http://127.0.0.1:8791/client.html?chapter=tutorial&mode=coop&players=2&play=local)을 엽니다. 출항 후 로컬 2인은 A와 L을 사용합니다. 온라인은 두 브라우저에서 같은 방에 접속하고 각자 Space로 조작합니다. 기본 서버는 이 컴퓨터에서만 접속할 수 있습니다.

## 수정과 검증

| 작업 | 위치 |
| --- | --- |
| 캐릭터, 노, 카메라, 충돌 연출 | Assets/JustRow 및 Online/OnlineRace.cs |
| 공통 장애물과 데모 씬 | Assets/JustRow/SharedObstacles |
| 물리 판정, 문제, 맵 | NetworkLab/simulation.mjs, courses.mjs, maps/ |
| 로비, 항해 화면, 소리 | NetworkLab/public-index.html, client.html, art/ |
| 로컬 서버와 운영 서버 | NetworkLab/server.mjs, cloud-worker.mjs |
| 팀 문서 | 명세/ 및 Docs/ |

웹 파일을 수정하면 npm run prepare:web을 실행한 뒤 브라우저를 새로고침합니다. 서버 코드가 바뀌면 npm start를 다시 실행합니다. Builds/Web의 생성된 페이지를 직접 수정하면 덮어씁니다.

- npm test는 시뮬레이션과 방 이동 규칙을 검사합니다.
- npm run test:web은 로컬 서버를 별도로 띄우고 빌드 파일 및 두 클라이언트의 챕터 1 자동 완주를 검사합니다. 약 1~2분 걸립니다.
- npm run package:web은 Builds/OnlinePublic에 배포 파일을 만듭니다. 이 명령만으로 운영 사이트가 바뀌지는 않습니다.

## Unity 원본 작업

Unity 6000.3.26f1과 WebGL Build Support를 사용합니다. 공개 저장소는 편집용 의존성 일부를 제외합니다. **Unity Hub에서 열기 전에** 아래 복원을 먼저 진행하세요. 원본 없이 열면 플러그인 참조로 인해 컴파일이 실패할 수 있습니다.

1. 팀에서 사용 권한을 확인한 원본 Unity 프로젝트 폴더를 준비합니다. Magica Cloth 2, Legs Animator, Easy Wall Collider, Toon Projectiles 관련 리소스, KayForest, Mixamo 노 젓기 데이터, 배너 연출용 원본 등이 필요합니다. 개별 플러그인을 설치하는 것만으로는 팀에서 가공한 데이터까지 복원되지 않습니다.
2. 저장소 루트에서 아래 명령을 실행합니다. 인수는 Assets 폴더의 부모 경로입니다. 스크립트는 목록에 있는 누락 파일만 복사하고 기존 파일은 유지합니다. 두 번째 명령으로 SHA-256 일치 여부를 확인합니다.

~~~sh
node Tools/restore-unity.mjs "D:/Team/JustRow"
node Tools/restore-unity.mjs
~~~

3. missing과 different가 모두 0이면 저장소 루트를 Unity Hub에서 엽니다. 항해 씬은 Assets/JustRow/Online/OnlineRace.unity입니다. 맵 실험은 Assets/JustRow/SharedObstacles/ObstacleDemo.unity에서 진행합니다.
4. 에디터를 닫고 프로젝트 루트에서 PowerShell로 빌드합니다. Unity.exe 경로는 설치 위치에 맞춥니다.

~~~powershell
$unity = "C:/Program Files/Unity/Hub/Editor/6000.3.26f1/Editor/Unity.exe"
& $unity -batchmode -nographics -quit -projectPath "$PWD" -buildTarget WebGL -executeMethod JustRow.RiverTools.Build -logFile "$PWD/build.log" | Out-Host
if ($LASTEXITCODE -ne 0) { throw "Unity build failed" }
npm run test:web
~~~

## 운영 배포

운영 경로는 /Jua이며 대소문자를 구분합니다. Worker가 /rowing WebSocket과 정적 파일을 처리하며 방별 상태는 Durable Objects에서 관리합니다. 운영 권한이 있는 담당자만 Cloudflare 계정을 확인하고 진행합니다.

~~~sh
npm run package:web
npx wrangler@4 whoami
npx wrangler@4 deploy --config NetworkLab/wrangler.jsonc
~~~

배포 대상은 just-row-jua입니다. 별도 인스턴스를 만들 때는 Worker 이름, package:web의 WSS 주소와 허용 Origin, 도메인 라우팅을 함께 확인하세요. 계정 인증과 기존 도메인의 외부 설정은 Git에 포함되지 않습니다. GitHub에 push해도 자동 배포되지 않습니다.

## 파일 사용 범위

프로젝트에 포함된 폰트와 모델의 라이선스는 각 리소스 폴더와 Docs에 있습니다. 인어 모델은 hasp의 [mermaid (lowpole)](https://sketchfab.com/3d-models/mermaid-lowpole-45815482b608431a831f26561adcf13a)를 가공했습니다([CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)). 공개 저장소에 제3자 패키지 원본, 개인 인증 파일, 로컬 설정을 커밋하지 마세요. 이전 실험 기록과 실행 방법이 다를 때는 이 문서를 우선합니다.

## 개인 모드 기록

Node.js 24에서 위 로컬 실행 순서를 따른 뒤 로비의 **개인 기록 · 로그인 / 회원가입**을 엽니다. 아이디로 가입하고 로그인한 뒤 로컬 협동 2명을 선택합니다. 한 계정이 같은 기기에서 A와 L 두 좌석을 사용합니다. 게임 서버가 노 입력을 받아 기존 시뮬레이션을 실행합니다. 튜토리얼 수동 완주 시 세이렌 해협이 열리고 계정 화면에서 맵별 최단 기록을 볼 수 있습니다. 자동 시연은 이력에만 저장합니다.

계정과 기록은 기본적으로 Records/game-records.sqlite에 저장합니다. ROW_DB로 경로를 바꿀 수 있습니다. 서버 시작 시 실제 makeCourse 결과에서 튜토리얼과 세이렌 해협의 문항을 읽습니다. 개인 모드의 입력과 결과는 같은 출처의 /rowing?personal=1 연결을 사용합니다.

로컬 통합 검증은 저장소 루트에서 아래 명령을 실행합니다. 임시 DB와 별도 포트에서 실제 속도로 두 맵을 주행하므로 약 2분이 걸립니다.

~~~sh
node --test Tools/personal-records.test.mjs
~~~

Cloudflare에서 이 기능을 사용하려면 이 브랜치의 Node 게임 서버를 영구 디스크와 HTTPS·WebSocket을 지원하는 호스트에 배포하고 ROW_SECURE_COOKIE=1로 설정합니다. Worker의 RECORDS_ORIGIN에 해당 HTTPS 서버 주소를 설정하면 /Jua/records/ 및 개인 WebSocket 요청이 전달됩니다.

## GitHub Codespaces 테스트

이 브랜치에서 Codespace를 열고 PORTS 목록의 8791을 브라우저로 엽니다. 게임과 계정 화면은 같은 주소를 씁니다. 서버 로그는 /tmp/justrow-server.log에 있습니다. 계정 화면(/records/account)에서 가입·로그인하고 로비로 이동합니다. 로컬 협동 2인에서 튜토리얼을 직접 완주하면 다음 맵과 계정별 랭킹을 확인할 수 있습니다.

Codespaces 터미널에서 아래 명령으로 방금 플레이한 DB를 읽습니다.

~~~sh
node Tools/inspect-records.mjs
~~~

accounts는 계정, missions는 문항, clears는 완주한 맵, finishes는 최근 경기 결과, personalBest는 맵별 최고 시간(ms)입니다. 쿠키·비밀번호 해시는 출력하지 않습니다. 기존 통합 테스트는 별도 임시 DB를 사용합니다. 실제 플레이 DB는 이 Codespace의 Records/game-records.sqlite에 저장되며 Codespace 삭제 시 함께 삭제됩니다.
## 판별 퀴즈 출제와 검토

출항 화면에서 미션 범위를 선택한다. 초기 데이터는 게임의 HTML 문항 8개를 B1-1로 분류했다. 선택한 범위 내 DB 문항 중 게이트 수만큼 추첨하고 각 게이트의 선택지 순서를 고정한다. 개인 모드와 같은 기기 플레이는 같은 탭에서 2분 안에 재접속하면 서버에 보관한 판을 이어간다. 온라인 방도 빈 방이 된 뒤 2분간 진행 중인 판을 유지한다. 서버 프로세스 재시작 시 주행 위치는 복구되지 않으며 DB에는 확정된 출제표가 남는다.

Codespace가 시작되면 임시 계정으로 실제 미리보기 서버에 로그인해 두 맵을 주행한다. 2~3분 뒤 터미널에서 아래 명령으로 결과와 같은 SQLite 파일의 기록을 비교할 수 있다. 완료한 검증은 같은 Codespace에서 반복 자동 실행하지 않는다.

~~~sh
cat /tmp/justrow-review.log
node Tools/inspect-records.mjs
~~~

후속 맵은 Docs/후속-맵-설계.md의 설계안으로 검토한다.

## 미션 코드별 문제은행

출항 화면에서 미션 코드·제목을 선택하면 서버가 그 코드 안에서만 문항을 뽑는다. 원본 도구학습 13개와 심화과정 11개를 대상으로 각 5개의 게임용 질문·선택지·정답·해설을 작성했다. 근거 자료는 [미션 평가 체크리스트](https://mission-checklist-ten.vercel.app/)와 [심화과정 미션 원문](https://mission-checklist-ten.vercel.app/advanced)이다. 원본 과제를 게임에 맞게 각색한 정적 문항이며 서버 실행에 외부 사이트 접속이 필요하지 않다.

Records/mission-bank.json의 문제 ID를 기준으로 시작 시 SQLite에 반영한다. 기존 B1-1 HTML 8문항을 포함해 B1-1은 13개, 다른 코드는 각 5개다. 실행 중인 Codespace에는 테스트 브랜치에서 git pull --ff-only 후 Codespace를 중지했다가 다시 시작해 적용한다. 계정과 기존 완주 기록은 같은 Codespace의 DB에 유지된다.
