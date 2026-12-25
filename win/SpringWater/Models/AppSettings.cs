namespace SpringWater;

public sealed class HistoryColumn
{
    public int Book { get; set; }

    public int Chapter { get; set; }

    public int Verse { get; set; }
}

public sealed class HistoryEntry
{
    public int Book { get; set; }

    public int Chapter { get; set; }

    public int Verse { get; set; }

    public DateTime? Started { get; set; }

    public List<HistoryColumn> Columns { get; set; } = [];
}

public sealed class SearchFindEntry
{
    public List<string> Words { get; set; } = [];

    public List<string> Versions { get; set; } = [];

    public DateTime? Started { get; set; }
}

public sealed class PassageFindEntry
{
    public string Reference { get; set; } = "";

    public List<string> Versions { get; set; } = [];

    public DateTime? Started { get; set; }
}

public sealed class AppSettings
{
    public int PaneCount { get; set; } = 4;

    public bool LinkPanes { get; set; } = true;

    public bool VerticalLayout { get; set; } = true;

    public bool ShowVersionName { get; set; } = true;

    public bool ShowBookName { get; set; } = true;

    public bool BlankLine { get; set; }

    public int Book { get; set; } = 1;

    public int Chapter { get; set; } = 1;

    public int Verse { get; set; } = 1;

    public string FontName { get; set; } = AppFonts.DefaultName;

    public double FontSize { get; set; } = 16;

    public int Indent { get; set; } = 8;

    public string[] PaneTranslations { get; set; } = ["kornkrv", "kordob", "engNASB", "engNLT"];

    public List<HistoryEntry> History { get; set; } = [];

    public List<string[]> PassageVersionSets { get; set; } = [];

    public List<string[]> SearchVersionSets { get; set; } = [];

    public List<SearchFindEntry> SearchFindHistory { get; set; } = [];

    public List<PassageFindEntry> PassageFindHistory { get; set; } = [];

    public double? WindowLeft { get; set; }

    public double? WindowTop { get; set; }

    public double? WindowWidth { get; set; }

    public double? WindowHeight { get; set; }

    public bool WindowMaximized { get; set; }
}
