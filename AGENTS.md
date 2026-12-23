# MarkableNote 작업 지침

Windows용 로컬 우선 Markdown 노트 편집기. .NET 10 / WPF 앱이며 편집기(Monaco)와 미리보기는 WebView2 안에서 동작한다. 노트는 사용자가 고른 폴더의 일반 `.md` 파일이고, Notable의 폴더 구조와 YAML front matter를 그대로 읽고 쓴다.

가장 중요한 기준은 **사용자의 노트를 잃거나 몰래 바꾸지 않는 것**이다. 편의 기능과 충돌하면 데이터 안전을 택한다.

기능 목록과 단축키는 `README.md`, 기여 규칙과 라이선스 경계는 `CONTRIBUTING.md`에 있다. 이 문서에는 코드를 고칠 때 필요한 내용만 적는다.

## 명령

Windows x64, .NET 10 SDK, Node.js LTS가 필요하다. 저장소 루트에서 실행한다.

```powershell
npm ci                      # 최초 1회, 또는 package-lock.json 변경 후
npm run copy:assets         # Monaco 등 웹 자산 복사. 빠뜨리면 편집기가 뜨지 않는다
npm run build               # copy:assets + dotnet build
npm test                    # copy:assets + 전체 테스트
npm start                   # copy:assets + 앱 실행
npm run publish:win         # self-contained 배포: MarkableNote/bin/publish/win-x64/

# 자산이 이미 있으면 dotnet만으로 충분하다
dotnet test MarkableNote.slnx --filter "FullyQualifiedName~MainViewModelDataSafetyTests"
```

- 모든 프로젝트가 `net10.0-windows`이고 테스트도 WPF 앱을 참조한다. Linux나 macOS 샌드박스에서는 테스트를 실행할 수 없으니, 그런 환경이면 검증하지 못했다고 밝히고 사용자에게 위 명령을 부탁한다.
- **앱을 실행하면 사용자가 마지막으로 연 실제 노트 폴더가 자동으로 열리고 자동 저장이 켜진다.** 실행 전에 사용자에게 알리고, 확인용 편집은 별도 테스트 폴더에서만 한다.

## 구조

| 위치 | 역할 |
| --- | --- |
| `MarkableNote.Core/` | 파일 입출력, front matter, 검색, 태그, Markdown 변환. WPF 타입을 참조하지 않는다 |
| `MarkableNote/ViewModels/` | 화면 상태와 작업 흐름. 중심은 `MainViewModel` |
| `MarkableNote/Views/`, `Controls/` | XAML, 단축키, WebView2 래퍼. 포커스와 레이아웃처럼 화면에만 속한 일을 맡는다 |
| `MarkableNote/Services/` | Windows 전용 기능: 휴지통, 확인 대화상자, 테마, 오류 복구 |
| `MarkableNote/Assets/webview/` | `editor.*`, `preview.*`는 직접 작성한 코드. `vendor/`는 복사본 |
| `MarkableNote.Tests/` | xUnit v3 단위 테스트, XAML과 웹 자산 회귀 테스트 |

- DI 등록은 `MarkableNote/DependencyInjection.cs`에 모여 있고 모두 singleton이다.
- `MainViewModel.cs`는 1,700줄이 넘는다. 전체를 읽기보다 메서드 이름으로 찾아 해당 구간을 읽는다. 새 도메인 로직은 여기에 더하지 말고 Core 서비스로 만든다.

### 저장 흐름

```text
Monaco 입력 → EditorViewModel.CurrentContent (IsDirty = true)
  → ScheduleAutosave (1.5초) 또는 Ctrl+S
  → SaveCurrentNoteWithConflictResolutionAsync   충돌이면 사용자에게 묻고, 자동 저장은 중단
  → SaveCurrentNoteCoreAsync                     내부 저장으로 표시해 감시자가 무시하게 함
  → NoteService.SaveNoteAsync                    스냅샷 비교 → 임시 파일 → 재비교 → 원자적 교체
```

