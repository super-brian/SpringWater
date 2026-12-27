# 샘물 (SpringWater)

[한국어](#한국어) · [English](#english)

## 한국어

샘물(SpringWater)은 예전 Bethlehem 프로그램을 다시 만든 성경 읽기 프로그램입니다. Windows 앱(WPF)과 Mac 앱(SwiftUI)이 있습니다. 같은 `.bdf` 파일을 읽고, 한글 번역과 영어 번역을 함께 보여 줍니다.

창 제목에는 버전이 붙습니다. 두 앱은 같은 버전을 쓰고, 커밋할 때마다 버전이 올라갑니다. 버전은 Windows 앱은 `win/SpringWater/SpringWater.csproj`, Mac 앱은 Xcode 프로젝트의 `MARKETING_VERSION`에 있습니다.

아래 단축키는 Windows 기준입니다. Mac에서는 Ctrl 대신 ⌘, Alt 대신 ⌥를 누릅니다. 화면 사진은 예전 Windows 버전입니다.

### 성경보기

`성경보기`(Ctrl+1)는 창을 최대 4개까지 엽니다. 기본은 4개의 세로 창이고, 창이 연동되어 책과 장이 같이 움직입니다. 각 창은 번역을 따로 고릅니다. 처음 네 창의 기본 번역은 개역개정, 우리말성경, NASB, NLT입니다. 마우스로 창을 누르면 그 창이 현재 창이 됩니다. 현재 창의 머리만 현재 절과 같은 노란색입니다. 다른 창의 머리는 그 창의 배경색입니다.

성경보기에서 Ctrl+F를 누르면 `장/절 이동` 창이 뜹니다. `마1`이나 `마 1:10`처럼 입력하고 Enter를 누르면 창이 닫히고 그 장이나 절로 갑니다. 다른 화면에서 Ctrl+F는 `단어로구절찾기`를 엽니다.

현재 절은 노란색입니다. 파란 절은 복사할 절이고, 현재 창에만 보입니다. 마우스로 누른 절이나, 방향키로 파란 절에 들어가면 보라색입니다. 클릭은 그 절만 선택합니다. Ctrl+클릭은 더하고, Shift+클릭은 범위를 선택합니다. Ctrl+C는 현재 창에서 선택한 절을 복사합니다. Esc는 선택을 지우고 현재 절은 남깁니다.

위, 아래 방향키는 현재 절을 옮깁니다. Page Up, Page Down도 현재 절만 옮기고 선택은 바꾸지 않습니다. Alt+위, 아래는 10절씩, Ctrl+위, 아래는 장의 첫 절이나 마지막 절로 옮깁니다. Tab과 Shift+Tab은 현재 창을 바꿉니다. 왼쪽, 오른쪽 방향키는 장을 바꿉니다. 장의 첫 절에서 위 방향키를 누르면 이전 장의 마지막 절로 갑니다. 마지막 절에서 아래 방향키를 누르면 다음 장으로 가지 않고, 그 절의 배경이 테두리색에서 원래 색으로 돌아옵니다. 마우스 휠은 현재 창만 움직입니다. 다른 창은 현재 절이 바뀔 때만, 그 절이 다 보이도록 움직입니다. 그냥 클릭한 절은 모든 창에서 가운데로 옵니다.

Windows에서는 이 창이 앞에 있으면 제목 표시줄이 흰색이고, 다른 창이 앞에 있으면 회색입니다.

구약과 신약은 책 목록이 따로 있습니다. 책을 고르면 포커스가 현재 창으로 갑니다. 장 목록과 이전, 다음 단추로 현재 책을 이동합니다. `히스토리`에는 최근 100개의 창 조합이 남습니다. 연동이 켜져 있으면 `갈 6, 갈 6, 갈 6, 갈 6`처럼 보이고, 꺼져 있으면 `갈 6, 창 2, 갈 6, 마 5`처럼 각 창의 위치가 보입니다. 같은 조합은 하나만 남고, 가장 최근 것이 위에 옵니다. 처음 연 시각도 함께 보입니다. `찾기` > `히스토리`도 같은 목록입니다.

보기 메뉴에서는 창 개수(1-4), 창 연동, 세로 배치, 번역판명, 책명, 절 사이 빈 줄, 글꼴을 바꿉니다. Windows의 기본 글꼴은 앱에 포함된 Pretendard이고, 설치한 한글 글꼴도 고를 수 있습니다. A-와 A+는 글자 크기를 바꿉니다. 글꼴과 글자 크기는 두 찾기 화면에도 바로 적용됩니다. Mac에서는 Apple SD Gothic Neo, AppleGothic, AppleMyungjo 중에서 고릅니다.

![성경보기. 마태복음 1장을 네 번역으로 연 화면](docs/reader.png)

### 단어로구절찾기

`단어로구절찾기`(Ctrl+2)는 낱말을 최대 3개까지 찾습니다. AND는 낱말이 모두 있는 절만 찾고, OR는 하나라도 있는 절을 찾습니다. 책 목록이나 구약, 신약, 전체로 범위를 정합니다. 화면을 열면 첫 낱말 칸이 선택되어 바로 입력할 수 있습니다.

찾을 번역을 체크합니다. A는 모두, K는 한글, E는 영어, U는 선택을 해제합니다. `성경보기 버전들만 선택`은 성경보기에 열린 번역만 체크합니다. `히스토리`에는 최근에 찾은 낱말과 번역이 100개까지 남고, 고르면 다시 찾습니다. 찾은 낱말은 색으로 표시됩니다. 결과를 두 번 클릭하면 그 절이 성경보기에서 열립니다. 찾기는 3,000절에서 멈춥니다. Ctrl+C는 선택한 결과를 복사합니다.

![단어로구절찾기. 나라, 의, 마를 찾은 화면](docs/word-search.png)

### 장절로구절찾기

`장절로구절찾기`(Ctrl+3 또는 Ctrl+G)는 한 본문을 체크한 번역마다 이어서 보여 줍니다. 화면을 열면 마지막으로 찾을 때 쓴 번역이 체크되어 있고, `성경보기 버전들만 선택`을 누르면 성경보기에 열린 번역만 체크합니다. 한 절도 이 화면에서 번역마다 보여 줍니다. 화면을 열면 입력 칸의 내용이 모두 선택되어 바로 새로 입력할 수 있습니다. 성경절을 입력하고 Enter 또는 이동을 누릅니다. 절을 두 번 클릭하면 성경보기에서 그 절이 열립니다. `입력예`에 입력할 수 있는 형식이 있습니다. `히스토리`에는 최근에 찾은 성경절과 번역이 100개까지 남습니다. 한 번에 1,200절까지만 보여 줍니다.

![장절로구절찾기. 마태복음 5장 3-8절](docs/passage.png)

대괄호는 있어도 되고 없어도 됩니다.

- `창 12:1` 한 절
- `창 12:1-5` 여러 절
- `창 12:5-13:3` 장을 이어서
- `창 12:1,3,5,9` 절을 각각, 최대 5절
- `창 12` 또는 `창 12:` 한 장 전체
- `창 5-7` 또는 `창 5:-7:` 여러 장
- `로마서 5장 18절`, `로마서 5장 18절부터 21절까지`처럼 장과 절을 써도 됩니다.
- `요3:16, 12:28, 눅 17:21` 쉼표로 이어서 최대 10개. 책 이름을 빼면 앞의 책을 씁니다.

한글 약자(`요3:16`), 한글 책 이름, 영어 책 이름(`John 3:16`)을 모두 쓸 수 있습니다.

### 폴더

- `win/` 윈도 앱(WPF). `win/SpringWater.slnx`를 엽니다.
- `mac/` 맥 앱(SwiftUI). `mac/SpringWaterMac.xcodeproj`를 엽니다.
- `shared/Bibles/` 두 앱이 함께 쓰는 `.bdf` 성경 파일
- `publish/` Release 빌드 결과

### Windows에서 실행

.NET 10 SDK가 필요합니다.

```powershell
dotnet run --project win/SpringWater/SpringWater.csproj
```

Release 빌드는 프로그램을 `publish\SpringWater.exe`로 만들고, 그 폴더를 `publish\SpringWater.zip`으로 묶습니다. 같은 이름의 `.bdf` 파일이 이미 있으면 덮어쓰지 않습니다.

`.bdf` 파일은 `shared/Bibles`에 있습니다. 빌드할 때 없는 파일만 프로그램과 같은 폴더로 복사합니다. 프로그램은 그 폴더의 `.bdf` 파일만 읽습니다. `파일` > `데이터 폴더 열기`로 그 폴더를 엽니다.

창 배치, 글꼴, 히스토리, 저장한 번역 묶음은 `%AppData%\SpringWater\settings.json`에 저장됩니다. 장을 옮기면 히스토리도 바로 저장됩니다. 그 파일이 아직 없으면 예전 `%AppData%\Bethlehem\settings.json`을 읽습니다.

### Mac에서 실행

macOS 15 이상에서 실행됩니다. 빌드하려면 Xcode 26 이상이 필요합니다. `mac/SpringWaterMac.xcodeproj`를 열어 실행하거나, 터미널에서 Release로 빌드합니다.

```bash
xcodebuild -project mac/SpringWaterMac.xcodeproj -scheme SpringWater -configuration Release build
```

Release 빌드는 앱을 `publish/SpringWater.app`에 복사하고, 전에 있던 앱을 바꿉니다. `shared/Bibles`의 `.bdf` 파일은 빌드할 때 앱 안으로 복사됩니다. 앱 메뉴의 `데이터 폴더 열기`로 그 폴더를 엽니다.

설정은 `~/Library/Application Support/SpringWater/settings.json`에 저장됩니다.

## English

SpringWater is a Bible reader rebuilt from the old Bethlehem program, with a Windows app (WPF) and a Mac app (SwiftUI). The Korean name is 샘물. It reads the same `.bdf` files and shows Korean and English translations together.

The window title includes the version. Both apps share one version, which goes up with every commit. The Windows app takes it from `win/SpringWater/SpringWater.csproj`, and the Mac app from `MARKETING_VERSION` in the Xcode project.

Shortcuts below are for Windows. On a Mac, press ⌘ for Ctrl and ⌥ for Alt. The screenshots show an older Windows version.

### Bible reader

`성경보기` (Ctrl+1) opens up to four panes. The default is four linked columns, so the book and chapter move together. Each pane has its own translation. The first four defaults are 개역개정, 우리말성경, NASB, and NLT. Click a pane to make it active. Only the active pane's header uses the current-verse yellow. The other headers use that pane's own background.

Ctrl+F in the reader opens the `장/절 이동` box. Type a reference such as `마1` or `마 1:10` and press Enter: the box closes and the reader goes to that chapter or verse. On the other screens, Ctrl+F opens `단어로구절찾기`.

The current verse is yellow. Blue verses are the ones to copy, and they appear only on the active pane. A verse is purple when it is both current and selected: after a mouse click, or when an arrow key lands on a blue verse. A click selects that verse only. Ctrl+click adds verses and Shift+click selects a range. Ctrl+C copies the selection on the active pane. Esc clears the selection and leaves the current verse.

Up and Down move the current verse. Page Up and Page Down move it without changing the selection. Alt+Up and Alt+Down move it ten verses, and Ctrl+Up and Ctrl+Down move it to the first or last verse of the chapter. Tab and Shift+Tab change the active pane. Left and Right change the chapter. Up on the first verse opens the previous chapter at its last verse. Down on the last verse stays there and fades that verse from its border color back to yellow, or to purple if it is selected. The mouse wheel scrolls only the active pane. Other panes move only when the current verse changes, and only far enough to show that verse. A plain click centers the verse in every pane.

On Windows, the title bar is white while this window is in front and gray when another window is.

The Old Testament and New Testament have separate book lists. Choosing a book moves focus to the active pane. Chapter, previous, and next buttons move through the active book. `히스토리` keeps the last 100 pane combinations. With linking on, an item looks like `갈 6, 갈 6, 갈 6, 갈 6`. With linking off, it shows each pane, such as `갈 6, 창 2, 갈 6, 마 5`. The same combination is stored once, with the latest at the top, and the time it was first opened. `찾기` > `히스토리` is the same list.

View menu: pane count (1-4), link panes, vertical layout, translation name, book name, blank line between verses, and font. On Windows the default is the bundled Pretendard, and installed Korean fonts are listed too. A- and A+ change the size. The font and size also apply to both find screens right away. The Mac app offers Apple SD Gothic Neo, AppleGothic, and AppleMyungjo.

![Bible reader, four translations of Matthew 1](docs/reader.png)

### Word search

`단어로구절찾기` (Ctrl+2) searches up to three words. AND requires every word. OR matches any of them. Limit the range with the book lists, or with 구약, 신약, and 전체. Opening the screen selects the first word box, so you can type right away.

Check the translations to search. A selects all, K Korean, E English, and U clears them. `성경보기 버전들만 선택` checks only the ones open in the reader. `히스토리` keeps the last 100 searches, with their words and translations. Choose one to run it again. Matching words are highlighted. Double-click a hit to open that verse in the reader. The search stops after 3,000 verses. Ctrl+C copies the selected hits.

![Word search for 나라, 의, and 마](docs/word-search.png)

### Passage lookup

`장절로구절찾기` (Ctrl+3 or Ctrl+G) shows one passage in the checked translations, stacked. It opens with the translations from the last lookup, and `성경보기 버전들만 선택` checks only the ones open in the reader. A single verse stays on this screen and is shown in each checked translation. Opening the screen selects everything in the reference box, so you can type a new one right away. Press Enter or 이동 to look it up. Double-click a verse to open it in the reader. `입력예` lists the accepted forms. `히스토리` keeps the last 100 references and their translations. One lookup shows up to 1,200 verses.

![Passage lookup for Matthew 5:3-8](docs/passage.png)

Accepted references, with or without brackets:

- `창 12:1` one verse
- `창 12:1-5` a verse range
- `창 12:5-13:3` across chapters
- `창 12:1,3,5,9` up to five separate verses
- `창 12` or `창 12:` a whole chapter
- `창 5-7` or `창 5:-7:` a chapter range
- `로마서 5장 18절` or `로마서 5장 18절부터 21절까지` with the Korean words for chapter and verse
- `요3:16, 12:28, 눅 17:21` up to ten references separated by commas. One without a book name uses the book before it.

Korean abbreviations (`요3:16`), full Korean book names, and English names (`John 3:16`) all work.

### Folders

- `win/` Windows app (WPF). Open `win/SpringWater.slnx`.
- `mac/` Mac app (SwiftUI). Open `mac/SpringWaterMac.xcodeproj`.
- `shared/Bibles/` The `.bdf` Bible files both apps use
- `publish/` Release build output

### Run on Windows

Requires the .NET 10 SDK.

```powershell
dotnet run --project win/SpringWater/SpringWater.csproj
```

A Release build writes `publish\SpringWater.exe` and packs that folder into `publish\SpringWater.zip`. An existing `.bdf` file with the same name is left as it is.

The `.bdf` files are in `shared/Bibles`. A build copies a file next to the program only when that file is not already there. The program reads only the `.bdf` files in that folder. `파일` > `데이터 폴더 열기` opens it.

Pane layout, fonts, history, saved translation sets, and the window position are stored in `%AppData%\SpringWater\settings.json`. Changing chapter saves the history immediately. If that file is not there yet, the old `%AppData%\Bethlehem\settings.json` is read.

### Run on a Mac

The app runs on macOS 15 or later. Building it needs Xcode 26 or later. Open `mac/SpringWaterMac.xcodeproj` and run it, or make a Release build in Terminal.

```bash
xcodebuild -project mac/SpringWaterMac.xcodeproj -scheme SpringWater -configuration Release build
```

A Release build copies the app to `publish/SpringWater.app`, replacing the one there. The build also copies the `.bdf` files from `shared/Bibles` into the app. `데이터 폴더 열기` in the app menu opens that folder.

Settings are stored in `~/Library/Application Support/SpringWater/settings.json`.
