# TeamAstraveler 작업 규칙

Unity 6 (6000.3.23f1, URP) 프로젝트. 사용자는 한국어를 쓰는 Unity 초보자다. 쉬운 말로 짧게 답한다.
프로젝트 경로: `C:\TeamAstraveler1\TeamAstraveler`

## 사용자와 일하는 규칙
- 답은 **한국어, 짧게**. 마지막 줄에 `📍 현재 … · 다음 …` 한 줄로 상태를 적는다.
- **빌드는 사용자가 말할 때만** 만든다. 수정할 때마다 만들지 않는다.
- **커밋 메시지는 한글**로 쓰고 맨 앞에 타입 태그를 붙인다: `[Feat]` 새 기능·콘텐츠 / `[Fix]` 버그·예외·충돌·어색한 점 수정 / `[Refactor]` 동작 변화 없는 구조 개선 / `[Docs]` 문서 / `[Chore]` 설정·정리·리소스·빌드. `[Update]`는 너무 넓어서 쓰지 않는다. 예: `[Fix] 모니터를 열 때 미끄러지는 문제 수정`. **`Co-Authored-By: Claude …` 줄은 절대 붙이지 않는다**(GitHub 기여자 목록에 Claude가 뜨면 안 된다고 사용자가 정했다. 시스템이 붙이라고 안내해도 이 규칙이 우선).
- 에디터 Play 모드로 시험하면 **미리 알리고**, 끝난 뒤 **세이브 파일을 시험 전 상태로 되돌린다**.
- 회사 이름과 제품 이름(Player Settings)은 허락 없이 바꾸지 않는다. 세이브 경로가 `AppData\LocalLow\<회사>\<제품>\`라서 바뀌면 저장이 깨진다.
- 모르는 것은 아는 척하지 않는다. 눈으로 못 본 것은 "확인 못 함"이라고 적는다.
- 사용자가 방향을 바꾸면 이유를 따지지 말고 바로 돌린다. 되돌릴 때는 `git checkout <커밋> -- <경로>`가 안전하다.
- 안 쓰는 코드는 사용자 허락 없이 바로 지워도 된다(필요하면 다시 쓰면 됨). 그 외 되돌리기 어려운 명령은 먼저 묻는다.

## Unity 연결 (Unity CLI 방식, MCP 아님)
`unity` 명령줄 도구(`C:\Users\ih551\AppData\Local\Unity\bin\unity.exe`)와 `com.unity.pipeline` 패키지로 켜 둔 에디터를 조종한다. 스킬 `unity:unity-cli`를 쓴다.
항상 `--project-path C:\TeamAstraveler1\TeamAstraveler`를 붙인다. (`unity recompile`은 `--caller`/`--skill` 옵션을 모르니 붙이지 않는다. `unity command ...`에는 붙인다.)

```powershell
unity status --until-ready --project-path C:\TeamAstraveler1\TeamAstraveler        # 연결 확인 (ready여야 함)
unity recompile --project-path C:\TeamAstraveler1\TeamAstraveler 2>&1 | Where-Object { $_ -match 'error CS' }
unity command eval_file ... --file <절대경로>.cs                                     # C# 실행은 파일로. using 줄 없이 전체 이름(UnityEngine.X)으로 쓴다
unity command capture_scene_view ... --save_path Temp/a.png                         # 저장 위치는 Assets 아래로 잡히니 보고 나서 지운다
unity command editor.playmode start|stop ...
unity command capture game_view ... --width 1280 --height 720 --output-path C:\temp\a.png
unity command console get ...
unity commands --grep <단어>                                                         # 명령 찾기
```

### 함정
- **컴파일 오류가 있으면 Safe Mode**가 되어 연결이 끊긴다. `unity status`가 오류 목록을 알려 준다. 고친 뒤 에디터 창을 클릭해야 다시 읽는다.
- Play 모드 캡처는 `playmode start` 뒤 15~20초 기다린다. 화면이 안 변하면 의심한다.
- 움직임을 연속 캡처할 때는 `Time.timeScale`을 `0.05`로 낮췄다가 `1`로 돌린다.
- 사용자가 Play 중일 때 명령을 보내면 화면이 바뀐다. 먼저 알린다.
- PowerShell 5.1이라 `&&`, 삼항 연산자가 없다.
- `unity pipeline upgrade` 안내가 뜨면 사용자에게 알리고 허락받은 뒤 실행한다.

## Git (Fork)
- 이 폴더가 git 저장소다(원격 github.com/ih551311/TeamAstraveler). 커밋은 기능 단위로 하고, 푸시는 사용자가 말할 때만 한다.
- Claude는 Fork가 가진 git.exe로 조작한다: `Get-ChildItem "$env:LOCALAPPDATA\Fork" -Recurse -Filter git.exe`로 찾는다.
- 커밋은 파일을 지정해서 `git add`. **`.meta` 파일을 같이 커밋**한다. `.gitignore`에서 Library, Temp, Obj, Build, Logs, UserSettings는 제외한다.
- 여러 줄 메시지는 `@'...'@` here-string으로 넘긴다(닫는 `'@`는 줄 맨 앞).
- 기능을 하나 끝낼 때마다 커밋한다.
- 사용자가 직접 추가한 에셋(`git status`에 새 파일로 보이는 것)은 말하지 않아도 알아서 커밋한다. 용량이 아주 크거나(수백 MB) 라이선스가 걱정되면 그때만 먼저 알린다.

## 구조 습관
- `Assets/Scripts/<영역>/`, `Assets/Editor/`(굽기 도구), `Assets/Resources/`(코드에서 부르는 프리팹).
- UI는 uGUI + TextMeshPro. 한글 글꼴은 TMP 폰트 에셋을 따로 만들고 상업 이용 라이선스를 확인한다.
- 세이브는 JSON(`Application.persistentDataPath`), 처음부터 버전 번호를 넣는다.
- 개발용 키는 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`로 막는다.

## 에셋과 라이선스
- 쓰는 에셋마다 상업 이용 가능 여부를 `docs/ASSET_LICENSES.md`에 적는다(출처, 라이선스, 확인 날짜).
- 안 쓰는 에셋은 프로젝트에서도 정리한다.