- `Note.RawContent`는 마지막으로 확인한 디스크 내용이다. 저장과 삭제 직전에 실제 파일과 비교하고, 다르면 `NoteConflictException`을 던진다.
- 노트 전환은 반드시 `TryNavigateToNoteAsync`를 거친다. 저장하지 않은 변경의 처리와 동시 전환 방지가 여기에 있다.
- 코드에서 목록 선택을 바꿀 때는 `_isApplyingSelectedNote`를 켜고 `finally`에서 끈다. 그러지 않으면 선택 이벤트가 노트 전환을 다시 일으킨다.
- 앱이 직접 파일을 만들거나 바꿀 때는 `TrackInternalFileOperation`을 먼저 부르고, `finally`에서 `ScheduleInternalFileOperationExpiry`를 부른다. 빠뜨리면 자기 저장을 외부 변경으로 오인한다.

### WebView2 통신

- JS → C#: `postMessage({ type, ... })` → `Models/WebViewMessages.cs`의 DTO → 각 컨트롤의 `OnWebMessageReceived` switch.
- C# → JS: `ExecuteScriptAsync("window.함수(...)")`. 문자열 인자는 항상 `JsonSerializer.Serialize`로 넘긴다.
- `setContent`를 부르면 Monaco가 `contentChanged`를 되돌려 보낸다. `_isApplyingContentFromHost`와 `_isUpdatingTextFromEditor`가 이 순환을 막으므로 함부로 지우지 않는다.

## 반드시 지킬 것

1. 노트 저장은 `NoteService.SaveNoteAsync`로만 한다. 노트 파일에 `File.WriteAllText`를 직접 쓰지 않는다.
2. `overwriteExternalChanges: true`는 사용자가 덮어쓰기를 직접 고른 경우에만 쓴다.
3. 삭제는 `IRecycleBinService`로만 한다. 실패해도 영구 삭제로 대신하지 않는다.
4. 알 수 없는 front matter 필드(`AdditionalFrontMatter`)를 보존한다. YAML이 깨진 노트(`HasMalformedFrontMatter`)는 저장을 거부한다.
5. 폴더를 열 때 노트를 옮기거나 일괄 수정하지 않는다. `notes/`가 없고 `.md`가 있는 폴더는 legacy로 제자리에서 연다.
6. 첨부 경로가 `attachments/` 밖으로 나가지 않는지 확인하는 검사를 유지한다.
7. 파일 작업이 실패하면 메모리 상태를 되돌린다. `PersistCurrentMetadataChangeAsync`의 apply / rollback 방식을 따른다.
8. WebView의 CSP를 완화하지 않는다. 미리보기는 노트 안의 HTML을 그대로 넣기 때문에 CSP가 스크립트 실행을 막는 방어선이다. 인라인 `<script>`와 CDN도 쓰지 않는다. 앱은 오프라인으로 동작해야 한다.
9. `notable-1.5.1/`은 동작 비교용으로 둔 AGPL 소스다. 코드, UI 자산, 번역 문자열을 이 저장소로 옮기지 않는다. 호환 기능은 파일 형식과 관찰한 동작을 기준으로 독립 구현한다.

## 자주 하는 변경

**명령 추가**: `MainViewModel`에 `[RelayCommand]` 메서드 → `ConfigureCommandPalette`에 항목 → 필요하면 `MainWindow.xaml` 메뉴와 `OnPreviewKeyDown` 단축키 → README 단축키 표.

**설정 추가**: `AppSettings` 속성 → `SettingsViewModel`의 속성, `LoadFrom`, `ToSettings` 세 곳 → 필요하면 `SettingsDialog.xaml`. `ToSettings`에서 빠지면 저장할 때마다 기본값으로 돌아간다.

**확인 대화상자 추가**: ViewModel에서 `MessageBox`를 직접 띄우지 말고 `IUserPromptService`에 메서드를 더한다. 테스트의 가짜 구현도 함께 고친다. 새 노트와 이름 변경 대화상자는 아직 `MainViewModel`이 직접 띄우므로 본보기로 삼지 않는다.

**WPF 오버레이 추가**: WebView2는 네이티브 창이라 WPF 요소가 그 위에 그려지지 않는다. `MainWindow.xaml`의 `EditorWebSurfaceStyle`과 `PreviewWebSurfaceStyle` 양쪽에 숨김 조건을 넣고, 닫힌 뒤 Monaco 레이아웃을 복구한다(`ModalOverlay_OnPropertyChanged` 참고).

