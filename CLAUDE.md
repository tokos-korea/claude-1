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

공식 Unity CLI 1.4.0(`winget install --id Unity.CLI`)을 쓴다. 명령은 프로젝트 루트에서 실행한다.

```powershell
unity pipeline editors --json        # 이 프로젝트의 에디터 확인 (isReachable, safeMode)
unity command editor status          # ready / compiling / blocked_by_dialog
unity command                        # 명령 그룹 목록
unity command <group>                # 그룹의 명령과 옵션
unity command scene get_hierarchy    # Hierarchy 읽기
```

작업과 확인에 쓰는 명령:

```powershell
unity command editor set_auto_tick --enabled true    # 에디터가 비활성 창이어도 갱신. 작업 후 false로 되돌린다
unity command script recompile --wait                # C# 수정 후 컴파일
unity command console status
unity command console get --level error
unity command editor.playmode start                  # 확인 후 stop
unity command capture game_view --output-path Screenshots/check.png
```

- 명령은 추측하지 말고 목록에서 확인한다. 전용 명령이 있으면 `script eval`보다 먼저 쓴다.
- `safeMode.detected`가 true면 컴파일 오류로 Safe Mode인 상태다. 재시도하지 말고 알린다.
- `blocked_by_dialog`면 창 내용을 알리고, 버튼은 임의로 누르지 않는다.
- `Library/Pipeline/.unity-pipeline-port`의 토큰은 출력하거나 파일에 저장하지 않는다.
- 참고 문서: `Library/PackageCache/com.unity.pipeline@*/Documentation~/`

## 작업 규칙

- 요청받은 것만 바꾼다. 관련 없는 에셋·설정은 건드리지 않는다.
- 도구나 패키지를 설치하기 전에 먼저 묻는다.
- 씬·프리팹·에셋은 YAML을 직접 고치지 말고 에디터(Pipeline 명령)를 통해 바꾼다.
- `Assets/` 안의 파일을 옮기거나 지울 때는 `.meta`를 함께 처리한다.
- 입력은 Input System(`Keyboard.current`, Input Actions)을 쓴다. `Input.GetKey`/`GetAxis`는 쓰지 않는다.
- 저장하지 않은 씬 변경을 버리지 않는다.
- 커밋은 요청받았을 때 한다. `.meta` 파일은 항상 함께 커밋한다.

## 기획과 아트

- 기획은 `docs/GDD.md`, 아트 방향과 에셋 출처는 `docs/ART.md`를 따른다. 내용이 바뀌면 문서도 같이 고친다.
- 외부 에셋은 다운로드 전에 묻는다. CC0를 우선하고 `docs/ART.md`에 출처와 라이선스를 적는다.

## 폴더 구조

```
Assets/_Game/          우리가 만드는 것은 모두 여기
  Data/                ScriptableObject 에셋 (수치)
  Materials/ Shaders/ Scenes/ Settings/
  Scripts/
    Data/              ScriptableObject 클래스
    Core/              게임 흐름, 시간, 규칙
    Combat/            플레이어, 적, 공격
    Art/               모델, 섬, 하늘
    Fx/                카메라, 이펙트, 화면 효과
    Audio/ UI/ Input/
  Editor/              에디터 전용 도구
  Tests/EditMode/      규칙과 데이터 검사
  Tests/PlayMode/      실제로 실행해 보는 검사
Assets/ThirdParty/     외부 에셋 (제작자별)
docs/                  기획, 아트 문서
```

## C# 코딩 규칙

- 네임스페이스는 `Dawn`. 파일 하나에 주요 타입 하나, 파일 이름은 타입 이름과 같게 한다.
- 타입·메서드·속성은 `PascalCase`, 지역 변수·매개변수는 `camelCase`, private 필드는 `_camelCase`.
- Inspector에 보일 값은 `public` 대신 `[SerializeField] private`을 쓴다. 단, ScriptableObject의 수치는 `public` 필드를 허용한다.
- 규칙 계산(체력, 콤보, 점수)은 MonoBehaviour가 아닌 일반 클래스로 만들어 EditMode에서 테스트한다.
- `Update` 안에서 `Find`, `GetComponent`, LINQ, `new` 배열 생성을 하지 않는다. 자주 만드는 것은 재사용(pool)한다.
- 게임 시간은 `Time.deltaTime`, 정지 중에도 움직여야 하는 UI·카메라는 `TimeDirector.RawDelta`를 쓴다.
- 전역 접근은 `Game` 하나로만 한다. 새 싱글턴을 만들지 않는다.
- 주석은 코드만 보고 알 수 없는 이유를 적을 때만 쓴다.

## 수치는 ScriptableObject로 분리

- 속도, 체력, 피해, 점수, 적 수, 쿨타임, 색, 흔들림 세기처럼 **조정할 수 있는 값은 코드에 쓰지 않는다**. `Scripts/Data`에 클래스를, `Data/`에 에셋을 만든다.
- 코드에 남겨도 되는 숫자: 0, 1, 수학 공식의 상수, 모델의 모양 좌표, 소리 합성 값.
- 실행 중에 에셋 값을 바꾸지 않는다. 축복처럼 변하는 값은 `RunState`에 따로 계산한다.
- 필드에는 `[Min]`이나 `[Range]`로 잘못된 값을 막고, 단위가 헷갈리면 `[Tooltip]`에 적는다.
- 새 에셋을 만들면 `DataValidationTests`가 검사하게 한다.

## 테스트

```powershell
unity command test run --mode editor
unity command test run --mode playmode --async-tests true --wait
```

- 규칙을 고치면 EditMode 테스트를, 흐름을 고치면 PlayMode 테스트를 추가하거나 고친다.
- 통과시키려고 테스트를 지우거나 느슨하게 만들지 않는다.

## "완료"라고 말하기 전에

아래 세 가지를 **모두** 직접 확인했을 때만 "완료"라고 보고한다.

1. Console 오류 0개
2. EditMode와 PlayMode 테스트 모두 통과
3. Play 모드 화면을 캡처해 열어 보고 이상 없음을 확인
