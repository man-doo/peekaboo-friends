# 빼꼼 친구들 (Peekaboo Friends)

작업표시줄 뒤에서 빼꼼 나타나는 말랑 찹쌀떡 친구들이에요. 🎄
바탕화면에 두면 가끔 혼자 놀고, 말을 걸고, 친구끼리 인사하고, 크리스마스까지 며칠 남았는지 알려 줘요.

![작업표시줄 위의 친구들](docs/preview.png)

## 받기

1. [Releases](https://github.com/man-doo/peekaboo-friends/releases/latest)에서 `PeekabooFriends.exe`를 내려받아요.
2. 아무 폴더에나 두고 실행하면 끝이에요. 설치는 필요 없어요.

> 서명이 없는 프로그램이라 처음 실행할 때 "Windows의 PC 보호" 창이 뜰 수 있어요. **추가 정보 → 실행**을 누르면 돼요.
> 회사 PC는 보안 정책 때문에 막힐 수 있어요.

- Windows 10(1903 이후) · Windows 11. .NET Framework 4.8은 Windows에 기본으로 들어 있어요.

## 할 수 있는 것

- 친구 105명 · 제스처 17가지 (만세, 하이파이브, 볼 콕, 쿨쿨 …)
- 작업표시줄 뒤에서 빼꼼, 끌어서 아무 데나 두기, 크기 5단계
- 한 번에 최대 5명, 가까이 있는 친구끼리 인사하고 이야기하기
- 나만의 친구 만들기 (종류 · 색 · 모자 · 목도리 · 소품) 와 친구 코드로 주고받기
- 눈 내리기, 말풍선(크리스마스 D-day 등), 3분 동안 가만히 있으면 쿨쿨
- 발표 · 전체 화면 영상 중에는 알아서 숨기

![친구 고르기 창](docs/picker.png)

자세한 사용법은 친구 고르기 창 오른쪽 위의 **?** 버튼에 있어요.

## 업데이트

새 버전이 나오면 앱이 하루에 한 번 확인해서 **먼저 물어봐요**.
업데이트하면 Releases에 함께 올린 SHA-256 지문과 같은 파일인지 확인한 뒤에만 바꿔 끼우고, 친구와 설정은 그대로 남아요.

## 파일 · 인터넷

- 설정은 `%LOCALAPPDATA%\PeekabooFriends\settings.ini` 하나에만 저장해요. 레지스트리는 쓰지 않아요.
- "Windows 시작할 때 자동 실행"을 켜면 시작프로그램 폴더에 바로가기 하나를 만들어요.
- 인터넷은 업데이트 확인(GitHub) 때만 써요. 개인 정보는 보내지 않아요.

**지우기**: 메뉴에서 자동 실행을 끈 뒤, exe와 `%LOCALAPPDATA%\PeekabooFriends` 폴더를 지우면 끝이에요.

## 직접 빌드하기

필요한 것: Windows(.NET Framework 4.8 기본 포함), [Node.js](https://nodejs.org/) (빌드할 때만)

```powershell
powershell -ExecutionPolicy Bypass -File src\build.ps1
```

`PeekabooFriends.exe`가 저장소 맨 위 폴더에 만들어져요.

| 파일 | 하는 일 |
|---|---|
| `src/mochi.js`, `src/Mochi.cs` | 찹쌀떡 친구 그림 엔진 (JS 원본과 C# 포팅본이 똑같은 그림을 그림) |
| `src/mdata.js`, `src/gen-data.js` | 친구 목록과 빌드용 데이터 만들기 |
| `src/PeekabooFriends.cs` | 화면의 친구, 설정, 친구끼리 놀기, 말풍선, 눈 |
| `src/Picker.cs`, `src/Picker.xaml` | 친구 고르기 창, 나만의 친구 만들기 |
| `src/Custom.cs` | 친구 코드(PKB1-…) 만들기 · 읽기 |
| `src/Tray.cs`, `src/Updater.cs` | 알림 영역 아이콘, 자동 업데이트 |

## 새 버전 내기

```powershell
powershell -ExecutionPolicy Bypass -File release.ps1 -Version 1.1 -Notes "바뀐 점"
```

버전 숫자를 바꾸고 빌드한 뒤 `dist\`에 `PeekabooFriends.exe`와 `PeekabooFriends.exe.sha256`을 만들어요.
이 두 파일을 같은 Release(태그 `v1.1`)에 올리면 쓰는 사람들 앱이 업데이트를 알려 줘요.

## 글꼴

[주아(Jua)](https://fonts.google.com/specimen/Jua) · [고운돋움(Gowun Dodum)](https://fonts.google.com/specimen/Gowun+Dodum) — SIL Open Font License 1.1.
라이선스 전문은 [`src/fonts`](src/fonts)와 앱의 도움말에 있어요.

## 라이선스

코드는 [MIT](LICENSE)예요. 글꼴은 위의 SIL OFL 1.1을 따라요.

---

made by liger
