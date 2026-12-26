using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using SpacerUnion.Common;

namespace SpacerUnion.Windows
{
    // The search box of the settings page
    public partial class SettingsMain
    {
        // Search state: all options stay on the page, the search only marks what it found and lets
        // the user walk through the marks (like in a browser).
        private readonly List<Setting> matches = new List<Setting>();

        // Green marker of a found option: a stripe at the left edge of its section box.
        private const int MatchStripe = 4;
        private Color matchStripeColor = Color.FromArgb(60, 150, 60);

        private string searchPlaceholder = "";

        //============================================= search ==============================================

        // Height of the search row: the buttons next to the field follow the interface font, and the
        // host panel follows them. The field itself keeps the height of the font, see LayoutSearchField.
        private void LayoutSearchRow()
        {
            if (panelSearchHost == null || panelSearch == null || panelSearchButtons == null)
            {
                return;
            }

            // No vertical insets inside the frame: the field is centered by LayoutSearchField itself.
            panelSearch.Padding = new Padding(8, 0, 4, 0);

            int font = SearchFieldHeight;
            int height = Math.Max(panelSearchButtons.PreferredSize.Height, font + 6);

            // The frame of the field and the buttons next to it are the same height: the row of the
            // table above takes its own height from these controls, so it must not be bigger.
            panelSearch.Height = height;
            panelSearchHost.Height = height + panelSearchHost.Padding.Vertical;

            LayoutSearchField();
        }

        // Height of the search field: the height of the font plus a pixel above and below the line, so
        // that the bottom of letters with a descender always has place.
        private int SearchFieldHeight
        {
            get
            {
                return textBoxSearch.Font.Height + 2;
            }
        }

        // The field is as high as its font and sits in the middle of its frame. The frame never moves,
        // so that place is computed once and only reused; the width follows the window every time.
        private void LayoutSearchField()
        {
            if (textBoxSearch == null || panelSearch == null)
            {
                return;
            }

            if (searchFieldTop < 0)
            {
                searchFieldTop = (panelSearch.ClientSize.Height - SearchFieldHeight) / 2;

                if (searchFieldTop < 0)
                {
                    searchFieldTop = 0;
                }
            }

            int width = panelSearch.ClientSize.Width - panelSearch.Padding.Left - panelSearch.Padding.Right;

            if (width < 8)
            {
                width = 8;
            }

            textBoxSearch.SetBounds(panelSearch.Padding.Left, searchFieldTop, width, SearchFieldHeight);
        }

        // The designer creates an ordinary text box; the one that centers its text is a private helper,
        // so the control is swapped here. The field keeps its type: everything else works through it.
        private void UseCenteredSearchBox()
        {
            Control host = textBoxSearch.Parent;

            if (host == null)
            {
                return;
            }

            SearchTextBox field = new SearchTextBox();
            field.BorderStyle = textBoxSearch.BorderStyle;
            // Not Dock.Fill: the field keeps the height of its font and is placed by LayoutSearchField.
            field.Dock = DockStyle.None;
            field.Font = textBoxSearch.Font;
            field.TabIndex = textBoxSearch.TabIndex;

            host.Controls.Remove(textBoxSearch);
            textBoxSearch.Dispose();

            textBoxSearch = field;
            host.Controls.Add(field);
        }

        private void SetupSearchBox()
        {
            buttonClearSearch.Text = ClearGlyph;
            ShowPlaceholder();

            buttonClearSearch.Click += delegate { ClearSearch(); textBoxSearch.Focus(); };
            buttonSearchNext.Click += delegate { MoveMatch(1); textBoxSearch.Focus(); };
            buttonSearchPrev.Click += delegate { MoveMatch(-1); textBoxSearch.Focus(); };
            textBoxSearch.TextChanged += delegate { if (!placeholderShown) { UpdateSearch(); } };
            textBoxSearch.KeyDown += new KeyEventHandler(OnSearchKeyDown);
            textBoxSearch.GotFocus += delegate { HidePlaceholder(); };
            textBoxSearch.LostFocus += delegate { if (textBoxSearch.Text.Length == 0) { ShowPlaceholder(); } };
        }

        private void ShowPlaceholder()
        {
            placeholderShown = true;
            textBoxSearch.ForeColor = Theme.FgMuted;

            if (textBoxSearch.Text.Length == 0 || textBoxSearch.Text == searchPlaceholder)
            {
                textBoxSearch.Text = searchPlaceholder;
            }

            buttonClearSearch.Enabled = false;
        }

        private void HidePlaceholder()
        {
            if (!placeholderShown)
            {
                return;
            }

            placeholderShown = false;
            textBoxSearch.ForeColor = Theme.FgPrimary;

            if (textBoxSearch.Text == searchPlaceholder)
            {
                textBoxSearch.Text = "";
            }
        }

        private void ClearSearch()
        {
            placeholderShown = false;
            textBoxSearch.Text = "";
            ShowPlaceholder();
            UpdateSearch();
        }

        // The page is never rebuilt while searching: every option keeps its place, we only mark the
        // options that contain the query and remember them in page order.
        private void UpdateSearch()
        {
            string query = Query;
            bool searching = query.Length != 0;

            matches.Clear();
            matchIndex = -1;

            for (int i = 0; i < settings.Count; i++)
            {
                Setting setting = settings[i];

                // A hidden option and a blank line can never be a hit.
                if (!IsOption(setting))
                {
                    continue;
                }

                bool match = searching && setting.SearchText.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

                setting.IsMatch = match;

                if (match)
                {
                    matches.Add(setting);
                }

                // Every option starts without a mark: the one we are standing on gets it below.
                // Without this the row we visited before keeps its color for a query that no longer
                // matches it.
                SetRowBackground(setting, Theme.BgPanel);
            }

            for (int i = 0; i < sections.Count; i++)
            {
                sections[i].Box.Invalidate();
            }

            // Like a browser search: the first hit we are standing on right away.
            matchIndex = matches.Count != 0 ? 0 : -1;

            // The button is only dimmed while there is nothing to clear: hiding it would move the
            // buttons and the field of the search row around while typing.
            buttonClearSearch.Enabled = searching;
            buttonSearchPrev.Enabled = matches.Count != 0;
            buttonSearchNext.Enabled = matches.Count != 0;

            UpdateSearchInfo();

            if (matchIndex == 0)
            {
                ShowMatch();
            }
        }

