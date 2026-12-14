using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Win32;

namespace TimeZoneConverter
{
    public class ZoneItem
    {
        public TimeZoneInfo Zone { get; private set; }
        public string SearchName { get; private set; }   // lets you type "pac" to jump to Pacific
        public ZoneItem(TimeZoneInfo z) { Zone = z; SearchName = TimeParser.StripOffset(z.DisplayName); }
        public override string ToString() { return Zone.DisplayName; }
    }

    public class MainWindow : Window
    {
        readonly Settings settings = Settings.Load();
        TimeZoneInfo myZone;
        ParseResult last;
        bool loading = true;

        ComboBox cmbMine, cmbFallback;
        Button btnDetect, btnPaste, btnCopy, btnTheme;
        TextBox txtInput;
        CheckBox chkTop, chkClip;
        WrapPanel examples;
        Border dayBadge, sourcePanel, notesBar;
        TextBlock themeGlyph, mineGlyph, mineStatus, resultGlyph, resultTime, dayBadgeText, resultDate, resultRelative,
                  errorText, sourceGlyph, sourceTime, sourceZone, sourceAssumed, notesText, copyGlyph, copyText;

        static readonly string[] ExampleInputs =
            { "11am PT", "3:30pm EST tomorrow", "Dec 20 14:00 CET", "9:00 UTC+5:30", "Fri 6pm London", "noon JST" };

        public MainWindow()
        {
            Title = "Time Zone Converter";
            Width = 560; Height = 800; MinWidth = 460; MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UseLayoutRounding = true;

            var res = Application.Current.Resources;
            Theme.Apply(res, settings.DarkMode);
            res.MergedDictionaries.Add((ResourceDictionary)LoadXaml("Theme.xaml"));
            SetResourceReference(BackgroundProperty, "WindowBg");
            SetResourceReference(ForegroundProperty, "TextPrimary");
            SetResourceReference(FontFamilyProperty, "UiFont");
            FontSize = 14;

            var view = (FrameworkElement)LoadXaml("MainView.xaml");
            Content = view;
            BindControls(view);
            WireEvents();

            FillZones();
            ApplyMyZone();
            chkTop.IsChecked = Topmost = settings.AlwaysOnTop;
            chkClip.IsChecked = settings.ReadClipboard;
            UpdateThemeButton();
            loading = false;
            Convert();

            SourceInitialized += (s, e) => Theme.ApplyTitleBar(this, settings.DarkMode);
            Loaded += (s, e) =>
            {
                if (settings.ReadClipboard) TryPrefillFromClipboard();
                txtInput.Focus();
                txtInput.SelectAll();
            };
            SystemEvents.TimeChanged += OnSystemTimeChanged;
            Closed += (s, e) => SystemEvents.TimeChanged -= OnSystemTimeChanged;

            var clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            clock.Tick += (s, e) => Convert();   // keeps "in 2 h 10 min" fresh
            clock.Start();
        }

