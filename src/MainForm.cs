using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TimeZoneConverter
{
    class ZoneItem
    {
        public TimeZoneInfo Zone;
        public ZoneItem(TimeZoneInfo z) { Zone = z; }
        public override string ToString() { return Zone.DisplayName; }
    }

    public class MainForm : Form
    {
        readonly Settings settings = Settings.Load();
        TimeZoneInfo myZone;

        ComboBox cmbMine, cmbFallback;
        Button btnDetect, btnCopy, btnPaste;
        Label lblMineStatus, lblResultTime, lblResultDate, lblRelative, lblReadAs, lblNotes, lblError;
        TextBox txtInput;
        CheckBox chkTop;
        Timer clock;
        bool loading = true;

        static readonly Color Accent = Color.FromArgb(0, 103, 192);
        static readonly Color Muted = Color.FromArgb(96, 96, 96);
        static readonly Color Warn = Color.FromArgb(176, 96, 0);

        public MainForm()
        {
            Text = "Time Zone Converter";
            Font = new Font("Segoe UI", 10f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(600, 640);
            ClientSize = new Size(640, 680);
            BackColor = Color.White;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            BuildUi();
            FillZones();
            ApplyMyZone();
            TopMost = chkTop.Checked = settings.AlwaysOnTop;
            loading = false;

            SystemEvents.TimeChanged += (s, e) => BeginInvoke((Action)(() =>
            {
                if (settings.AutoDetect) ApplyMyZone();
            }));
            clock = new Timer { Interval = 30000 };
            clock.Tick += (s, e) => Convert();   // keeps "in 2 h 10 min" fresh
            clock.Start();

            Shown += (s, e) =>
            {
                if (settings.ReadClipboard) TryPrefillFromClipboard();
                txtInput.Focus();
                txtInput.SelectAll();
            };
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.Control && e.Shift && e.KeyCode == Keys.C) { CopyResult(); e.Handled = true; }
            };
        }

        // ---------------------------------------------------------------- UI

        void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(18, 14, 18, 12), AutoScroll = true
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(root);

            // Your timezone
            root.Controls.Add(Caption("YOUR TIMEZONE"));
            var mineRow = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
            mineRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            mineRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            cmbMine = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, MaxDropDownItems = 20 };
            cmbMine.SelectedIndexChanged += (s, e) =>
            {
                if (loading) return;
                var item = cmbMine.SelectedItem as ZoneItem;
                if (item == null) return;
                settings.AutoDetect = false;
                settings.ManualZoneId = item.Zone.Id;
                settings.Save();
                myZone = item.Zone;
                UpdateMineStatus();
                Convert();
            };
            btnDetect = new Button { Text = "Auto-detect", AutoSize = true, Margin = new Padding(8, 2, 0, 2) };
            btnDetect.Click += (s, e) =>
            {
                settings.AutoDetect = true;
                settings.ManualZoneId = null;
                settings.Save();
                ApplyMyZone();
            };
            mineRow.Controls.Add(cmbMine, 0, 0);
            mineRow.Controls.Add(btnDetect, 1, 0);
            root.Controls.Add(mineRow);
            lblMineStatus = new Label { AutoSize = true, ForeColor = Muted, Margin = new Padding(2, 2, 0, 12) };
            root.Controls.Add(lblMineStatus);

            // Input
            root.Controls.Add(Caption("TIME TO CONVERT"));
            var inRow = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = new Padding(0) };
            inRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            inRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            txtInput = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 15f), Margin = new Padding(0, 0, 0, 0) };
            txtInput.TextChanged += (s, e) => Convert();
            btnPaste = new Button { Text = "Paste", AutoSize = true, Margin = new Padding(8, 4, 0, 0) };
            btnPaste.Click += (s, e) =>
            {
                if (Clipboard.ContainsText()) txtInput.Text = Clipboard.GetText().Trim();
                txtInput.Focus();
            };
            inRow.Controls.Add(txtInput, 0, 0);
            inRow.Controls.Add(btnPaste, 1, 0);
            root.Controls.Add(inRow);
            root.Controls.Add(new Label
            {
                AutoSize = true, ForeColor = Muted, Margin = new Padding(2, 4, 0, 16),
                Text = "e.g.  11am PT  ·  3:30pm EST tomorrow  ·  Dec 20 14:00 CET  ·  9:00 UTC+5:30"
            });

            // Result
            root.Controls.Add(Caption("IN YOUR TIME"));
            lblResultTime = new Label { AutoSize = true, Font = new Font("Segoe UI Semibold", 30f), ForeColor = Accent, Margin = new Padding(0, 0, 0, 0) };
            lblResultDate = new Label { AutoSize = true, Font = new Font("Segoe UI", 13f), Margin = new Padding(2, 0, 0, 2) };
            lblRelative = new Label { AutoSize = true, ForeColor = Muted, Margin = new Padding(2, 0, 0, 10) };
            lblReadAs = new Label { AutoSize = true, ForeColor = Muted, Margin = new Padding(2, 0, 0, 6) };
            lblNotes = new Label { AutoSize = true, ForeColor = Warn, Margin = new Padding(2, 0, 0, 6) };
            lblError = new Label { AutoSize = true, ForeColor = Muted, Font = new Font("Segoe UI", 11f), Margin = new Padding(2, 6, 0, 6) };
            foreach (var l in new[] { lblResultTime, lblResultDate, lblRelative, lblReadAs, lblNotes, lblError }) root.Controls.Add(l);
            root.Resize += (s, e) => SetWrapWidth(root);

            // Bottom: fallback zone + actions

            root.Controls.Add(Caption("IF NO TIMEZONE IS WRITTEN, ASSUME"));
            cmbFallback = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Top, MaxDropDownItems = 20, Margin = new Padding(0, 0, 0, 10) };
            cmbFallback.SelectedIndexChanged += (s, e) =>
            {
                if (loading) return;
                var item = cmbFallback.SelectedItem as ZoneItem;
                if (item == null) return;
                settings.FallbackZoneId = item.Zone.Id;
                settings.Save();
                Convert();
            };
            root.Controls.Add(cmbFallback);

            var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0), WrapContents = false };
            btnCopy = new Button { Text = "Copy result", AutoSize = true, Enabled = false };
            btnCopy.Click += (s, e) => CopyResult();
            chkTop = new CheckBox { Text = "Always on top", AutoSize = true, Margin = new Padding(14, 7, 0, 0) };
            chkTop.CheckedChanged += (s, e) =>
            {
                TopMost = chkTop.Checked;
                if (loading) return;
                settings.AlwaysOnTop = chkTop.Checked;
                settings.Save();
            };
            var chkClip = new CheckBox { Text = "Read clipboard on start", AutoSize = true, Checked = settings.ReadClipboard, Margin = new Padding(14, 7, 0, 0) };
            chkClip.CheckedChanged += (s, e) => { settings.ReadClipboard = chkClip.Checked; settings.Save(); };
            actions.Controls.AddRange(new Control[] { btnCopy, chkTop, chkClip });
            root.Controls.Add(actions);

            SetWrapWidth(root);
        }

        static Label Caption(string text)
        {
            return new Label
            {
                Text = text, AutoSize = true, ForeColor = Muted, Margin = new Padding(0, 0, 0, 4),
                Font = new Font("Segoe UI Semibold", 8.5f)
            };
        }

        void SetWrapWidth(Control root)
        {
            int w = Math.Max(200, root.ClientSize.Width - root.Padding.Horizontal - 10);
            foreach (var l in new[] { lblReadAs, lblNotes, lblError, lblRelative, lblResultDate })
                if (l != null) l.MaximumSize = new Size(w, 0);
        }

        // ---------------------------------------------------------------- zones

        void FillZones()
        {
            var zones = TimeZoneInfo.GetSystemTimeZones().Select(z => new ZoneItem(z)).ToArray();
            cmbMine.Items.AddRange(zones);
            cmbFallback.Items.AddRange(zones.Select(z => new ZoneItem(z.Zone)).ToArray());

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
            UpdateMineStatus();
            Convert();
        }

        void UpdateMineStatus()
        {
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, myZone);
            string off = TimeParser.FormatOffset(myZone.GetUtcOffset(DateTime.UtcNow));
            lblMineStatus.Text = (settings.AutoDetect ? "✓ Detected automatically from Windows" : "Set manually (click Auto-detect to follow Windows)")
                                 + "   ·   now " + now.ToString("t", CultureInfo.CurrentCulture) + " (" + off + ")";
            btnDetect.Enabled = !settings.AutoDetect;
        }

        // ---------------------------------------------------------------- convert

        ParseResult last;

        void Convert()
        {
            if (myZone == null || lblResultTime == null) return;
            var fb = cmbFallback.SelectedItem as ZoneItem;
            var r = TimeParser.Parse(txtInput.Text, fb != null ? fb.Zone : TimeZoneInfo.Utc, myZone, DateTime.UtcNow);
            last = r;
            UpdateMineStatus();

            if (!r.Success)
            {
                lblResultTime.Text = "--:--";
                lblResultTime.ForeColor = Color.Silver;
                lblResultDate.Text = lblRelative.Text = lblReadAs.Text = lblNotes.Text = "";
                lblError.Text = txtInput.Text.Trim().Length == 0 ? "Type or paste a time above." : r.Error;
                btnCopy.Enabled = false;
                return;
            }

            var ci = CultureInfo.CurrentCulture;
            lblError.Text = "";
            lblResultTime.ForeColor = Accent;
            lblResultTime.Text = r.TargetLocal.ToString("t", ci);

            int dayDiff = (r.TargetLocal.Date - r.SourceLocal.Date).Days;
            string dayNote = dayDiff == 1 ? "   (next day)" : dayDiff == -1 ? "   (previous day)" : "";
            lblResultDate.Text = r.TargetLocal.ToString("dddd, d MMMM yyyy", ci) + dayNote;

            lblRelative.Text = Relative(r.Utc - DateTime.UtcNow) + "   ·   " + TimeParser.FormatOffset(myZone.GetUtcOffset(r.Utc));

            lblReadAs.Text = "Read as: " + r.SourceLocal.ToString("ddd d MMM yyyy, ", ci) + r.SourceLocal.ToString("t", ci)
                             + "  " + r.SourceLabel + " (" + TimeParser.FormatOffset(r.SourceZone.GetUtcOffset(r.Utc)) + ")"
                             + (r.ZoneFromText ? "" : "  ← no timezone written, using the one below")
                             + (r.DateFromText ? "" : "  ← no date written, assumed today there");

            lblNotes.Text = string.Join(Environment.NewLine, r.Notes.Select(n => "⚠ " + n));
            btnCopy.Enabled = true;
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
            Clipboard.SetText(last.TargetLocal.ToString("ddd d MMM yyyy, ", ci) + last.TargetLocal.ToString("t", ci)
                              + " " + TimeParser.FormatOffset(myZone.GetUtcOffset(last.Utc)));
            btnCopy.Text = "Copied ✓";
            var t = new Timer { Interval = 1200 };
            t.Tick += (s, e) => { btnCopy.Text = "Copy result"; t.Dispose(); };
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
