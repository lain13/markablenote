# MarkableNote에 기여하기

MarkableNote에 관심을 가져 주셔서 감사합니다. 버그 수정, 테스트, 접근성 개선, 문서 보완을 환영합니다.

## 개발 환경 준비

Windows x64 환경에 .NET 10 SDK, Node.js 최신 LTS, npm을 설치합니다.

```powershell
npm ci
npm run copy:assets
dotnet restore MarkableNote.slnx
dotnet build MarkableNote.slnx
dotnet test MarkableNote.slnx --no-build
```

앱은 다음 명령으로 실행할 수 있습니다.

```powershell
dotnet run --project MarkableNote/MarkableNote.csproj
```

## 변경 제안

1. 기존 이슈를 검색하고, 큰 기능은 구현 전에 범위와 UI 동작을 논의해 주세요.
2. 하나의 Pull Request에는 가능한 한 하나의 목적만 담아 주세요.
3. 동작 변경에는 관련 단위 테스트나 회귀 테스트를 추가해 주세요.
4. `dotnet test MarkableNote.slnx`와 `git diff --check`를 통과시켜 주세요.
5. UI 변경은 밝은/어두운 테마, 키보드 접근성, 100% 이상 화면 배율에서 확인해 주세요.

버그를 보고할 때는 Windows 버전, 재현 단계, 예상/실제 결과, 관련 로그를 포함해 주세요. 스크린샷과 샘플 노트에서는 개인 경로, 계정명, 비공개 노트 내용을 제거해야 합니다.

## 코드와 데이터 안전 원칙

- 사용자의 Markdown 원본을 자동 마이그레이션하거나 대량 수정하지 않습니다.
- 외부 변경과 저장 충돌을 조용히 덮어쓰지 않습니다.
- 삭제는 명시적인 사용자 확인 후 Windows 휴지통을 사용합니다.
- 첨부 파일 경로는 활성 `attachments/` 디렉터리 밖으로 벗어나지 않아야 합니다.
- UI 상태와 실제 디스크 상태가 어긋나는 실패 경로를 테스트합니다.

## Notable 호환성과 라이선스 경계

`notable-1.5.1/`은 로컬 동작 비교용 참조 자료이며 Git에 포함되지 않습니다. 해당 프로젝트는 AGPL-3.0-or-later 라이선스이므로 소스 코드, UI 자산, 번역 문자열을 MarkableNote로 복사하지 마세요.

호환 기능은 Markdown/YAML 데이터 형식과 관찰 가능한 동작을 기준으로 독립 구현해야 합니다. 외부 코드를 도입할 때는 MIT 프로젝트에서 재배포 가능한지 확인하고, 필요한 라이선스와 저작권 고지를 `THIRD-PARTY-NOTICES.md` 및 배포 자산에 추가해 주세요.

## 커밋과 Pull Request

- 명령형의 간결한 커밋 제목을 사용합니다.
- Pull Request 본문에 변경 이유, 주요 구현 내용, 검증 결과를 작성합니다.
- 사용자 데이터 형식이나 호환성에 영향이 있으면 이전/이후 예시를 포함합니다.
- 생성된 `bin/`, `obj/`, `node_modules/`, `Assets/monaco/` 파일은 커밋하지 않습니다.

기여한 코드는 별도 고지가 없는 한 저장소의 [MIT License](LICENSE)로 배포하는 데 동의한 것으로 간주합니다.
