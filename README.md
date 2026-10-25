# Bethlehem

Windows Bible reader rebuilt in WPF from the old Bethlehem program. It reads the same `.bdf` files and shows Korean and English translations together.

The window title includes the version from `Bethlehem/Bethlehem.csproj` (currently 1.0.0).

## Bible reader

`성경보기` opens up to four panes. The default is four columns, linked, so the book and chapter stay together and scrolling stays aligned. Each pane has its own translation. The first four defaults are 개역개정, 우리말성경, NASB, and NLT.

The Old Testament and New Testament have separate book lists. Chapter, previous, and next buttons move through the active book. Click a verse to select it. Ctrl+click adds verses and Shift+click selects a range. Ctrl+C copies the selection.

View menu: pane count (1-4), link panes, vertical layout, translation name, book name, blank line between verses, and font (Malgun Gothic, Gulim, or Batang). A- and A+ change the size.

![Bible reader, four translations of Romans 2](docs/reader.png)

## Word search

`단어로성구찾기` (Ctrl+F) searches up to three words. AND requires every word. OR matches any of them. Limit the range with the book lists, or with 구약, 신약, and 전체.

Check the translations to search. A selects all, K Korean, E English, and U clears them. `버전 기록` keeps earlier sets of checked translations. Matching words are highlighted. Click a hit to open that verse in the reader. The search stops after 3,000 verses. Ctrl+C copies the selected hits.

![Word search for three Korean words](docs/word-search.png)

## Passage lookup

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

## Run

Requires the .NET 10 SDK on Windows.

```powershell
dotnet run --project Bethlehem/Bethlehem.csproj
```

A Release build writes the program to `publish\`.

The Bible text is not in this repository. On startup the program walks up from its folder and uses the first `BethlehemOld` directory that contains `.bdf` files. Put that folder next to this repo, or next to the built program. `파일` > `데이터 폴더 열기` opens it. The translation names are listed in `Bethlehem/Resources/translations.txt`.

Settings, including pane layout, fonts, history, and saved translation sets, are stored in `%AppData%\Bethlehem\settings.json`.