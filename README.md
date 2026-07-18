<p align="center">
  <img src="MarkableNote/Assets/Icons/app.png" width="112" height="112" alt="MarkableNote icon">
</p>

<h1 align="center">MarkableNote</h1>

<p align="center">
  .NET과 WPF로 만든 Windows용 로컬 우선 Markdown 노트 편집기<br>
  <em>A local-first Markdown note editor for Windows, built with .NET and WPF.</em>
</p>

MarkableNote는 노트를 일반 Markdown 파일로 보관하는 Windows 데스크톱 앱입니다. 읽기, 편집, 분할 화면을 제공하며 Notable 형식의 데이터 디렉터리와 YAML front matter를 지원합니다. 노트는 특정 서비스나 계정에 종속되지 않고 사용자가 선택한 폴더에 저장됩니다.

> [!IMPORTANT]
> 현재 프로젝트는 초기 공개 버전입니다. 중요한 노트 디렉터리는 별도로 백업한 뒤 사용해 주세요.

## 주요 기능

- Monaco Editor 기반 Markdown 편집과 Read / Edit / Split 모드
- Markdig 기반 미리보기, GitHub 스타일 작업 목록, 코드 강조
- KaTeX 수식과 Mermaid 다이어그램의 오프라인 렌더링
- 전체 텍스트 검색, Quick Open, 명령 팔레트
- 중첩 태그, 즐겨찾기, 고정, 정렬, 노트 복제
- 이미지와 파일 붙여넣기/끌어놓기 및 `attachments/` 관리
- Notable 링크, 위키 링크와 노트·태그·검색·첨부 링크 탐색
- 충돌 감지 자동 저장과 외부 파일 변경 감시
- Markdown 가져오기와 Markdown / HTML / PDF 내보내기
- Windows 휴지통을 사용하는 복구 가능한 삭제
- 밝은/어두운 테마, Zen 모드, 크기 조절 가능한 3단 레이아웃

## 실행 환경

### 앱 사용

- Windows 10 또는 Windows 11, x64
- Microsoft Edge WebView2 Runtime

Windows 11에는 일반적으로 WebView2 Runtime이 포함되어 있습니다. 편집기나 미리보기가 초기화되지 않는다면 WebView2 Runtime 설치 상태를 먼저 확인하세요.

### 소스 빌드

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Node.js 최신 LTS와 npm
- Windows x64 개발 환경

## 소스에서 실행하기

```powershell
git clone <repository-url>
cd MarkableNote

npm ci
npm run copy:assets
dotnet restore MarkableNote.slnx
dotnet run --project MarkableNote/MarkableNote.csproj
```

`Assets/monaco/`는 저장소에 커밋하지 않습니다. `npm run copy:assets`가 고정된 npm 패키지 버전에서 Monaco, KaTeX, Mermaid, highlight.js 자산과 관련 라이선스를 복사합니다.

## 빌드, 테스트, 배포

```powershell
# Debug 빌드
npm run build

# 전체 테스트
npm test

# Windows x64 self-contained 배포
npm run publish:win
```

배포 결과는 기본적으로 `MarkableNote/bin/publish/win-x64/`에 생성됩니다. self-contained 배포에는 .NET 런타임이 포함되지만 WebView2 Runtime은 별도로 필요합니다.

## 데이터 디렉터리

새 폴더를 열면 다음 구조가 생성됩니다.

```text
MyNotes/
├─ notes/
│  ├─ Welcome.md
│  └─ Projects/
│     └─ Example.md
└─ attachments/
   └─ image.png
```

- `notes/` 아래의 Markdown 파일은 하위 폴더까지 검색됩니다.
- `attachments/`에는 붙여넣거나 끌어놓은 파일이 저장됩니다.
- 기존 Notable 데이터 디렉터리를 그대로 열 수 있습니다.
- `notes/`가 없는 기존 폴더는 legacy 형식으로 열며 파일을 자동 이동하지 않습니다.
- 노트 삭제는 영구 삭제 대신 Windows 휴지통으로 이동합니다.

## 주요 단축키

| 기능 | 단축키 |
| --- | --- |
| 새 노트 | `Ctrl+N` |
| 데이터 디렉터리 열기 | `Ctrl+O` |
| 저장 | `Ctrl+S` |
| Quick Open | `Ctrl+P` |
| 명령 팔레트 | `Ctrl+Shift+P` |
| Read / Edit 전환 | `Ctrl+E` |
| 이름 변경 | `F2` |
| 휴지통으로 이동 | `Delete` |
| Zen 모드 | `F11` |

## 프로젝트 구성

```text
MarkableNote/          WPF UI, WebView2 편집기/미리보기, ViewModel
MarkableNote.Core/     노트, 워크스페이스, 검색, Markdown 서비스
MarkableNote.Tests/    단위 테스트와 XAML/웹 자산 회귀 테스트
scripts/               npm 패키지의 웹 자산 복사 도구
MarkableNote/Docs/     구현 단계별 설계 및 검증 기록
```

## Notable과의 관계

MarkableNote는 Notable의 파일 기반 작업 방식과 데이터 형식을 참고해 독립적으로 작성한 .NET/WPF 프로젝트이며 Notable 프로젝트와 제휴하거나 공식적으로 연결되어 있지 않습니다.

개발 시 참조할 수 있도록 로컬에 둔 `notable-1.5.1/` 소스는 AGPL-3.0-or-later 라이선스이며 `.gitignore`로 제외되어 있습니다. 해당 소스는 이 저장소나 MarkableNote의 MIT 라이선스에 포함되지 않습니다. 기여 시 Notable 코드를 복사하지 말고, 호환 동작은 공개된 파일 형식과 독립 구현을 통해 유지해 주세요.

## 기여

버그 제보와 Pull Request를 환영합니다. 개발 환경, 테스트 방법, 라이선스 경계는 [CONTRIBUTING.md](CONTRIBUTING.md)를 확인해 주세요.

## 라이선스

MarkableNote의 자체 소스는 [MIT License](LICENSE)로 배포됩니다. 포함된 라이브러리와 웹 자산에는 각각의 라이선스가 적용됩니다. 자세한 내용은 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)를 참조하세요.
