# 별이 보이는 언덕 - 데모 프로토타입

Unity 화면/입력 위에 C++ 네이티브 코어를 붙일 수 있게 만든 데모 프로젝트입니다.

## 원클릭 시작

Windows에서 `Start-Game.bat`을 실행합니다.

동작:

1. C++ 빌드 도구가 있으면 `StarHillCore.dll`을 빌드합니다.
2. Unity Editor가 있으면 Windows 실행 파일을 자동 빌드합니다.
3. Unity가 없으면 `winget`으로 Unity Hub와 Unity 2022 LTS 설치를 시도합니다.
4. 빌드된 `Builds\StarHillDemo\StarHillDemo.exe`를 실행합니다.

Unity 에디터만 열고 싶으면:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Start-StarHill.ps1 -OpenEditor
```

## 처음 받는 PC에서 설치부터 시작

PowerShell에서 아래 명령을 실행하면 저장소가 없을 때 클론하고, 이미 있으면 업데이트한 뒤 시작합니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Clone-Or-Start.ps1
```

저장소 밖에서 실행할 부트스트랩 파일이 필요하면 `scripts\Clone-Or-Start.ps1` 하나만 내려받아 실행하면 됩니다.

## GitHub 원격

권장 원격 저장소:

```powershell
git remote add origin https://github.com/4090mike-ux/new-name.git
```

토큰은 저장소나 스크립트에 넣지 마세요. GitHub 인증은 GitHub Desktop, GitHub CLI, 또는 Git Credential Manager로 처리하는 방식이 안전합니다.

## 현재 구현 범위

- 프롤로그
- 1장 폐업한 문구점
- 2장 편의점 앞 의자
- 3장 사라진 추모 공간과 도윤 심문
- 4장 증인의 증언
- 마지막 부재중 전화 확인
- 선택 성향 기록: 심판 수용, 회복 수용, 회피, 직면

Unity 씬은 런타임에서 UI를 생성합니다. `Assets/Scenes/Main.unity`를 열고 Play를 누르면 바로 시작됩니다.

## 배포용 단일 실행 파일

다른 PC에 저장소가 없어도 시작하게 하려면 `Install-Or-Start.bat`만 전달하면 됩니다.

- 저장소가 없으면 `%USERPROFILE%\StarHillDemo`에 클론합니다.
- 이미 있으면 `git pull --ff-only`로 업데이트합니다.
- 그 다음 `Start-Game.bat`을 실행합니다.
