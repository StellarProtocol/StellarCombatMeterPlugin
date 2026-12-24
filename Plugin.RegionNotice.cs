using System;
using Stellar.Abstractions.Services;
using Stellar.CombatMeter.LogUpload;

namespace Stellar.CombatMeter;

// Settings › Uploads / Account on a client whose region the log server doesn't accept (approved option B, 2026-12-25,
// _scratch\prototypes\combatmeter-region-unsupported.html): both tabs STAY in the strip, but each one's whole body is
// replaced by ONE SectionPanel (the tab's own caption) holding a round "i" badge + the wrapped notice
// "StellarLogs uploads aren't available for your game region (Global). Your runs are still saved in History on this PC."
// History hides its upload controls in the same state (Plugin.HistoryWindow.RunPanel.cs).
//
// Live: the framework reports "unknown" for the first seconds after boot, then latches the detected region, so the
// swap is a ConditionalElement on CurrentRegionUploadable (an enum compare, polled with the window's refresh) — both
// branches are built once, nothing is rebuilt when the region latches.
public sealed partial class Plugin
{
    /// <summary>Wraps a settings tab body: <paramref name="content"/> while the region may upload, else the
    /// region notice panel captioned with <paramref name="captionKey"/>. Fill: the KeepAlive tab slot stretches the
    /// body, and the active branch must pass that height on so each body's VerticalFill keeps its panels top-aligned.</summary>
    private HudElement RegionGatedTab(HudElement content, string captionKey)
        => new ConditionalElement(() => CurrentRegionUploadable, content,
            SettingsTabColumn(RegionNoticePanel(captionKey)), Fill: true);

    // Two lines of plain 14 px text — the same 36 px slot as the Uploads tab's "update the plugin" notice. Every locale's
    // notice wraps to two lines at this width (fil, the longest, is ~140 characters).
    private const float RegionNoticeH = 36f;

    // A Row centres its children vertically and can't top-align, so the row is pinned to the two-line height and the
    // badge sits in a Column of exactly that height (badge + filler below): the badge lands on the first line and the
    // text fills the row from the top. ⚠️ NOT the always-true Fill Conditional top-align trick: in this fixed-height
    // window its flexible height escaped through the Row and the panel, so the panel stretched into the tab's slack
    // and the text floated to the middle of it (in-game, Global client, 2026-12-25).
    private HudElement RegionNoticePanel(string captionKey) => SectionPanel(() => _loc.T(captionKey), null,
        new RowElement(new HudElement[]
        {
            new SpacerElement(0f, RegionNoticeH),
            new CellElement(new ColumnElement(new HudElement[]
            {
                InfoBadge(),
                new SpacerElement(0f, RegionNoticeH - HelpSize - 0.01f),   // − the 0.01 gap: exactly RegionNoticeH
            }, Gap: 0.01f), Width: HelpSize),
            new CellElement(new TextElement(RegionNoticeText, Color: () => TextColor()) { MaxLines = 2 }, Weight: 1f),
        }, Gap: 8f));

    // The round "i": the house "?" help dot's exact shape and colours (24 × 24, Neutral fill, bold 12 Neutral-text
    // glyph, R1/R4 — Plugin.Style.Help.cs), minus the Selectable — it explains, it doesn't open anything.
    private HudElement InfoBadge() => new BubbleElement(new RowElement(new HudElement[]
        {
            new SpacerElement(0f, HelpSize),
            new TextElement(() => "i", Color: () => NeutralText(), Width: HelpSize, Align: TextAlign.Center,
                NoWrap: true, FontSize: 12) { Bold = true, CenterGlyphs = true },
        }, Gap: 0.01f, Justify: RowJustify.Center))
    {
        FillColorFn = () => Fade(NeutralFill()),
        CornerRadius = RoundRadius(HelpSize), PaddingX = 0f, PaddingY = 0f, MaxWidth = HelpSize,
    };

    // The notice, composed only when the region code or the language changes (the Func is polled on every refresh).
    // The code is compared by VALUE — no promise the framework hands back the same string instance each read.
    private string? _regionNoticeCode, _regionNoticeLang;
    private string _regionNoticeText = "";

    private string RegionNoticeText()
    {
        string code = _services.GameEnvironment.RegionCode;
        string lang = _loc.Language;
        if (string.Equals(code, _regionNoticeCode, StringComparison.Ordinal) && ReferenceEquals(lang, _regionNoticeLang))
            return _regionNoticeText;
        _regionNoticeCode = code; _regionNoticeLang = lang;
        string name = RegionGate.DisplayNameKey(code) is { } key ? _loc.T(key) : RegionGate.RawDisplayName(code);
        return _regionNoticeText = _loc.TFormat("cfg.region.unsupported", name);
    }
}
