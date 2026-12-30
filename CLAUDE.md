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
