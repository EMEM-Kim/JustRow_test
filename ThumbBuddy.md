# ThumbBuddy 적용 메모

게임은 Assets/JustRow/Resources/ThumbBuddy의 FBX 4개를 좌석에 배치한다. RowingCharacter.cs가 바인드 포즈를 복원하고 척추와 양팔에만 패들 동작을 적용한다. RowingCharacter.LowerBody.cs의 Balance에서 발목 목표를 갑판 좌표로 저장하고 Legs Animator에 전달한다.

## 반동 조절

- Recoil은 자기 좌석의 노 입력과 골반의 좌우 이동량에만 반응한다. 대기 중 반복 동작은 없다. 마지막 스트로크가 끝나면 0.34초 동안 반동을 줄이고 메시 천의 가중치를 0으로 설정한다.
- catchPull과 release는 진행률 13%, 54%에서 좌우 반대 방향으로 힘을 가한다. 상단의 반동 가중치는 100%, 하단은 15%다. 엉덩이 메시의 상단 안쪽은 Move, 가장자리는 Fixed, 나머지는 Invalid로 지정한다. 캐릭터 간 콜라이더와 천의 상호 충돌은 꺼져 있다.
- 두 손으로 잡은 노와 척추를 함께 최대 36도 기울인다. RowingLeanBuild 검사는 각 색상별 49개 자세에서 노 끝의 입수와 복귀, 발목 및 손잡이 위치를 확인한다.
- LimitTravel은 Magica Cloth 2 계산 직후 두 보조 뼈의 높이 차이를 양쪽에 반씩 반대 부호로 적용한다. 골반을 기준으로 수직 18.5cm, 수평 10.9cm까지 움직인다. 배 이동, 충돌 판정, 카메라에는 적용하지 않는다.
- 온라인과 로컬의 강변 판정은 NetworkLab/simulation.mjs에서 처리한다. OnlineRace.BankWall은 같은 좌표로 경계 표시와 Easy Wall Collider를 만든다.

## 패키지 업데이트 시 확인

- Magica Cloth 2의 ClothProcess.RunBuildStep은 WebGL에서 스레드 없이 실행한다. 대기 지점은 Task.Yield를 쓴다.
- Legs Animator와 공유 코드의 Unity 6 물리 형식 및 AnimatorUpdateMode 이름을 갱신했다. 빈 드롭 이벤트 의존성을 제외했다.
- EasyWallCollider의 경계 생성 메서드는 플레이어 빌드에 포함하도록 조건부 컴파일 범위를 변경했다.
- lilToon은 ArtSource/DisabledToon에 보관한다. 맵은 Unity Legacy Shaders/Diffuse를 사용한다. ThumbBuddy FBX만 145도 기준으로 법선을 다시 계산하며 Legacy Shaders/Specular 재질로 약한 하이라이트를 더한다. OnlineRace에서 방향광 하나, 1024 그림자 맵, 거리 24m를 지정한다. 수면은 그림자를 받으며 물살 표시는 그림자를 만들지 않는다.

## 검사

Unity 배치 모드에서 WebGL 대상으로 JustRow.BuddyCheck.Run을 -quit 없이 실행하면 플레이 모드에서 대기와 노 젓기, 발목 오차, 시뮬레이션 변위를 측정하고 종료한다. JustRow.PredictionBuild.Run은 네 색상별 자세와 손잡이, 카메라 검사를 거쳐 웹 빌드를 만든다. 이후 node NetworkLab/install-pages.mjs로 게임 페이지를 복사한다.

## 사망과 재시작

- BoatWreck은 해당 배의 dead 값이 참일 때 1.55초 동안 파괴 동작을 보여준다. 암초 반동에는 발동하지 않는다. 온라인과 로컬 모두 Unity가 wrecksDone을 보내면 client.html에서 다시하기 창을 연다.
- Hovl Studio Toon Projectiles의 Hit 2와 텍스처를 사용한다. WebGL에서는 파티클의 재질을 생성할 때 Unity 기본 Additive와 Alpha Blended로 연결한다. 프리팹 원본의 Shader Graph 재질은 포함하지 않았다.
