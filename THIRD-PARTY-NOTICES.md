# Third-Party Notices

MarkableNote의 자체 소스에는 루트의 [MIT License](LICENSE)가 적용됩니다. 아래 구성 요소는 각 저작권자의 소유이며 해당 라이선스 조건에 따라 사용됩니다.

## 번들되는 웹 자산

| 구성 요소 | 버전 | 라이선스 | 프로젝트 |
| --- | ---: | --- | --- |
| Monaco Editor | 0.55.1 | MIT | https://github.com/microsoft/monaco-editor |
| KaTeX | 0.18.0 | MIT | https://github.com/KaTeX/KaTeX |
| Mermaid | 11.16.0 | MIT | https://github.com/mermaid-js/mermaid |
| highlight.js CDN assets | 11.11.1 | BSD-3-Clause | https://github.com/highlightjs/highlight.js |
| DOMPurify (Mermaid dependency) | 3.4.12 | MPL-2.0 OR Apache-2.0 | https://github.com/cure53/DOMPurify |

원문 라이선스와 고지는 자산 복사 과정에서 다음 위치에 포함됩니다.

- `MarkableNote/Assets/monaco/LICENSE`
- `MarkableNote/Assets/monaco/ThirdPartyNotices.txt`
- `MarkableNote/Assets/webview/vendor/katex/LICENSE`
- `MarkableNote/Assets/webview/vendor/mermaid/LICENSE`
- `MarkableNote/Assets/webview/vendor/highlight/LICENSE`

`MarkableNote/Assets/monaco/`는 생성된 디렉터리이므로 Git에는 포함되지 않습니다. `npm ci` 후 `npm run copy:assets`를 실행하면 고정된 패키지 버전에서 실행 자산과 라이선스 파일을 함께 복사합니다.

## 주요 .NET 런타임 의존성

| 구성 요소 | 버전 | 라이선스 |
| --- | ---: | --- |
| CommunityToolkit.Mvvm | 8.4.2 | MIT |
| Markdig | 1.1.3 | BSD-2-Clause |
| YamlDotNet | 17.0.1 | MIT |
| Microsoft.Extensions.DependencyInjection | 10.0.0 | MIT |
| Microsoft.Extensions.Hosting | 10.0.0 | MIT |
| Microsoft.Web.WebView2 SDK | 1.0.3912.50 | Microsoft 패키지에 포함된 라이선스 조건 |

간접 의존성을 포함한 정확한 패키지 목록과 버전은 `package-lock.json` 및 NuGet restore 결과를 기준으로 합니다. 재배포 시 루트 `LICENSE`, 이 문서, 위 원문 라이선스 파일을 배포물에서 제거하지 마세요.

## Notable 참조 소스

로컬의 `notable-1.5.1/` 디렉터리는 호환 동작을 확인하기 위한 외부 참조 자료이며 이 저장소와 배포물에 포함되지 않습니다. 해당 프로젝트의 AGPL-3.0-or-later 라이선스는 MarkableNote의 MIT 라이선스로 대체되지 않습니다.
