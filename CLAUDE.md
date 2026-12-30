# claude1 작업 규칙

Unity 6000.7.1f1 / URP 17.7 / Input System / `com.unity.pipeline` 1.2.0.
씬: `Assets/Scenes/SampleScene.unity`

## 완료 보고 기준 (필수)

**Console 오류 0개, 화면 확인 후 완료 보고.**

1. 컴파일이 끝난 뒤 `console status`에서 `groundTruth.consoleErrors`가 0이고 `compilationFailed`가 false인지 확인한다.
2. 동작이 바뀌었으면 Play Mode에 들어가 직접 동작시켜 보고, Game 뷰를 캡처해 눈으로 확인한 뒤 Play Mode를 끈다. 캡처는 `Screenshots/`에 저장한다.
3. 씬·UI만 바뀌었어도 화면을 캡처해 확인한다.
4. 둘 중 하나라도 확인하지 못했으면 "완료"라고 하지 않고, 무엇을 못 했는지와 이유를 말한다.
5. Console을 지워서(clear) 오류 0개를 만들지 않는다. 원인을 고친다.

## 에디터 연결

- Unity CLI(`unity`)가 있으면 프로젝트 폴더에서 `unity command <group> <name>`을 쓴다.
- 없으면 Pipeline 서버에 HTTP로 직접 접속한다.
  - `Library/Pipeline/.unity-pipeline-port`에서 `port`와 `evalToken`을 읽는다.
  - `http://127.0.0.1:<port>/api/exec`에 `Authorization: Bearer <evalToken>`으로 `{"argv": [...]}`를 POST한다 (`localhost`는 안 됨).
  - 토큰은 출력하거나 파일에 저장하지 않는다.
- 참고 문서: `Library/PackageCache/com.unity.pipeline@*/Documentation~/`
- 에디터가 응답하지 않으면 컴파일 중이거나 모달 창이 떠 있는지 확인한다 (`/api/status`).

## 작업 규칙

- 요청받은 것만 바꾼다. 관련 없는 에셋·설정은 건드리지 않는다.
- 도구나 패키지를 설치하기 전에 먼저 묻는다.
- 씬·프리팹·에셋은 YAML을 직접 고치지 말고 에디터(Pipeline 명령)를 통해 바꾼다.
- `Assets/` 안의 파일을 옮기거나 지울 때는 `.meta`를 함께 처리한다.
- 입력은 Input System(`Keyboard.current`, Input Actions)을 쓴다. `Input.GetKey`/`GetAxis`는 쓰지 않는다.
- 저장하지 않은 씬 변경을 버리지 않는다.
- 커밋은 요청받았을 때 한다. `.meta` 파일은 항상 함께 커밋한다.