**색상 추가**: `Resources/Theme.xaml`과 `ThemeManager`의 Dark, Light 세 곳에 같은 키를 넣고 XAML에서는 `DynamicResource`로 쓴다. `StaticResource`는 테마를 바꿔도 갱신되지 않는다.

**`MainViewModel` 생성자 변경**: 여러 테스트가 이 클래스를 직접 생성한다. `new MainViewModel(`을 검색해 함께 고친다.

**웹 라이브러리 버전 변경**: `package.json`은 고정 버전으로 적는다. `npm install` → `npm run copy:assets` → `THIRD-PARTY-NOTICES.md` 버전 표 갱신. `Assets/webview/vendor/`는 커밋하고 `Assets/monaco/`는 커밋하지 않는다. 둘 다 손으로 고치지 않는다.

## 코드 규칙

- file-scoped namespace, nullable 사용, 상속하지 않을 클래스는 `sealed`, private 필드는 `_camelCase`.
- ViewModel은 CommunityToolkit.Mvvm의 `[ObservableProperty]`와 `[RelayCommand]`를 쓴다.
- 비동기 메서드는 `Async`로 끝내고, Core 서비스는 `CancellationToken ct = default`를 받는다.
- 명령과 `async void` 이벤트 처리기에서 빠져나간 예외는 앱을 종료시킨다. 예상되는 실패는 잡아서 `Editor.SetStatus`로 알린다.
- 경로 비교는 `StringComparison.OrdinalIgnoreCase`, 시각은 UTC로 저장한다.
- WPF와 WinForms를 함께 쓴다. 타입 이름이 충돌하면 `GlobalUsings.cs`의 별칭을 따른다.
- XAML에서 컬렉션 `.Count` 바인딩은 `Mode=OneWay`를 명시한다. 테스트가 검사한다.
- 아이콘 버튼에는 `ToolTip`과 `AutomationProperties.Name`을 넣는다.
- UI 문자열, 코드 주석, 커밋 제목은 영어로, README와 이 문서는 한국어로 쓴다.

## 테스트

- 동작을 바꾸면 테스트를 함께 추가한다. 저장, 충돌, 삭제 관련 변경은 **실패 경로**까지 다룬다. `MainViewModelDataSafetyTests`와 `Phase9OrganizationTests`가 본보기다.
- 목 라이브러리는 쓰지 않는다. 테스트 파일 안의 작은 가짜 클래스나 `Helpers/TestFixtures.cs`의 `FakeRecycleBinService`를 쓴다. 테스트가 실제 휴지통을 건드리면 안 된다.
- 파일 테스트는 임시 폴더를 만들고 끝에 지운다. 비동기 호출에는 `TestContext.Current.CancellationToken`을 넘긴다.
- `Tests/Views/`는 XAML과 JS 원본을 텍스트로 읽어 검사한다. 이름이나 구조를 바꾸면 깨질 수 있으니 의도를 확인하고 고친다.

## 작업 방식

- 사용자와는 한국어로 대화한다.
- 요청받은 범위만 고친다. 도중에 찾은 다른 문제는 고치지 말고 보고한다.
- 노트 파일 형식, 저장이나 삭제 동작, 새 의존성은 바꾸기 전에 사용자에게 확인한다.
- 커밋과 푸시는 요청받았을 때만 한다. 제목은 명령형의 짧은 영어로 쓴다(예: `Hide native WebView surfaces beneath modal overlays`).
- 마치기 전에 전체 테스트와 `git diff --check`를 통과시킨다. 화면 변경은 테스트로 다 확인되지 않으므로, 밝은/어두운 테마, 키보드 조작, 화면 배율 중 직접 보지 못한 항목을 사용자에게 알린다.

## 구현 기록 문서

`MarkableNote/Docs/`는 단계별 과거 기록이라 현재 동작과 다른 부분이 있다. 코드와 다르면 코드를 따른다.

- 현재와 다른 예: Phase 3, 5, 6 Verification의 샘플 노트, Phase 5의 `Ctrl+P` 미리보기 전환(현재 Quick Open), Phase 6의 `.trash` 이동(Phase 10에서 Windows 휴지통으로 교체).
- Phase 2와 3은 초기 기록(`*-Verification.md`)과 이후 개편 기록(`Phase2-NotableShell.md`, `Phase3-EditingAndRendering.md`)이 따로 있다. 뒤의 것이 최신이다.
