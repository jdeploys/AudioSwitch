# Microsoft Store 패키징

Windows 11 x64 데스크톱, Visual Studio Build Tools의 MSBuild와 Windows SDK의 MakeAppx가 필요하다. 저장소 루트에서 PowerShell로 실행한다.

## 미리보기

```powershell
.\Store\package.ps1 -Preview
```

결과는 `bin\Store\Preview` 아래에 생성된다. 이 MSIX는 가상 ID로 구성한 로컬 검증용 파일이다. 제출하거나 배포하지 않는다. 실제 제출용 파일은 아래의 별도 명령으로 생성한다.

## 제출 후보 생성

[Partner Center](https://partner.microsoft.com/dashboard)의 MSIX 앱에 이름을 예약한 후 Product management → Product identity에서 패키지 이름, 게시자, 게시자 표시 이름을 확인한다. 예약된 앱 이름도 정확히 입력한다.

```powershell
.\Store\package.ps1 -IdentityName (Read-Host 'Package/Identity/Name') `
  -Publisher (Read-Host 'Package/Identity/Publisher') `
  -PublisherDisplayName (Read-Host 'Package/Properties/PublisherDisplayName') `
  -DisplayName (Read-Host 'Reserved app name') -Version 1.0.0.0
```

결과는 `bin\Store\Store`에 생성된다. 버전은 제출마다 올리고 마지막 자리는 0을 유지한다. 스크립트는 Release 빌드를 패키징하고 다시 추출해 원본 파일과 SHA-256을 비교한다. Store 제출용 패키지는 자체 서명하지 않는다. 이 검증은 실제 장치 설치, Windows App Certification Kit 검사, Microsoft 심사와 별개다.

## 한국어 화면 생성

```powershell
$env:AUDIOSWITCH_STORE_SCREENSHOTS = Join-Path $PWD 'bin\Store\Screenshots'
try { .\Tests\run.ps1 } finally { Remove-Item Env:AUDIOSWITCH_STORE_SCREENSHOTS }
```

가상 장치로 앱을 열고 1440×900 PNG 네 장을 저장한다. 사용자 바탕 화면이나 실제 장치 이름은 캡처하지 않는다.

## 제출 전 확인

- [공식 점검표](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist)에 따라 제품 정보, 계정 인증, 가격, 지역, 연령 등급 및 설명을 검토한다.
- [개인정보 처리방침](https://github.com/jdeploys/AudioSwitch/blob/main/PRIVACY.md)을 연결한다.
- 전체 신뢰 WPF 앱으로 실행하는 이유와 기본 출력 전환에 사용하는 비공개 IPolicyConfig를 심사 메모에 적는다. [Microsoft Store 정책 10.2.8](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies)의 지원 방식 요건에 대해 확인한다.
- 패키지 설치 테스트 전에 기존 트레이 앱을 종료한다. 단일 인스턴스 제한이 있으므로 기존 프로세스가 실행 중이면 새 앱이 열리지 않는다.