        // "Found: 3 / 12" while walking through the hits, "Found: 12" before we jumped somewhere.
        private void UpdateSearchInfo()
        {
            if (matches.Count == 0)
            {
                labelSearchInfo.Text = Query.Length == 0
                    ? Localizator.Get("SETTINGS_ALL") + ": " + VisibleOptions()
                    : Localizator.Get("SETTINGS_NOTHING_FOUND");
                return;
            }

            string position = matchIndex < 0 ? "" : (matchIndex + 1) + " / ";

            labelSearchInfo.Text = Localizator.Get("SETTINGS_FOUND") + ": " + position + matches.Count;
        }

        // Walks through the found options: +1 forward, -1 backward, wrapping around at the edges.
        private void MoveMatch(int step)
        {
            if (matches.Count == 0)
            {
                return;
            }

            if (matchIndex < 0)
            {
                matchIndex = step > 0 ? 0 : matches.Count - 1;
            }
            else
            {
                matchIndex = (matchIndex + step) % matches.Count;
                if (matchIndex < 0)
                {
                    matchIndex += matches.Count;
                }
            }

            ShowMatch();
        }

        // Scrolls to the option we are standing on and paints the others without a highlight.
        private void ShowMatch()
        {
            for (int i = 0; i < matches.Count; i++)
            {
                SetRowBackground(matches[i], i == matchIndex ? MatchBackground : Theme.BgPanel);
            }

            Setting current = matches[matchIndex];

            if (current.Row != null)
            {
                ScrollToShow(current.Row);
            }

            UpdateSearchInfo();
        }

        // Fills the whole row of an option with a color: the row itself and every control that would
        // otherwise paint its own background over the highlight.
        private void SetRowBackground(Setting setting, Color color)
        {
            Control[] parts = new Control[]
            {
                setting.Row, setting.Box, setting.Caption, setting.Hint,
                setting.Track, setting.Number, setting.Main
            };

            foreach (Control part in parts)
            {
                if (part != null && !part.IsDisposed && part.BackColor != color)
                {
                    part.BackColor = color;
                }
            }

            for (int i = 0; i < setting.Radios.Count; i++)
            {
                RadioButton radio = setting.Radios[i];
                if (!radio.IsDisposed && radio.BackColor != color)
                {
                    radio.BackColor = color;
                }
            }
        }

        // The search matches the caption in every language, the keys of the core and the name of the
        // category, so "rangeVobs", the Ukrainian caption and "vobs" all find the same option.
        private void BuildSearchText()
        {
            LangEnum[] langs = new LangEnum[] { LangEnum.UA, LangEnum.EN, LangEnum.DE, LangEnum.PL, LangEnum.CZ };

            foreach (Setting setting in settings)
            {
                // Hidden options and blank lines have nothing to search for.
                if (!IsOption(setting))
                {
                    continue;
                }

                StringBuilder text = new StringBuilder();

                AppendAllLanguages(text, setting.LocKey, langs);

                if (setting.RadioKeys != null)
                {
                    for (int i = 0; i < setting.RadioKeys.Length; i++)
                    {
                        AppendAllLanguages(text, setting.RadioKeys[i], langs);
                    }
                }

                // Only the option itself: its own caption, its radio values and its internal keys.
                // Section and category titles stay out of the search, so that a word from a group
                // header does not light up the whole group.

                text.Append(setting.Key);
                text.Append('|');
                text.Append(setting.SecondaryKey);

                setting.SearchText = text.ToString();
            }
        }

        private static void AppendAllLanguages(StringBuilder builder, string locKey, LangEnum[] langs)
        {
            for (int i = 0; i < langs.Length; i++)
            {
                builder.Append(Localizator.Get(locKey, langs[i]));
                builder.Append('|');
            }
        }

        private void OnSearchKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (Query.Length != 0)
                {
                    ClearSearch();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
                return;
            }

            if (e.KeyCode == Keys.Enter)
            {
                MoveMatch(e.Shift ? -1 : 1);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                MoveMatch(1);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                MoveMatch(-1);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.F3)
            {
                MoveMatch(e.Shift ? -1 : 1);
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        // Background of the option we are currently standing on while walking through the hits.
        private Color MatchBackground
        {
            get
            {
                return Theme.IsDark ? Color.FromArgb(44, 62, 44) : Color.FromArgb(227, 241, 222);
            }
        }

        // The one line search field. An ordinary text box is always exactly as high as its font and
        // clips the bottom of letters with a descender, and it cannot be made a pixel or two higher. This one is
        // a multiline box (only those accept any height), one line high plus a pixel above and below, so
        // the whole line of the font always fits.
        private class SearchTextBox : TextBox
        {
            public SearchTextBox()
            {
                Multiline = true;
                WordWrap = false;
                AutoSize = false;
            }

            // A multiline box would add a new line on Enter; here Enter walks through the search hits.
            protected override void OnKeyPress(KeyPressEventArgs e)
            {
                if (e.KeyChar == '\r' || e.KeyChar == '\n')
                {
                    e.Handled = true;
                    return;
                }

                base.OnKeyPress(e);
            }
        }
    }
}
