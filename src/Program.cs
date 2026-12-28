Warning: truncated output (original token count: 8407)
Total output lines: 515

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace DcsMissionGenerator
{
    internal sealed class MissionRecord
    {
        public string Name;
        public string Campaign;
        public string Map;
        public string Path;
        public long Bytes;
        public string Description;
        public int Groups;
        public int Units;
        public bool HasDictionary;
        public string Error;
        public string Key { get { return Campaign + "|" + Name; } }
    }

    internal sealed class AssetRecord
    {
        public string Pack;
        public string Id;
        public string Display;
        public string Category;
        public string Status;
    }

    public static class MissionFileOperations
    {
        public static string ExportCopy(string sourcePath, string destinationFolder)
        {
            string destination = Path.Combine(destinationFolder, Path.GetFileName(sourcePath));
            if (File.Exists(destination))
            {
                string stem = Path.GetFileNameWithoutExtension(destination);
                string extension = Path.GetExtension(destination);
                int index = 2;
                while (File.Exists(Path.Combine(destinationFolder, stem + " (export " + index + ")" + extension))) index++;
                destination = Path.Combine(destinationFolder, stem + " (export " + index + ")" + extension);
            }
            File.Copy(sourcePath, destination, false);
            return destination;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly Color bg = Color.FromArgb(18, 23, 25);
        private readonly Color panel = Color.FromArgb(27, 34, 35);
        private readonly Color panel2 = Color.FromArgb(34, 42, 42);
        private readonly Color text = Color.FromArgb(224, 230, 224);
        private readonly Color muted = Color.FromArgb(145, 158, 150);
        private readonly Color green = Color.FromArgb(153, 184, 118);
        private readonly List<MissionRecord> missions = new List<MissionRecord>();
        private readonly List<AssetRecord> assets = new List<AssetRecord>();
        private string rootPath;
        private string lastExportPath;
        private TabControl tabs;
        private DataGridView missionGrid;
        private DataGridView assetGrid;
        private ComboBox mapFilter;
        private ComboBox campaignFilter;
        private TextBox searchBox;
        private Label detailName;
        private Label detailCampaign;
        private Label detailMap;
        private Label detailStats;
        private TextBox briefing;
        private Label statusLabel;
        private Button validateButton;
        private Button exportButton;

        public MainForm()
        {
            Text = "DCS MISSION GENERATOR  |  OPERATIONS LIBRARY";
            MinimumSize = new Size(1100, 700);
            Size = new Size(1460, 900);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = bg;
            ForeColor = text;
            Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            Icon = SystemIcons.Application;
            rootPath = LoadRoot();
            lastExportPath = GuessExportPath();
            BuildShell();
            RefreshLibrary();
            RefreshAssets();
        }

        private string LoadRoot()
        {
            string cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DCS Mission Generator", "library.path");
            try { if (File.Exists(cfg)) { string v = File.ReadAllText(cfg).Trim(); if (Directory.Exists(v)) return v; } } catch { }
            DirectoryInfo current = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (current != null)
            {
                if (Directory.Exists(Path.Combine(current.FullName, "Campaign and Single Player Missions"))) return current.FullName;
                current = current.Parent;
            }
            return AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        }

        private void SaveRoot()
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DCS Mission Generator");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, "library.path"), rootPath, Encoding.UTF8);
            }
            catch { }
        }

        private string GuessExportPath()
        {
            string saved = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games");
            if (!Directory.Exists(saved)) return saved;
            try
            {
                string dcs = Directory.GetDirectories(saved).FirstOrDefault(x => Path.GetFileName(x).StartsWith("DCS", StringComparison.OrdinalIgnoreCase));
                if (dcs != null) return Path.Combine(dcs, "Missions");
            }
            catch { }
            return saved;
        }

        private void BuildShell()
        {
            var root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = bg;
            root.RowCount = 3;
            root.ColumnCount = 1;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            Controls.Add(root);

            var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(23, 29, 30), Padding = new Padding(22, 12, 18, 10) };
            var title = new Label { Text = "MISSION GENERATOR", Font = new Font("Segoe UI Semibold", 17F), ForeColor = text, AutoSize = true, Location = new Point(20, 12) };
            var subtitle = new Label { Text = "DCS WORLD  /  TEMPLATE LIBRARY  /  ARCHIVE VALIDATION", Font = new Font("Segoe UI", 8F), ForeColor = green, AutoSize = true, Location = new Point(22, 47) };
            header.Controls.Add(title); header.Controls.Add(subtitle);
            var rootBtn = MakeButton("SET LIBRARY FOLDER", false);
            rootBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right; rootBtn.Size = new Size(160, 34); rootBtn.Location = new Point(Width - 220, 22);
            rootBtn.Click += delegate { ChooseRoot(); };
            header.Controls.Add(rootBtn);
            header.Resize += delegate { rootBtn.Location = new Point(header.ClientSize.Width - rootBtn.Width - 20, 23); };
            root.Controls.Add(header, 0, 0);

            tabs = new TabControl { Dock = DockStyle.Fill, Appearance = TabAppearance.Normal, Padding = new Point(18, 7), Font = new Font("Segoe UI Semibold", 9F) };
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed; tabs.ItemSize = new Size(155, 34); tabs.SizeMode = TabSizeMode.Fixed;
            tabs.DrawItem += DrawTab;
            var libraryPage = new TabPage("MISSION LIBRARY") { BackColor = bg };
            var assetsPage = new TabPage("ASSET CATALOGUE") { BackColor = bg };
            var systemPage = new TabPage("SYSTEM STATUS") { BackColor = bg };
            tabs.TabPages.Add(libraryPage); tabs.TabPages.Add(assetsPage); tabs.TabPages.Add(systemPage);
            BuildLibraryPage(libraryPage); BuildAssetsPage(assetsPage); BuildSystemPage(systemPage);
            root.Controls.Add(tabs, 0, 1);

            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(23, 29, 30), Padding = new Padding(14, 6, 14, 5) };
            statusLabel = new Label { Dock = DockStyle.Fill, ForeColor = muted, TextAlign = ContentAlignment.MiddleLeft, Text = "READY  •  source missions remain unchanged" };
            footer.Controls.Add(statusLabel); root.Controls.Add(footer, 0, 2);
        }

        private void DrawTab(object sender, DrawItemEventArgs e)
        {
            bool selected = e.Index == tabs.SelectedIndex;
            using (var b = new SolidBrush(selected ? Color.FromArgb(44, 57, 49) : Color.FromArgb(27, 34, 35))) e.Graphics.FillRectangle(b, e.Bounds);
            using (var p = new Pen(selected ? green : Color.FromArgb(51, 62, 61), selected ? 2 : 1)) e.Graphics.DrawRectangle(p, e.Bounds);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds, selected ? green : muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void BuildLibraryPage(TabPage page)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = bg, Padding = new Padding(14), ColumnCount = 2, RowCount = 1 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 63));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 37));
            page.Controls.Add(layout);

            var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = bg };
            left.RowStyles.Add(new RowStyle(SizeType.Absolute, 78)); left.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); left.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            var filters = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = panel, Padding = new Padding(10, 12, 8, 8), WrapContents = false };
            mapFilter = MakeCombo(135); mapFilter.Items.AddRange(new object[] { "All theatres", "Caucasus", "Syria", "Marianas" }); mapFilter.SelectedIndex = 0;
            campaignFilter = MakeCombo(205); campaignFilter.Items.Add("All campaigns"); campaignFilter.SelectedIndex = 0;
            searchBox = new TextBox { Width = 220, Height = 30, BackColor = panel2, ForeColor = text, BorderStyle = BorderStyle.FixedSingle, Font = Font };
            searchBox.Text = "Search missions"; searchBox.ForeColor = muted;
            searchBox.GotFocus += delegate { if (searchBox.Text == "Search missions") { searchBox.Text = ""; searchBox.ForeColor = text; } };
            searchBox.LostFocus += delegate { if (String.IsNullOrWhiteSpace(searchBox.Text)) { searchBox.Text = "Search missions"; searchBox.ForeColor = muted; } };
            filters.Controls.Add(mapFilter); filters.Controls.Add(campaignFilter); filters.Controls.Add(searchBox);
            mapFilter.SelectedIndexChanged += delegate { ApplyFilters(); }; campaignFilter.SelectedIndexChanged += delegate { ApplyFilters(); }; searchBox.TextChanged += delegate { ApplyFilters(); };
            left.Controls.Add(filters, 0, 0);
            missionGrid = MakeGrid();
            missionGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Mission", HeaderText = "MISSION", FillWeight = 40 });
            missionGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Campaign", HeaderText = "CAMPAIGN", FillWeight = 28 });
            missionGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Map", HeaderText = "THEATRE", FillWeight = 16 });
            missionGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "State", HeaderText = "PACKAGE", FillWeight = 16 });
            missionGrid.SelectionChanged += delegate { ShowSelected(); };
            left.Controls.Add(missionGrid, 0, 1);
            var countBar = new Label { Dock = DockStyle.Fill, ForeColor = muted, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(4, 0, 0, 0), Text = "LIBRARY INDEX" };
            left.Controls.Add(countBar, 0, 2);
            layout.Controls.Add(left, 0, 0);

            var right = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = panel, Padding = new Padding(18), ColumnCount = 1, RowCount = 8 };
            right.RowStyles.Add(new RowStyle(SizeType.Absolute, 24)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 27)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 27)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40)); right.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 52)); right.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            right.Controls.Add(MakeLabel("SELECTED MISSION", green, 8F, true), 0, 0);
            detailName = MakeLabel("Select a mission", text, 16F, true); detailName.AutoEllipsis = true; right.Controls.Add(detailName, 0, 1);
            detailCampaign = MakeLabel("Campaign  —", muted, 9F, false); right.Controls.Add(detailCampaign, 0, 2);
            detailMap = MakeLabel("Theatre  —", muted, 9F, false); right.Controls.Add(detailMap, 0, 3);
            detailStats = MakeLabel("Archive not inspected", muted, 9F, false); right.Controls.Add(detailStats, 0, 4);
            briefing = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, BackColor = panel, ForeColor = text, Font = new Font("Segoe UI", 9F), Text = "Briefing and archive findings will appear here.\r\n\r\nMission archive packages are preserved as supplied. This build does not rewrite DCS mission data." };
            right.Controls.Add(briefing, 0, 5);
            var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = panel };
            validateButton = MakeButton("VALIDATE ARCHIVE", false); validateButton.Width = 145; validateButton.Click += delegate { ValidateSelected(); };
            exportButton = MakeButton("EXPORT MISSION", true); exportButton.Width = 135; exportButton.Click += delegate { ExportSelected(); };
            actions.Controls.Add(validateButton); actions.Controls.Add(exportButton); right.Controls.Add(actions, 0, 6);
            right.Controls.Add(MakeLabel("DCS PLAY TEST STATUS: NOT VERIFIED", Color.FromArgb(205, 173, 107), 8F, true), 0, 7);
            layout.Controls.Add(right, 1, 0);
        }

        private void BuildAssetsPage(TabPage page)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), RowCount = 2, ColumnCount = 1, BackColor = bg };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66)); layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); page.Controls.Add(layout);
            var info = new Label { Dock = DockStyle.Fill, ForeColor = muted, BackColor = panel, Padding = new Padding(14), Text = "STATIC LUA CATALOGUE  •  Candidate IDs are read from mod scripts. DCS recognition, dependencies, and country availability require simulator validation." };
            layout.Controls.Add(info, 0, 0);
            assetGrid = MakeGrid();
            assetGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Pack", HeaderText = "PACK", FillWeight = 25 });
            assetGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Category", HeaderText = "CATEGORY", FillWeight = 13 });
            assetGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", HeaderText = "DCS ID", FillWeight = 25 });
            assetGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Display", HeaderText = "DISPLAY NAME", FillWeight = 27 });
            assetGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status", HeaderText = "STATUS", FillWeight = 10 });
            layout.Controls.Add(assetGrid, 0, 1);
        }

        private void BuildSystemPage(TabPage page)
        {
            var panelHost = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(22), BackColor = bg };
            AddStatusBlock(panelHost, "M…407 tokens truncated…    var grid = new DataGridView { Dock = DockStyle.Fill, BackgroundColor = panel, BorderStyle = BorderStyle.None, AllowUserToAddRows = false, AllowUserToDeleteRows = false, ReadOnly = true, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, EnableHeadersVisualStyles = false, GridColor = Color.FromArgb(50, 61, 59), Font = new Font("Segoe UI", 9F), ColumnHeadersHeight = 38, RowTemplate = { Height = 34 } };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(34, 42, 42); grid.ColumnHeadersDefaultCellStyle.ForeColor = green; grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 8F);
            grid.DefaultCellStyle.BackColor = panel; grid.DefaultCellStyle.ForeColor = text; grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(56, 73, 60); grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(30, 37, 38);
            return grid;
        }

        private ComboBox MakeCombo(int width)
        {
            return new ComboBox { Width = width, Height = 31, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = panel2, ForeColor = text, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F) };
        }

        private Label MakeLabel(string value, Color color, float size, bool bold)
        {
            return new Label { Text = value, ForeColor = color, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        }

        private Button MakeButton(string value, bool primary)
        {
            var b = new Button { Text = value, FlatStyle = FlatStyle.Flat, BackColor = primary ? Color.FromArgb(73, 94, 67) : Color.FromArgb(43, 53, 51), ForeColor = primary ? Color.White : text, Font = new Font("Segoe UI Semibold", 8.2F), Height = 36, Width = 145, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 9, 0) };
            b.FlatAppearance.BorderColor = primary ? green : Color.FromArgb(75, 88, 81); b.FlatAppearance.BorderSize = 1;
            return b;
        }

        private void ChooseRoot()
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Choose the Mission Gen project folder containing Campaign and Single Player Missions and Mods.";
                d.SelectedPath = rootPath;
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    rootPath = d.SelectedPath; SaveRoot(); RefreshLibrary(); RefreshAssets();
                }
            }
        }

        private void RefreshLibrary()
        {
            missions.Clear();
            string[] roots = { Path.Combine(rootPath, "Campaign and Single Player Missions"), Path.Combine(rootPath, "Generated Mission Template [.Miz]") };
            foreach (string dir in roots)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string file in Directory.GetFiles(dir, "*.miz", SearchOption.AllDirectories))
                {
                    var rec = new MissionRecord(); rec.Path = file; rec.Bytes = new FileInfo(file).Length; rec.Name = Path.GetFileNameWithoutExtension(file);
                    string relative = file.Substring(dir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    string[] parts = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    rec.Campaign = parts.Length > 1 ? parts[0] : (dir.EndsWith(".Miz", StringComparison.OrdinalIgnoreCase) ? "Generated examples" : "Single missions");
                    if (rec.Campaign == "Mission files" && parts.Length > 2) rec.Campaign = parts[0];
                    ReadMission(rec);
                    missions.Add(rec);
                }
            }
            missions.Sort(delegate(MissionRecord a, MissionRecord b) { int c = String.Compare(a.Campaign, b.Campaign, StringComparison.OrdinalIgnoreCase); return c != 0 ? c : String.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            campaignFilter.Items.Clear(); campaignFilter.Items.Add("All campaigns");
            foreach (string c in missions.Select(x => x.Campaign).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x)) campaignFilter.Items.Add(c);
            campaignFilter.SelectedIndex = 0;
            ApplyFilters();
            statusLabel.Text = "INDEXED  •  " + missions.Count + " mission archives  •  " + missions.Count(x => x.Map == "Caucasus") + " Caucasus  •  " + missions.Count(x => x.Map == "Syria") + " Syria  •  DCS play status unverified";
        }

        private void ReadMission(MissionRecord rec)
        {
            try
            {
                using (var z = ZipFile.OpenRead(rec.Path))
                {
                    ZipArchiveEntry m = z.GetEntry("mission");
                    if (m == null) { rec.Error = "Missing mission entry"; return; }
                    string data;
                    using (var sr = new StreamReader(m.Open(), Encoding.UTF8, true)) data = sr.ReadToEnd();
                    Match theater = Regex.Match(data, "\\[\\\"theatre\\\"\\]\\s*=\\s*\\\"([^\\\"]+)\\\"", RegexOptions.IgnoreCase);
                    rec.Map = theater.Success ? theater.Groups[1].Value : "Unknown";
                    rec.Groups = Regex.Matches(data, "\\[\\\"groupId\\\"\\]\\s*=", RegexOptions.IgnoreCase).Count;
                    rec.Units = Regex.Matches(data, "\\[\\\"unitId\\\"\\]\\s*=", RegexOptions.IgnoreCase).Count;
                    Match d = Regex.Match(data, "\\[\\\"descriptionText\\\"\\]\\s*=\\s*\\\"([^\\\"]*)\\\"");
                    if (d.Success)
                    {
                        string description = d.Groups[1].Value;
                        ZipArchiveEntry dict = z.GetEntry("l10n/DEFAULT/dictionary");
                        if (dict != null)
                        {
                            rec.HasDictionary = true;
                            string dictText; using (var sr = new StreamReader(dict.Open(), Encoding.UTF8, true)) dictText = sr.ReadToEnd();
                            Match value = Regex.Match(dictText, "\\[\\\"" + Regex.Escape(description) + "\\\"\\]\\s*=\\s*\\\"((?:\\\\.|[^\\\"])*)\\\"", RegexOptions.Singleline);
                            if (value.Success) description = LuaUnescape(value.Groups[1].Value);
                        }
                        rec.Description = description.StartsWith("DictKey_", StringComparison.Ordinal) ? "Briefing text is referenced by the mission dictionary; preview is not available in this build." : LuaUnescape(description);
                    }
                    else rec.Description = "No descriptionText field was found in the mission entry.";
                    if (rec.Map == "Unknown") rec.Error = "Mission entry found; theatre could not be read";
                }
            }
            catch (Exception ex) { rec.Error = ex.Message; }
        }

        private string LuaUnescape(string s)
        {
            return s.Replace("\\r", "\r").Replace("\\n", "\r\n").Replace("\\t", "\t").Replace("\\\"", "\"").Replace("\\\\", "\\");
        }

        private void ApplyFilters()
        {
            if (missionGrid == null) return;
            missionGrid.Rows.Clear();
            string map = mapFilter == null || mapFilter.SelectedItem == null ? "All theatres" : mapFilter.SelectedItem.ToString();
            string camp = campaignFilter == null || campaignFilter.SelectedItem == null ? "All campaigns" : campaignFilter.SelectedItem.ToString();
            string term = searchBox == null || searchBox.Text == "Search missions" ? "" : searchBox.Text.Trim();
            foreach (MissionRecord m in missions)
            {
                if (map != "All theatres" && !String.Equals(map, m.Map, StringComparison.OrdinalIgnoreCase)) continue;
                if (camp != "All campaigns" && !String.Equals(camp, m.Campaign, StringComparison.OrdinalIgnoreCase)) continue;
                if (term.Length > 0 && (m.Name + " " + m.Campaign + " " + m.Map).IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0) continue;
                int row = missionGrid.Rows.Add(m.Name, m.Campaign, m.Map, String.IsNullOrEmpty(m.Error) ? "INDEXED" : "CHECK");
                missionGrid.Rows[row].Tag = m;
                if (!String.IsNullOrEmpty(m.Error)) missionGrid.Rows[row].Cells[3].Style.ForeColor = Color.FromArgb(210, 165, 102);
            }
            if (missionGrid.Rows.Count > 0) { missionGrid.ClearSelection(); missionGrid.Rows[0].Selected = true; ShowSelected(); }
            else { detailName.Text = "No matching mission"; briefing.Text = "Change the theatre or campaign filters, or choose another library folder."; }
        }

        private MissionRecord SelectedMission()
        {
            if (missionGrid == null || missionGrid.SelectedRows.Count == 0) return null;
            return missionGrid.SelectedRows[0].Tag as MissionRecord;
        }

        private void ShowSelected()
        {
            MissionRecord m = SelectedMission(); if (m == null) return;
            detailName.Text = m.Name; detailCampaign.Text = "Campaign  /  " + m.Campaign; detailMap.Text = "Theatre  /  " + m.Map;
            detailStats.Text = String.Format("{0:N0} KB   •   {1} group IDs   •   {2} unit IDs", m.Bytes / 1024, m.Groups, m.Units);
            string state = String.IsNullOrEmpty(m.Error) ? "Archive contains a readable mission entry. This is a structural presence check, not a DCS compatibility result." : "Archive check: " + m.Error;
            briefing.Text = (String.IsNullOrWhiteSpace(m.Description) ? "No readable mission briefing text was found." : m.Description) + "\r\n\r\nSOURCE\r\n" + m.Path + "\r\n\r\nPACKAGE STATUS\r\n" + state + "\r\n\r\nExport preserves the source archive byte for byte. Weather, assets, and mission logic are not edited.";
            validateButton.Enabled = true; exportButton.Enabled = File.Exists(m.Path);
        }

        private void ValidateSelected()
        {
            MissionRecord m = SelectedMission(); if (m == null) return;
            try
            {
                using (var z = ZipFile.OpenRead(m.Path))
                {
                    ZipArchiveEntry e = z.GetEntry("mission");
                    if (e == null) throw new InvalidDataException("The archive has no root mission entry.");
                    string data; using (var sr = new StreamReader(e.Open(), Encoding.UTF8, true)) data = sr.ReadToEnd();
                    Match t = Regex.Match(data, "\\[\\\"theatre\\\"\\]\\s*=\\s*\\\"([^\\\"]+)\\\"", RegexOptions.IgnoreCase);
                    if (!t.Success) throw new InvalidDataException("The mission entry does not expose a readable theatre field.");
                    statusLabel.Text = "ARCHIVE CHECK PASSED  •  mission entry readable  •  theatre " + t.Groups[1].Value + "  •  DCS load/play remains unverified";
                    MessageBox.Show(this, "The ZIP archive opened and the root mission entry and theatre field were readable.\r\n\r\nThis check does not validate Lua syntax, mod dependencies, DCS loading, or gameplay.", "Archive check", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                statusLabel.Text = "ARCHIVE CHECK FAILED  •  " + ex.Message;
                MessageBox.Show(this, ex.Message, "Archive check failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportSelected()
        {
            MissionRecord m = SelectedMission(); if (m == null) return;
            using (var d = new FolderBrowserDialog())
            {
                d.Description = "Choose a DCS Missions folder. Export writes a new copy and will not overwrite an existing file.";
                d.SelectedPath = Directory.Exists(lastExportPath) ? lastExportPath : rootPath;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string dest = MissionFileOperations.ExportCopy(m.Path, d.SelectedPath); lastExportPath = d.SelectedPath;
                    statusLabel.Text = "EXPORTED SOURCE COPY  •  " + dest + "  •  no mission edits applied";
                    MessageBox.Show(this, "Mission archive copied without modification:\r\n" + dest + "\r\n\r\nOpen it in DCS to perform simulator validation.", "Mission exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }

        private void RefreshAssets()
        {
            if (assetGrid == null) return;
            assets.Clear(); string modRoot = Path.Combine(rootPath, "Mods", "tech");
            if (Directory.Exists(modRoot))
            {
                foreach (string file in Directory.GetFiles(modRoot, "*.lua", SearchOption.AllDirectories))
                {
                    try
                    {
                        string src = File.ReadAllText(file);
                        MatchCollection ids = Regex.Matches(src, "GT\\.Name\\s*=\\s*[\\\"']([^\\\"']+)[\\\"']");
                        foreach (Match id in ids)
                        {
                            string display = ""; Match dm = Regex.Match(src, "GT\\.DisplayName\\s*=\\s*[\\\"']([^\\\"']+)[\\\"']"); if (dm.Success) display = dm.Groups[1].Value;
                            string pack = new DirectoryInfo(Path.GetDirectoryName(file)).Name;
                            string category = InferCategory(file);
                            assets.Add(new AssetRecord { Pack = PackName(file, modRoot), Id = id.Groups[1].Value, Display = display, Category = category, Status = "UNVERIFIED" });
                        }
                    }
                    catch { }
                }
            }
            string aircraft = Path.Combine(rootPath, "Mods", "aircraft");
            if (Directory.Exists(aircraft))
            {
                foreach (string file in Directory.GetFiles(aircraft, "entry.lua", SearchOption.AllDirectories))
                {
                    try
                    {
                        string src = File.ReadAllText(file); MatchCollection matches = Regex.Matches(src, "(?im)^\\s*name\\s*=\\s*[\\\"']([^\\\"']+)[\\\"']");
                        foreach (Match a in matches) assets.Add(new AssetRecord { Pack = PackName(file, aircraft), Id = a.Groups[1].Value, Display = a.Groups[1].Value, Category = "Aircraft", Status = "UNVERIFIED" });
                    }
                    catch { }
                }
            }
            foreach (AssetRecord a in assets.OrderBy(x => x.Pack).ThenBy(x => x.Category).ThenBy(x => x.Id)) assetGrid.Rows.Add(a.Pack, a.Category, a.Id, a.Display, a.Status);
        }

        private string PackName(string file, string baseDir)
        {
            string rel = file.Substring(baseDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            int i = rel.IndexOf(Path.DirectorySeparatorChar); return i < 0 ? "(root)" : rel.Substring(0, i);
        }

        private string InferCategory(string file)
        {
            string s = file.ToLowerInvariant();
            if (s.Contains("infantry")) return "Infantry";
            if (s.Contains("navy") || s.Contains("ship")) return "Naval";
            if (s.Contains("aircraft")) return "Aircraft";
            if (s.Contains("cargo")) return "Cargo";
            if (s.Contains("vehicle")) return "Ground";
            if (s.Contains("fortification") || s.Contains("asset")) return "Static/other";
            return "Other";
        }
    }
}

