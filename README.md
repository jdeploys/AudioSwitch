# AudioSwitch

Windows에서 **Ctrl + Alt + F10**을 누르면 스피커와 헤드셋 사이를 전환합니다. 트레이 팝업에서 출력 장치를 더 등록하고, 재생 중인 소리를 옮기지 않고도 각 장치의 볼륨과 음소거를 조절할 수 있습니다.

**[AudioSwitch.exe 다운로드](https://github.com/jdeploys/AudioSwitch/releases/latest/download/AudioSwitch.exe)** · [릴리스 노트와 체크섬](https://github.com/jdeploys/AudioSwitch/releases/latest) · [MIT 라이선스](LICENSE)

Windows 11 x64 · .NET Framework 4.8 · 한국어 UI · 설치 없이 실행

![출력 장치와 볼륨을 조절하는 트레이 팝업](docs/preview.png)
![전환 단축키 편집 화면](docs/shortcut.png)

## 처음 사용하기

1. `AudioSwitch.exe`를 원하는 폴더에 저장하고 실행합니다.
2. 작업 표시줄의 **파란 헤드폰 아이콘**을 클릭합니다. 아이콘이 보이지 않으면 숨겨진 아이콘 목록을 확인하세요.
3. 처음에는 현재 기본 출력이 스피커 카드에 표시됩니다. 각 카드의 **톱니바퀴**를 눌러 사용할 장치를 지정합니다.
4. 카드 이름을 클릭하거나 **Ctrl + Alt + F10**을 눌러 출력을 전환합니다.

장치를 카드에 지정하는 것만으로는 현재 출력이 바뀌지 않습니다. 다른 카드에 등록된 장치를 고르면 두 카드의 장치가 서로 바뀝니다.

## 자주 쓰는 기능

| 원하는 작업 | 조작 |
| --- | --- |
| 출력 추가 | 오른쪽 위 **+** → 등록할 장치 선택 |
| 추가한 카드 삭제 | 해당 카드의 **톱니바퀴** → **추가한 카드 삭제** |
| 볼륨 조절 | 슬라이더를 끌거나 슬라이더 위에서 휠 스크롤 |
| 음소거 또는 해제 | 슬라이더 왼쪽의 소리 아이콘 클릭 |
| 단축키 변경 | 하단 **전환 단축키** → 새 조합 입력 → **저장** |
| 단축키 초기화 | **전환 단축키** → **기본값 복원** → **저장** |
| 앱 종료 | 트레이 아이콘 우클릭 → **종료** |

단축키는 카드 순서대로 연결된 장치를 순환합니다. 등록하지 않은 장치로 듣고 있다면 헤드셋 카드부터 찾습니다. 다른 앱과 단축키가 충돌해 등록이 실패하면 기존 조합을 유지합니다.

## 장치가 보이지 않거나 소리가 그대로일 때

- **목록에 장치가 없어요.** Windows에서 활성화된 재생 장치만 표시합니다. **+** 목록에는 아직 등록하지 않은 장치만 나타납니다. 기존 카드의 장치를 바꾸려면 톱니바퀴를 사용하세요.
- **연결이 끊겼어요.** 등록 정보는 유지되고 단축키는 해당 장치를 건너뜁니다. 같은 장치 ID로 다시 연결되면 카드가 활성화됩니다. 드라이버 재설치로 ID가 바뀌면 톱니바퀴에서 다시 지정하세요.
- **특정 앱에서만 소리가 바뀌지 않아요.** AudioSwitch는 Windows 일반·멀티미디어 기본 출력만 변경합니다. 해당 앱이 특정 장치나 통신용 기본 출력을 사용하는지 확인하세요.

## 다운로드 확인

현재 실행 파일에는 코드 서명이 없습니다. 실행 파일을 받은 폴더에서 다음 명령을 실행하고, 같은 릴리스의 [SHA256SUMS.txt](https://github.com/jdeploys/AudioSwitch/releases/latest/download/SHA256SUMS.txt)와 해시를 비교할 수 있습니다.

```powershell
Get-FileHash .\AudioSwitch.exe -Algorithm SHA256
```

## 설정과 호환성

[개인정보 처리방침](PRIVACY.md)

장치 ID와 이름은 `%LOCALAPPDATA%\AudioSwitch\devices.txt`에, 단축키는 같은 폴더의 `shortcut.txt`에 저장합니다. 사용자 설정이 없으면 실행 파일 옆의 기존 `devices.txt`도 읽습니다.

기본 출력 전환에 Windows의 비공개 `IPolicyConfig` 인터페이스를 사용합니다. Windows 업데이트나 오디오 드라이버에 따라 동작이 달라질 수 있습니다.

## 빌드와 테스트

Windows 11 x64에서 .NET Framework 4.8과 Visual Studio Build Tools의 MSBuild가 필요합니다. `AudioSwitch.csproj`가 있는 폴더에서 실행합니다.

```powershell
# 실행 중인 앱을 교체하지 않고 bin\Release\AudioSwitch.exe 빌드
.\build.ps1 -Stage

# 임시 설정과 가상 장치로 회귀 테스트 실행
.\Tests\run.ps1
```

테스트에는 Windows 데스크톱 세션이 필요합니다. 트레이에서 앱을 종료한 뒤 `.\build.ps1`을 실행하면 `bin\AudioSwitch.exe`도 갱신됩니다.

## 라이선스

[MIT](LICENSE) © 2026 jdeploys
