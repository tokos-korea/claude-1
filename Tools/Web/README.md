# Windows 프로젝트에서 Cloudflare Pages용 게임 만들기

Unity 6000.7.1f1과 WebGL Build Support가 필요하다. 이 프로젝트의 시작 씬은 `Assets/_Game/Scenes/Dawn.unity`다. 웹에서는 나눔고딕과 기존 SoundBank에서 미리 렌더링한 음악 네 곡을 `Assets/_Game/Resources/DawnWeb`에서 불러온다. Windows에서는 기존 오디오 생성 방식과 시스템 글꼴을 유지한다.

1. 프로젝트 루트에서 Unity를 열고 Web 설정의 Compression Format을 Gzip으로, Decompression Fallback을 켠다.
2. 먼저 빌드 대상을 WebGL로 바꾼다. Windows인 채로 빌드하면 PC용 그래픽 설정에 맞춰 셰이더가 빠져서 섬과 캐릭터가 보이지 않는다. Console에 `Mobile_RPAsset`이 포함됐다고 나와야 한다. 그다음 아래 빌드 명령을 실행한다. 상태가 Succeeded가 된 뒤 패키징한다.

```powershell
unity command build.target switch --target WebGL --confirm true
unity command build.target switch_status
unity command build run --target WebGL --output-path Builds/WebDraft --confirm true
unity command build status
```

3. 새 출력 폴더를 지정한다. 패키징은 Gzip 파일의 무결성을 검사하고 24 MiB보다 큰 파일을 순서대로 나눈다. 로딩 화면은 데이터를 합친 후 Unity 로더에 전달한다.

```powershell
node Tools/Web/package-web.mjs Builds/WebPublish
npm.cmd --prefix Builds/WebPublish run build
```

4. `web-game` 브랜치의 루트에는 패키징한 `Build`, `index.html`, `404.html`, `_headers`, `dawn.png`, `title.png`, `OFL.txt`, `package.json`만 둔다. 원본 프로젝트 및 `dist`는 제외한다.
5. Pages에서 프로덕션 브랜치를 `web-game`으로 선택한다. 루트 디렉터리는 비운다. 기존 설정이 `npm run build`와 `dist`라면 유지할 수 있다. 이 명령은 외부 패키지 없이 정적 파일을 복사한다. 정적 사이트 설정은 프레임워크 None, 명령 `exit 0`, 출력 `/`도 지원한다.

로컬 검사는 HTTP로 제공한 `dist`에서 한다. 브라우저에서 WebGL 2와 WebAssembly가 동작해야 한다. 마우스와 키보드가 필요하며, 우측 하단에 포인터를 가져가면 전체 화면 버튼이 나타난다.
