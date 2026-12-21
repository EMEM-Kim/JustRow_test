# 미션지 동기화

기존 Codespace에서 GitHub Codespaces secret `MISSION_CHECKLIST_PASSWORD`를
`JustRow_test`에 연결한 뒤 Codespace를 다시 시작합니다. 미션지 비밀번호는 이
secret에 저장합니다. 게임 서버를 한 번 실행해 기존 게임 DB를 초기화한 다음 아래를 실행합니다.

```sh
npm run missions:setup
```

이 명령은 원문 수집에 필요한 Chromium을 설치하고 첫 동기화를 수행합니다.
서버는 실행을 시작할 때와 이후 매시간 마지막 성공 시각을 확인합니다.
성공한 지 하루가 지났으면 새 원문을 수집합니다. 수집이 중단되면 다음 시간에
다시 시도합니다. Codespace가 중지되어 있으면 다음에 서버를 실행할 때 확인합니다.
즉시 동기화하려면 `npm run missions:sync`를 실행합니다.

코드가 같은 원문은 한 행에 저장하고, 공백 차이를 제외한 내용이 바뀌면 검토 대기로
표시합니다. 첫 동기화의 기존 코드도 원문 검토 목록에 표시되며 게임의 기존 문항은
계속 사용할 수 있습니다. 동기화에 빠진 기존 항목이나 이미 출제된 문항은 보존됩니다.

```sh
npm run missions:review
npm run missions:review -- B1-1
npm run db:missions -- B1-1
```

첫 명령은 원문과 검토 상태의 목록을, 두 번째 명령은 원문과 버전을, 세 번째 명령은
실제로 출제 중인 문항을 보여줍니다. 개발자가 개념 문제를 작성하고 팀 검토를 마친 후,
검토한 원문 버전과 문항을 다음과 같은 JSON으로 준비합니다. 정답은 0부터 시작합니다.

```json
{
  "code": "B1-1",
  "revision": "missions:review 결과에 표시된 revision",
  "questions": [
    {
      "concept": "CSS",
      "question": "CSS 변수 이름의 접두사는 무엇인가요?",
      "options": ["--", "##"],
      "answer": 0,
      "explanation": "CSS 사용자 지정 속성의 이름은 하이픈 두 개로 시작합니다."
    }
  ]
}
```

`npm run missions:approve -- 검토한파일.json`을 실행하면 원문 버전이 일치할 때만
출제 DB에 추가합니다. 질문의 유니코드 표현과 연속 공백을 정규화해 기존 문제와
같은 질문은 건너뜁니다. 의미가 비슷한 다른 문장은 팀 검토에서 판단합니다.