        static object LoadXaml(string name)
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream("TimeZoneConverter." + name))
                return XamlReader.Load(stream);
        }

        T Find<T>(FrameworkElement root, string name) where T : class
        {
            var el = root.FindName(name) as T;
            if (el == null) throw new InvalidOperationException("Missing element " + name);
            return el;
        }

        void BindControls(FrameworkElement v)
        {
            cmbMine = Find<ComboBox>(v, "CmbMine"); cmbFallback = Find<ComboBox>(v, "CmbFallback");
            btnDetect = Find<Button>(v, "BtnDetect"); btnPaste = Find<Button>(v, "BtnPaste");
            btnCopy = Find<Button>(v, "BtnCopy"); btnTheme = Find<Button>(v, "BtnTheme");
            txtInput = Find<TextBox>(v, "TxtInput");
            chkTop = Find<CheckBox>(v, "ChkTop"); chkClip = Find<CheckBox>(v, "ChkClip");
            examples = Find<WrapPanel>(v, "Examples");
            dayBadge = Find<Border>(v, "DayBadge"); sourcePanel = Find<Border>(v, "SourcePanel"); notesBar = Find<Border>(v, "NotesBar");
            themeGlyph = Find<TextBlock>(v, "ThemeGlyph"); mineGlyph = Find<TextBlock>(v, "MineGlyph");
            mineStatus = Find<TextBlock>(v, "MineStatus"); resultGlyph = Find<TextBlock>(v, "ResultGlyph");
            resultTime = Find<TextBlock>(v, "ResultTime"); dayBadgeText = Find<TextBlock>(v, "DayBadgeText");
            resultDate = Find<TextBlock>(v, "ResultDate"); resultRelative = Find<TextBlock>(v, "ResultRelative");
            errorText = Find<TextBlock>(v, "ErrorText"); sourceGlyph = Find<TextBlock>(v, "SourceGlyph");
            sourceTime = Find<TextBlock>(v, "SourceTime"); sourceZone = Find<TextBlock>(v, "SourceZone");
            sourceAssumed = Find<TextBlock>(v, "SourceAssumed"); notesText = Find<TextBlock>(v, "NotesText");
            copyGlyph = Find<TextBlock>(v, "CopyGlyph"); copyText = Find<TextBlock>(v, "CopyText");
        }

        void WireEvents()
        {
            txtInput.TextChanged += (s, e) => Convert();

            foreach (var ex in ExampleInputs)
            {
                var b = new Button { Content = ex, Style = (Style)FindResource("Chip"), ToolTip = "Try it" };
                string text = ex;
                b.Click += (s, e) => { txtInput.Text = text; txtInput.Focus(); txtInput.CaretIndex = text.Length; };
                examples.Children.Add(b);
            }

            cmbMine.SelectionChanged += (s, e) =>
            {
                if (loading) return;
                var item = cmbMine.SelectedItem as ZoneItem;
                if (item == null) return;
                settings.AutoDetect = false;
                settings.ManualZoneId = item.Zone.Id;
                settings.Save();
                myZone = item.Zone;
                Convert();
            };
            btnDetect.Click += (s, e) =>
            {
                settings.AutoDetect = true;
                settings.ManualZoneId = null;
                settings.Save();
                ApplyMyZone();
            };
            cmbFallback.SelectionChanged += (s, e) =>
            {
                if (loading) return;
                var item = cmbFallback.SelectedItem as ZoneItem;
                if (item == null) return;
                settings.FallbackZoneId = item.Zone.Id;
                settings.Save();
                Convert();
            };
            btnPaste.Click += (s, e) =>
            {
                try { if (Clipboard.ContainsText()) txtInput.Text = Clipboard.GetText().Trim(); } catch (Exception) { }
                txtInput.Focus();
                txtInput.CaretIndex = txtInput.Text.Length;
            };
            btnCopy.Click += (s, e) => CopyResult();
            btnTheme.Click += (s, e) =>
            {
                settings.DarkMode = !settings.DarkMode;
                settings.Save();
                Theme.Apply(Application.Current.Resources, settings.DarkMode);
                Theme.ApplyTitleBar(this, settings.DarkMode);
                UpdateThemeButton();
            };
            chkTop.Checked += (s, e) => SetTopmost(true);
            chkTop.Unchecked += (s, e) => SetTopmost(false);
            chkClip.Checked += (s, e) => { if (!loading) { settings.ReadClipboard = true; settings.Save(); } };
            chkClip.Unchecked += (s, e) => { if (!loading) { settings.ReadClipboard = false; settings.Save(); } };

            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape && !cmbMine.IsDropDownOpen && !cmbFallback.IsDropDownOpen) Close();
                else if (e.Key == Key.C && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
                {
                    CopyResult();
                    e.Handled = true;
                }
            };
        }

        void SetTopmost(bool on)
        {
            Topmost = on;
            if (loading) return;
            settings.AlwaysOnTop = on;
            settings.Save();
        }

        void UpdateThemeButton()
        {
            // Show the icon of the mode you'd switch to.
            themeGlyph.Text = settings.DarkMode ? "" : "";
            btnTheme.ToolTip = settings.DarkMode ? "Switch to light mode" : "Switch to dark mode";
        }

        void OnSystemTimeChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke((Action)(() => { if (settings.AutoDetect) ApplyMyZone(); }));
        }

        // ---------------------------------------------------------------- zones

        void FillZones()
        {
            foreach (var z in TimeZoneInfo.GetSystemTimeZones())
            {
                cmbMine.Items.Add(new ZoneItem(z));
                cmbFallback.Items.Add(new ZoneItem(z));
            }
            var fb = TimeParser.FindZone(settings.FallbackZoneId) ?? TimeZoneInfo.Utc;
            SelectZone(cmbFallback, fb.Id);
        }

        static void SelectZone(ComboBox cmb, string id)
        {
            for (int i = 0; i < cmb.Items.Count; i++)
                if (((ZoneItem)cmb.Items[i]).Zone.Id == id) { cmb.SelectedIndex = i; return; }
        }

        /// <summary>Picks the user's zone: Windows' setting when auto-detecting, else the saved manual choice.</summary>
        void ApplyMyZone()
        {
            bool wasLoading = loading;
            loading = true;
            TimeZoneInfo z = null;
            if (!settings.AutoDetect && settings.ManualZoneId != null) z = TimeParser.FindZone(settings.ManualZoneId);
            if (z == null)
            {
                settings.AutoDetect = true;
                TimeZoneInfo.ClearCachedData();
                z = TimeZoneInfo.Local;
            }
            myZone = z;
            SelectZone(cmbMine, z.Id);
            loading = wasLoading;
            Convert();
        }

        void UpdateMineStatus()
        {
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, myZone);
            string off = TimeParser.FormatOffset(myZone.GetUtcOffset(DateTime.UtcNow));
            mineGlyph.Text = settings.AutoDetect ? "" : "";
            mineGlyph.SetResourceReference(TextBlock.ForegroundProperty, settings.AutoDetect ? "Success" : "TextSecondary");
            mineStatus.Text = (settings.AutoDetect ? "Detected automatically from Windows" : "Set manually")
                              + "  ·  now " + now.ToString("t", CultureInfo.CurrentCulture) + " (" + off + ")";
            btnDetect.IsEnabled = !settings.AutoDetect;
        }

        // ---------------------------------------------------------------- convert

        void Convert()
        {
            if (myZone == null || resultTime == null || loading) return;
            UpdateMineStatus();
            var fb = cmbFallback.SelectedItem as ZoneItem;
            var r = TimeParser.Parse(txtInput.Text, fb != null ? fb.Zone : TimeZoneInfo.Utc, myZone, DateTime.UtcNow);
            last = r;
            var ci = CultureInfo.CurrentCulture;

            if (!r.Success)
            {
                resultTime.Text = "--:--";
                resultTime.SetResourceReference(TextBlock.ForegroundProperty, "TextTertiary");
                resultGlyph.Text = "";
                resultGlyph.SetResourceReference(TextBlock.ForegroundProperty, "TextTertiary");
                resultDate.Text = resultRelative.Text = "";
                resultDate.Visibility = resultRelative.Visibility = Visibility.Collapsed;
                errorText.Text = txtInput.Text.Trim().Length == 0 ? "Type or paste a time above, or pick an example." : r.Error;
                errorText.Visibility = Visibility.Visible;
                dayBadge.Visibility = sourcePanel.Visibility = notesBar.Visibility = Visibility.Collapsed;
                btnCopy.IsEnabled = false;
                return;
            }

            errorText.Visibility = Visibility.Collapsed;
            resultDate.Visibility = resultRelative.Visibility = Visibility.Visible;
            resultTime.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            resultTime.Text = r.TargetLocal.ToString("t", ci);
            SetDayNight(resultGlyph, r.TargetLocal);

            int dayDiff = (r.TargetLocal.Date - r.SourceLocal.Date).Days;
            dayBadge.Visibility = dayDiff == 0 ? Visibility.Collapsed : Visibility.Visible;
            dayBadgeText.Text = dayDiff > 0 ? "+" + dayDiff + " day" : dayDiff + " day";
            dayBadge.ToolTip = dayDiff > 0 ? "The next day compared to the original time" : "The day before the original time";

            resultDate.Text = r.TargetLocal.ToString("dddd, d MMMM yyyy", ci);
            resultRelative.Text = Relative(r.Utc - DateTime.UtcNow) + "  ·  " + TimeParser.FormatOffset(myZone.GetUtcOffset(r.Utc));

            sourcePanel.Visibility = Visibility.Visible;
            SetDayNight(sourceGlyph, r.SourceLocal);
            sourceTime.Text = r.SourceLocal.ToString("t", ci) + "  " + r.SourceLocal.ToString("ddd d MMM yyyy", ci);
            sourceZone.Text = r.SourceLabel + "  ·  " + TimeParser.FormatOffset(r.SourceZone.GetUtcOffset(r.Utc));
            string assumed = "";
            if (!r.ZoneFromText) assumed = "No timezone written: using the one set below.";
            if (!r.DateFromText) assumed += (assumed.Length > 0 ? " " : "") + "No date written: assumed today there.";
            sourceAssumed.Text = assumed;
            sourceAssumed.Visibility = assumed.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

            notesBar.Visibility = r.Notes.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            notesText.Text = string.Join(Environment.NewLine, r.Notes);
            btnCopy.IsEnabled = true;
        }

        static void SetDayNight(TextBlock glyph, DateTime t)
        {
            bool day = t.Hour >= 6 && t.Hour < 18;
            glyph.Text = day ? "" : "";
            glyph.SetResourceReference(TextBlock.ForegroundProperty, day ? "Sun" : "Moon");
            glyph.ToolTip = day ? "Daytime" : "Night-time";
        }

        static string Relative(TimeSpan d)
        {
            bool past = d < TimeSpan.Zero;
            d = d.Duration();
            if (d.TotalMinutes < 1) return "right now";
            string text;
            if (d.TotalDays >= 2) text = (int)Math.Round(d.TotalDays) + " days";
            else if (d.TotalHours >= 1) text = (int)d.TotalHours + " h" + (d.Minutes > 0 ? " " + d.Minutes + " min" : "");
            else text = (int)d.TotalMinutes + " min";
            return past ? text + " ago" : "in " + text;
        }

        void CopyResult()
        {
            if (last == null || !last.Success) return;
            var ci = CultureInfo.CurrentCulture;
            try
            {
                Clipboard.SetText(last.TargetLocal.ToString("ddd d MMM yyyy, ", ci) + last.TargetLocal.ToString("t", ci)
                                  + " " + TimeParser.FormatOffset(myZone.GetUtcOffset(last.Utc)));
            }
            catch (Exception) { return; }
            copyGlyph.Text = "";
            copyText.Text = "Copied";
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
            t.Tick += (s, e) => { copyGlyph.Text = ""; copyText.Text = "Copy result"; t.Stop(); };
            t.Start();
        }

        /// <summary>If the clipboard holds something short that names a time and a timezone, convert it straight away.</summary>
        void TryPrefillFromClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText()) return;
                string c = Clipboard.GetText().Trim();
                if (c.Length == 0 || c.Length > 80 || c.Contains("\n")) return;
                var r = TimeParser.Parse(c, TimeZoneInfo.Utc, myZone, DateTime.UtcNow);
                if (r.Success && r.ZoneFromText) txtInput.Text = c;
            }
            catch (Exception) { }
        }
    }
}
