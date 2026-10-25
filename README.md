# Bethlehem

[한국어](#한국어) · [English](#english)

## 한국어

예전 Bethlehem 프로그램을 WPF로 다시 만든 Windows 성경 읽기 프로그램입니다. 같은 `.bdf` 파일을 읽고, 한글 번역과 영어 번역을 함께 보여 줍니다.

창 제목에는 `Bethlehem/Bethlehem.csproj`의 버전이 붙습니다. 지금은 1.0.0입니다.

### 성경보기

`성경보기`는 창을 최대 4개까지 엽니다. 기본은 4개의 세로 창이고, 창이 연동되어 책과 장이 같이 움직이며 스크롤도 맞춥니다. 각 창은 번역을 따로 고릅니다. 처음 네 창의 기본 번역은 개역개정, 우리말성경, NASB, NLT입니다.

구약과 신약은 책 목록이 따로 있습니다. 장 목록과 이전, 다음 단추로 현재 책을 이동합니다. 절을 클릭하면 선택됩니다. Ctrl+클릭은 절을 더하고, Shift+클릭은 범위를 선택합니다. Ctrl+C는 선택한 절을 복사합니다.

보기 메뉴에서는 창 개수(1-4), 창 연동, 세로 배치, 번역판명, 책명, 절 사이 빈 줄, 글꼴(Malgun Gothic, Gulim, Batang)을 바꿉니다. A-와 A+는 글자 크기를 바꿉니다.

![성경보기. 로마서 2장을 네 번역으로 연 화면](docs/reader.png)

### 단어로성구찾기

`단어로성구찾기`(Ctrl+F)는 낱말을 최대 3개까지 찾습니다. AND는 낱말이 모두 있는 절만 찾고, OR는 하나라도 있는 절을 찾습니다. 책 목록이나 구약, 신약, 전체로 범위를 정합니다.

찾을 번역을 체크합니다. A는 모두, K는 한글, E는 영어, U는 선택을 해제합니다. `버전 기록`에는 예전에 체크했던 번역 묶음이 남습니다. 찾은 낱말은 색으로 표시됩니다. 결과를 클릭하면 그 절이 성경보기에서 열립니다. 찾기는 3,000절에서 멈춥니다. Ctrl+C는 선택한 결과를 복사합니다.

![단어로성구찾기. 한글 낱말 세 개를 찾은 화면](docs/word-search.png)

### 장절로성구찾기

`장절로성구찾기`(Ctrl+G)는 한 본문을 체크한 번역마다 이어서 보여 줍니다. 성경절을 입력하고 Enter 또는 이동을 누릅니다. 절을 두 번 클릭하면 성경보기에서 그 절이 열립니다. `입력예`에 입력할 수 있는 형식이 있습니다. 한 본문은 1,200절에서 멈춥니다.

![장절로성구찾기. 창세기 1장 1-10절](docs/passage.png)

대괄호는 있어도 되고 없어도 됩니다.

- `창 12:1` 한 절
- `창 12:1-5` 여러 절
- `창 12:5-13:3` 장을 이어서
- `창 12:1,3,5,9` 절을 각각, 최대 5절
- `창 12` 또는 `창 12:` 한 장 전체
- `창 5-7` 또는 `창 5:-7:` 여러 장

한글 약자(`요3:16`), 한글 책 이름, 영어 책 이름(`John 3:16`)을 모두 쓸 수 있습니다. `찾기` > `히스토리`에 최근에 본 곳이 남습니다.

### 실행

Windows와 .NET 10 SDK가 필요합니다.

```powershell
dotnet run --project Bethlehem/Bethlehem.csproj
```

Release 빌드는 프로그램을 `publish\`에 만듭니다.

성경 본문은 이 저장소에 없습니다. 프로그램을 시작하면 프로그램 폴더에서 위로 올라가며, `.bdf` 파일이 있는 첫 `BethlehemOld` 폴더를 사용합니다. 그 폴더를 이 저장소 옆이나 빌드된 프로그램 옆에 두십시오. `파일` > `데이터 폴더 열기`로 그 폴더를 엽니다. 번역 이름은 `Bethlehem/Resources/translations.txt`에 있습니다.

창 배치, 글꼴, 히스토리, 저장한 번역 묶음은 `%AppData%\Bethlehem\settings.json`에 저장됩니다.

## English

Windows Bible reader rebuilt in WPF from the old Bethlehem program. It reads the same `.bdf` files and shows Korean and English translations together.

The window title includes the version from `Bethlehem/Bethlehem.csproj` (currently 1.0.0).

### Bible reader

`성경보기` opens up to four panes. The default is four columns, linked, so the book and chapter stay together and scrolling stays aligned. Each pane has its own translation. The first four defaults are 개역개정, 우리말성경, NASB, and NLT.

The Old Testament and New Testament have separate book lists. Chapter, previous, and next buttons move through the active book. Click a verse to select it. Ctrl+click adds verses and Shift+click selects a range. Ctrl+C copies the selection.

View menu: pane count (1-4), link panes, vertical layout, translation name, book name, blank line between verses, and font (Malgun Gothic, Gulim, or Batang). A- and A+ change the size.

![Bible reader, four translations of Romans 2](docs/reader.png)

### Word search

`단어로성구찾기` (Ctrl+F) searches up to three words. AND requires every word. OR matches any of them. Limit the range with the book lists, or with 구약, 신약, and 전체.

Check the translations to search. A selects all, K Korean, E English, and U clears them. `버전 기록` keeps earlier sets of checked translations. Matching words are highlighted. Click a hit to open that verse in the reader. The search stops after 3,000 verses. Ctrl+C copies the selected hits.

![Word search for three Korean words](docs/word-search.png)

### Passage lookup

`장절로성구찾기` (Ctrl+G) shows one passage in the checked translations, stacked. Type a reference and press Enter or 이동. Double-click a verse to open it in the reader. `입력예` lists the accepted forms. A passage stops after 1,200 verses.

![Passage lookup for Genesis 1:1-10](docs/passage.png)

Accepted references, with or without brackets:

- `창 12:1` one verse
- `창 12:1-5` a verse range
- `창 12:5-13:3` across chapters
- `창 12:1,3,5,9` up to five separate verses
- `창 12` or `창 12:` a whole chapter
- `창 5-7` or `창 5:-7:` a chapter range

Korean abbreviations (`요3:16`), full Korean book names, and English names (`John 3:16`) all work. `찾기` > `히스토리` keeps recent places.

### Run

Requires the .NET 10 SDK on Windows.

```powershell
dotnet run --project Bethlehem/Bethlehem.csproj
```

A Release build writes the program to `publish\`.

The Bible text is not in this repository. On startup the program walks up from its folder and uses the first `BethlehemOld` directory that contains `.bdf` files. Put that folder next to this repo, or next to the built program. `파일` > `데이터 폴더 열기` opens it. The translation names are listed in `Bethlehem/Resources/translations.txt`.

Settings, including pane layout, fonts, history, and saved translation sets, are stored in `%AppData%\Bethlehem\settings.json`.