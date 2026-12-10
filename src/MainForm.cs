using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LeanWin
{
    public sealed class MainForm : Form
    {
        private TabControl _tabs;
        private SplitContainer _split;
        private TreeView _tree;
        private TextBox _search;
        private Label _detailTitle;
        private Label _detailMeta;
        private Label _detailDesc;
        private RichTextBox _detailChanges;
        private Label _detailRevert;
        private Button _applyBtn;

        private Label _procValue;
        private Label _procHint;
        private Label _memValue;
        private Label _memHint;
        private Label _winValue;
        private Label _winHint;
        private Label _headerBuild;
        private ProgressBar _procBar;
        private ProgressBar _memBar;
        private Label _procTargetHint;
        private Label _memTargetHint;
        private ListView _topList;

        private ListView _startupList;
        private ListView _backupList;
        private Button _revertBtn;
        private RichTextBox _logBox;
        private Label _statusLabel;
        private ProgressBar _progress;

        private readonly HashSet<string> _checked =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _buildingTree;
        private bool _busy;
        private bool _seeded;
        private SystemSnapshot _snapshot;
        private List<BackupFile> _backups = new List<BackupFile>();

        public MainForm()
        {
            Text = "LeanWin  -  Windows 10/11 debloater";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1180, 780);
            MinimumSize = new Size(1060, 700);
            BackColor = UiTheme.Bg;
            Font = UiTheme.Font(9.5f);

            BuildUi();

            Logger.Line += OnLogLine;
            Load += MainFormLoad;
            FormClosed += delegate { Logger.Line -= OnLogLine; };
        }

        // ------------------------------------------------------------------- UI

        private void BuildUi()
        {
            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.Font = UiTheme.Font(9.5f);
            _tabs.Padding = new Point(14, 6);
            _tabs.SelectedIndexChanged += TabsSelectedIndexChanged;
            Controls.Add(_tabs);

            _tabs.TabPages.Add(BuildDashboardTab());
            _tabs.TabPages.Add(BuildTweaksTab());
            _tabs.TabPages.Add(BuildStartupTab());
            _tabs.TabPages.Add(BuildBackupsTab());
            _tabs.TabPages.Add(BuildLogTab());

            Panel status = new Panel();
            status.Dock = DockStyle.Bottom;
            status.Height = 44;
            status.BackColor = Color.White;
            status.Padding = new Padding(18, 0, 18, 0);
            Controls.Add(status);

            _statusLabel = new Label();
            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.ForeColor = UiTheme.Muted;
            _statusLabel.Font = UiTheme.Font(9f);
            _statusLabel.Text = "Starting...";
            status.Controls.Add(_statusLabel);

            Panel progressHost = new Panel();
            progressHost.Dock = DockStyle.Right;
            progressHost.Width = 300;
            progressHost.Padding = new Padding(0, 15, 0, 15);
            status.Controls.Add(progressHost);

            _progress = new ProgressBar();
            _progress.Dock = DockStyle.Fill;
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Maximum = 100;
            progressHost.Controls.Add(_progress);

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 92;
            header.BackColor = UiTheme.Navy;
            Controls.Add(header);

            Label mark = new Label();
            mark.Text = "LeanWin";
            mark.AutoSize = true;
            mark.Font = UiTheme.Font(22f, FontStyle.Bold);
            mark.ForeColor = Color.White;
            mark.Location = new Point(26, 14);
            header.Controls.Add(mark);

            Label tagline = new Label();
            tagline.Text = "Safe, reversible Windows 10 / 11 debloater";
            tagline.AutoSize = true;
            tagline.ForeColor = Color.FromArgb(166, 184, 216);
            tagline.Font = UiTheme.Font(10f);
            tagline.Location = new Point(30, 58);
            header.Controls.Add(tagline);

            FlowLayoutPanel chips = new FlowLayoutPanel();
            chips.Dock = DockStyle.Right;
            chips.Width = 460;
            chips.FlowDirection = FlowDirection.RightToLeft;
            chips.WrapContents = false;
            chips.Padding = new Padding(0, 26, 22, 0);
            chips.BackColor = Color.Transparent;
            header.Controls.Add(chips);

            _headerBuild = Chip("WINDOWS");
            chips.Controls.Add(_headerBuild);
            chips.Controls.Add(Chip("ADMINISTRATOR"));
        }

        private static Label Chip(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Padding = new Padding(10, 6, 10, 6);
            l.Margin = new Padding(6, 0, 0, 0);
            l.BackColor = UiTheme.NavyLight;
            l.ForeColor = Color.FromArgb(196, 210, 236);
            l.Font = UiTheme.Font(8f, FontStyle.Bold);
            return l;
        }

        private TabPage BuildDashboardTab()
        {
            TabPage page = new TabPage("Dashboard");
            page.BackColor = UiTheme.Bg;
            page.Padding = new Padding(18);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 4;
            root.Margin = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 162f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60f));
            page.Controls.Add(root);

            TableLayoutPanel cards = new TableLayoutPanel();
            cards.Dock = DockStyle.Fill;
            cards.ColumnCount = 3;
            cards.RowCount = 1;
            cards.Margin = new Padding(0);
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.34f));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            cards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            cards.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(cards, 0, 0);

            Panel procCard = BuildCard("PROCESSES", out _procValue, out _procHint, UiTheme.Accent, 24f);
            Panel memCard = BuildCard("MEMORY IN USE", out _memValue, out _memHint, UiTheme.Green, 24f);
            Panel winCard = BuildCard("WINDOWS", out _winValue, out _winHint, UiTheme.Amber, 14f);
            procCard.Margin = new Padding(0, 0, 12, 0);
            memCard.Margin = new Padding(0, 0, 12, 0);
            winCard.Margin = new Padding(0);
            cards.Controls.Add(procCard, 0, 0);
            cards.Controls.Add(memCard, 1, 0);
            cards.Controls.Add(winCard, 2, 0);

            GroupBox targets = new GroupBox();
            targets.Text = "Targets  (goals, not guarantees)";
            targets.Dock = DockStyle.Fill;
            targets.BackColor = UiTheme.Card;
            targets.ForeColor = UiTheme.Text;
            targets.Font = UiTheme.Font(9f, FontStyle.Bold);
            targets.Margin = new Padding(0, 12, 0, 0);
            targets.Padding = new Padding(10, 6, 10, 8);
            root.Controls.Add(targets, 0, 1);

            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 3;
            grid.RowCount = 3;
            grid.Padding = new Padding(6, 4, 6, 2);
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 16f));
            targets.Controls.Add(grid);

            Label procLabel = new Label();
            procLabel.Text = "Processes";
            procLabel.Dock = DockStyle.Fill;
            procLabel.TextAlign = ContentAlignment.MiddleLeft;
            procLabel.Font = UiTheme.Font(9.5f, FontStyle.Bold);
            grid.Controls.Add(procLabel, 0, 0);

            Panel procBarHost = new Panel();
            procBarHost.Dock = DockStyle.Fill;
            procBarHost.Padding = new Padding(0, 16, 16, 16);
            grid.Controls.Add(procBarHost, 1, 0);

            _procBar = new ProgressBar();
            _procBar.Dock = DockStyle.Fill;
            _procBar.Maximum = 300;
            procBarHost.Controls.Add(_procBar);

            _procTargetHint = new Label();
            _procTargetHint.Text = "--";
            _procTargetHint.Dock = DockStyle.Fill;
            _procTargetHint.TextAlign = ContentAlignment.MiddleLeft;
            _procTargetHint.Font = UiTheme.Font(9f);
            _procTargetHint.ForeColor = UiTheme.Muted;
            grid.Controls.Add(_procTargetHint, 2, 0);

            Label memLabel = new Label();
            memLabel.Text = "Memory (RAM)";
            memLabel.Dock = DockStyle.Fill;
            memLabel.TextAlign = ContentAlignment.MiddleLeft;
            memLabel.Font = UiTheme.Font(9.5f, FontStyle.Bold);
            grid.Controls.Add(memLabel, 0, 1);

            Panel memBarHost = new Panel();
            memBarHost.Dock = DockStyle.Fill;
            memBarHost.Padding = new Padding(0, 16, 16, 16);
            grid.Controls.Add(memBarHost, 1, 1);

            _memBar = new ProgressBar();
            _memBar.Dock = DockStyle.Fill;
            _memBar.Maximum = 100;
            memBarHost.Controls.Add(_memBar);

            _memTargetHint = new Label();
            _memTargetHint.Text = "--";
            _memTargetHint.Dock = DockStyle.Fill;
            _memTargetHint.TextAlign = ContentAlignment.MiddleLeft;
            _memTargetHint.Font = UiTheme.Font(9f);
            _memTargetHint.ForeColor = UiTheme.Muted;
            grid.Controls.Add(_memTargetHint, 2, 1);

            Label note = new Label();
            note.Text = "Process count and RAM depend on hardware, drivers and installed software. " +
                "These goals are not guaranteed - LeanWin shows the truth and removes what it can.";
            note.Dock = DockStyle.Fill;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.Font = UiTheme.Font(8f, FontStyle.Italic);
            note.ForeColor = UiTheme.Muted;
            grid.Controls.Add(note, 0, 2);
            grid.SetColumnSpan(note, 3);

            GroupBox top = new GroupBox();
            top.Text = "Top memory processes";
            top.Dock = DockStyle.Fill;
            top.BackColor = UiTheme.Card;
            top.ForeColor = UiTheme.Text;
            top.Font = UiTheme.Font(9f, FontStyle.Bold);
            top.Margin = new Padding(0, 12, 0, 0);
            top.Padding = new Padding(10, 6, 10, 10);
            root.Controls.Add(top, 0, 2);

            _topList = new ListView();
            _topList.Dock = DockStyle.Fill;
            _topList.View = View.Details;
            _topList.FullRowSelect = true;
            _topList.GridLines = false;
            _topList.BorderStyle = BorderStyle.None;
            _topList.BackColor = Color.White;
            _topList.Font = UiTheme.Font(9f);
            _topList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _topList.Columns.Add("Process", 320);
            _topList.Columns.Add("RAM (MB)", 110);
            _topList.Columns.Add("Share of RAM", 120);
            top.Controls.Add(_topList);

            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.Dock = DockStyle.Fill;
            actions.FlowDirection = FlowDirection.LeftToRight;
            actions.WrapContents = false;
            actions.Padding = new Padding(0, 14, 0, 0);
            actions.Margin = new Padding(0);
            root.Controls.Add(actions, 0, 3);

            Button refresh = UiTheme.SecondaryButton("Refresh");
            refresh.Click += async delegate { await RefreshEverythingAsync(); };
            actions.Controls.Add(refresh);

            Button restore = UiTheme.SecondaryButton("Create restore point");
            restore.Click += CreateRestorePointClick;
            actions.Controls.Add(restore);

            Button backups = UiTheme.SecondaryButton("Open backups folder");
            backups.Click += delegate { Shell.OpenFolder(BackupStore.BackupDir); };
            actions.Controls.Add(backups);

            Button explorer = UiTheme.SecondaryButton("Restart Explorer");
            explorer.Click += RestartExplorerClick;
            actions.Controls.Add(explorer);

            return page;
        }

        private static Panel BuildCard(string caption, out Label value, out Label hint,
            Color accent, float valueSize)
        {
            Panel card = new Panel();
            card.Dock = DockStyle.Fill;
            card.BackColor = UiTheme.Card;
            card.Margin = new Padding(0);
            card.Paint += delegate(object s, PaintEventArgs pe)
            {
                using (Pen pen = new Pen(UiTheme.Border))
                {
                    pe.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            Panel strip = new Panel();
            strip.Dock = DockStyle.Left;
            strip.Width = 5;
            strip.BackColor = accent;
            card.Controls.Add(strip);

            Label cap = new Label();
            cap.Text = caption;
            cap.AutoSize = true;
            cap.Font = UiTheme.Font(8.5f, FontStyle.Bold);
            cap.ForeColor = UiTheme.Muted;
            cap.Location = new Point(22, 13);
            card.Controls.Add(cap);

            Label val = new Label();
            val.Text = "--";
            val.AutoSize = true;
            val.Font = UiTheme.Font(valueSize, FontStyle.Bold);
            val.ForeColor = UiTheme.Text;
            val.Location = new Point(20, 32);
            card.Controls.Add(val);

            Label h = new Label();
            h.Text = "";
            h.AutoSize = true;
            h.Font = UiTheme.Font(8.5f);
            h.ForeColor = UiTheme.Muted;
            h.Location = new Point(22, 88);
            card.Controls.Add(h);

            value = val;
            hint = h;
            return card;
        }

        private TabPage BuildTweaksTab()
        {
            TabPage page = new TabPage("Tweaks");
            page.BackColor = UiTheme.Bg;
            page.Padding = new Padding(12);

            _split = new SplitContainer();
            _split.Dock = DockStyle.Fill;
            _split.Orientation = Orientation.Vertical;
            _split.SplitterWidth = 8;
            _split.BackColor = UiTheme.Bg;
            _split.Panel1.BackColor = UiTheme.Bg;
            _split.Panel2.BackColor = UiTheme.Card;
            page.Controls.Add(_split);

            _tree = new TreeView();
            _tree.Dock = DockStyle.Fill;
            _tree.CheckBoxes = true;
            _tree.HideSelection = false;
            _tree.ShowLines = false;
            _tree.ShowPlusMinus = true;
            _tree.FullRowSelect = true;
            _tree.ItemHeight = 26;
            _tree.Indent = 18;
            _tree.BorderStyle = BorderStyle.None;
            _tree.BackColor = Color.White;
            _tree.Font = UiTheme.Font(9.5f);
            _tree.AfterCheck += TreeAfterCheck;
            _tree.AfterSelect += TreeAfterSelect;
            _split.Panel1.Controls.Add(_tree);

            Panel presetPanel = new Panel();
            presetPanel.Dock = DockStyle.Bottom;
            presetPanel.Height = 82;
            presetPanel.BackColor = UiTheme.Bg;
            _split.Panel1.Controls.Add(presetPanel);

            FlowLayoutPanel presets = new FlowLayoutPanel();
            presets.Dock = DockStyle.Fill;
            presets.FlowDirection = FlowDirection.LeftToRight;
            presets.WrapContents = false;
            presets.Padding = new Padding(0, 8, 0, 0);
            presetPanel.Controls.Add(presets);

            Button recommended = UiTheme.PrimaryButton("Recommended");
            recommended.Click += delegate { SelectPreset("recommended"); };
            presets.Controls.Add(recommended);

            Button aggressive = UiTheme.SecondaryButton("Aggressive");
            aggressive.Click += delegate { SelectPreset("aggressive"); };
            presets.Controls.Add(aggressive);

            Button everything = UiTheme.SecondaryButton("Everything");
            everything.ForeColor = UiTheme.Red;
            everything.Click += delegate { SelectPreset("max"); };
            presets.Controls.Add(everything);

            Button none = UiTheme.SecondaryButton("None");
            none.Click += delegate { SelectPreset("none"); };
            presets.Controls.Add(none);

            Label presetHint = new Label();
            presetHint.Text = "Presets are starting points. Review each item before applying.";
            presetHint.AutoSize = true;
            presetHint.ForeColor = UiTheme.Muted;
            presetHint.Font = UiTheme.Font(8.5f);
            presetHint.Margin = new Padding(2, 6, 0, 0);
            presets.Controls.Add(presetHint);

            Panel filterPanel = new Panel();
            filterPanel.Dock = DockStyle.Top;
            filterPanel.Height = 48;
            filterPanel.BackColor = UiTheme.Bg;
            _split.Panel1.Controls.Add(filterPanel);

            Label filterLabel = new Label();
            filterLabel.Text = "Filter";
            filterLabel.AutoSize = true;
            filterLabel.ForeColor = UiTheme.Muted;
            filterLabel.Font = UiTheme.Font(9f, FontStyle.Bold);
            filterLabel.Location = new Point(2, 16);
            filterPanel.Controls.Add(filterLabel);

            _search = new TextBox();
            _search.Location = new Point(56, 12);
            _search.Width = 320;
            _search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _search.Font = UiTheme.Font(9.5f);
            _search.BorderStyle = BorderStyle.FixedSingle;
            _search.TextChanged += delegate { BuildTree(); };
            filterPanel.Controls.Add(_search);

            BuildTweakDetail(_split.Panel2);

            return page;
        }

        private void BuildTweakDetail(Panel panel)
        {
            panel.BackColor = UiTheme.Card;
            panel.Padding = new Padding(22, 18, 22, 16);

            _detailTitle = new Label();
            _detailTitle.Dock = DockStyle.Top;
            _detailTitle.Height = 38;
            _detailTitle.Font = UiTheme.Font(15f, FontStyle.Bold);
            _detailTitle.ForeColor = UiTheme.Text;
            _detailTitle.Text = "Select a category or tweak";
            panel.Controls.Add(_detailTitle);

            _detailMeta = new Label();
            _detailMeta.Dock = DockStyle.Top;
            _detailMeta.Height = 22;
            _detailMeta.Font = UiTheme.Font(8.5f, FontStyle.Bold);
            _detailMeta.ForeColor = UiTheme.Muted;
            _detailMeta.Text = "";
            panel.Controls.Add(_detailMeta);

            _detailDesc = new Label();
            _detailDesc.Dock = DockStyle.Top;
            _detailDesc.Height = 112;
            _detailDesc.Font = UiTheme.Font(9.5f);
            _detailDesc.ForeColor = UiTheme.Text;
            _detailDesc.Text = "Pick something on the left. Every change is explained before you apply it.";
            panel.Controls.Add(_detailDesc);

            Label changesHeader = new Label();
            changesHeader.Dock = DockStyle.Top;
            changesHeader.Height = 24;
            changesHeader.Text = "WHAT CHANGES";
            changesHeader.Font = UiTheme.Font(8.5f, FontStyle.Bold);
            changesHeader.ForeColor = UiTheme.Muted;
            panel.Controls.Add(changesHeader);

            _detailChanges = new RichTextBox();
            _detailChanges.Dock = DockStyle.Fill;
            _detailChanges.ReadOnly = true;
            _detailChanges.BorderStyle = BorderStyle.None;
            _detailChanges.BackColor = Color.FromArgb(248, 250, 253);
            _detailChanges.Font = UiTheme.Mono(9f);
            _detailChanges.ForeColor = UiTheme.Text;
            _detailChanges.WordWrap = true;
            _detailChanges.ScrollBars = RichTextBoxScrollBars.Vertical;
            panel.Controls.Add(_detailChanges);

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 100;
            footer.BackColor = UiTheme.Card;
            panel.Controls.Add(footer);

            _detailRevert = new Label();
            _detailRevert.Dock = DockStyle.Fill;
            _detailRevert.Font = UiTheme.Font(8.5f);
            _detailRevert.ForeColor = UiTheme.Muted;
            _detailRevert.Text = "";
            footer.Controls.Add(_detailRevert);

            _applyBtn = UiTheme.PrimaryButton("Apply selected");
            _applyBtn.Dock = DockStyle.Bottom;
            _applyBtn.AutoSize = false;
            _applyBtn.Height = 40;
            _applyBtn.Click += ApplyClick;
            footer.Controls.Add(_applyBtn);
        }

        private TabPage BuildStartupTab()
        {
            TabPage page = new TabPage("Startup apps");
            page.BackColor = UiTheme.Bg;
            page.Padding = new Padding(14);

            _startupList = new ListView();
            _startupList.Dock = DockStyle.Fill;
            _startupList.View = View.Details;
            _startupList.FullRowSelect = true;
            _startupList.GridLines = false;
            _startupList.BorderStyle = BorderStyle.None;
            _startupList.BackColor = Color.White;
            _startupList.Font = UiTheme.Font(9f);
            _startupList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _startupList.Columns.Add("Name", 220);
            _startupList.Columns.Add("Command", 560);
            _startupList.Columns.Add("Location", 180);
            page.Controls.Add(_startupList);

            Panel buttons = new Panel();
            buttons.Dock = DockStyle.Top;
            buttons.Height = 48;
            buttons.BackColor = UiTheme.Bg;
            page.Controls.Add(buttons);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.WrapContents = false;
            flow.Padding = new Padding(0, 4, 0, 0);
            buttons.Controls.Add(flow);

            Button openTaskManager = UiTheme.PrimaryButton("Manage startup apps");
            openTaskManager.Click += delegate { OpenStartupSettings(); };
            flow.Controls.Add(openTaskManager);

            Button refresh = UiTheme.SecondaryButton("Refresh");
            refresh.Click += delegate { RefreshStartupList(); };
            flow.Controls.Add(refresh);

            Button openFolder = UiTheme.SecondaryButton("Open Startup folder");
            openFolder.Click += delegate
            {
                Shell.OpenFolder(Environment.GetFolderPath(Environment.SpecialFolder.Startup));
            };
            flow.Controls.Add(openFolder);

            Label info = new Label();
            info.Dock = DockStyle.Top;
            info.Height = 56;
            info.Text = "Everything that starts with Windows is listed here. Disable entries you do not need " +
                "in Task Manager > Startup. Fewer startup apps means fewer processes and less RAM after a reboot.";
            info.Font = UiTheme.Font(9f);
            info.ForeColor = UiTheme.Muted;
            page.Controls.Add(info);

            return page;
        }

        private TabPage BuildBackupsTab()
        {
            TabPage page = new TabPage("Backups");
            page.BackColor = UiTheme.Bg;
            page.Padding = new Padding(14);

            _backupList = new ListView();
            _backupList.Dock = DockStyle.Fill;
            _backupList.View = View.Details;
            _backupList.FullRowSelect = true;
            _backupList.GridLines = false;
            _backupList.BorderStyle = BorderStyle.None;
            _backupList.BackColor = Color.White;
            _backupList.Font = UiTheme.Font(9f);
            _backupList.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            _backupList.Columns.Add("When", 150);
            _backupList.Columns.Add("Entries", 70);
            _backupList.Columns.Add("Applied", 70);
            _backupList.Columns.Add("Note", 140);
            _backupList.Columns.Add("Windows", 260);
            _backupList.DoubleClick += RevertClick;
            page.Controls.Add(_backupList);

            Panel buttons = new Panel();
            buttons.Dock = DockStyle.Top;
            buttons.Height = 48;
            buttons.BackColor = UiTheme.Bg;
            page.Controls.Add(buttons);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.WrapContents = false;
            flow.Padding = new Padding(0, 4, 0, 0);
            buttons.Controls.Add(flow);

            _revertBtn = UiTheme.PrimaryButton("Revert selected backup");
            _revertBtn.Enabled = false;
            _revertBtn.Click += RevertClick;
            flow.Controls.Add(_revertBtn);

            Button refresh = UiTheme.SecondaryButton("Refresh");
            refresh.Click += delegate { LoadBackups(); };
            flow.Controls.Add(refresh);

            Button openFolder = UiTheme.SecondaryButton("Open backups folder");
            openFolder.Click += delegate { Shell.OpenFolder(BackupStore.BackupDir); };
            flow.Controls.Add(openFolder);

            Label info = new Label();
            info.Dock = DockStyle.Top;
            info.Height = 70;
            info.Text = "Every Apply run writes a backup: registry values, service start modes, scheduled task states " +
                "and command changes. Revert restores them. Store apps are re-registered on a best-effort basis - " +
                "reinstall from the Microsoft Store if that is not possible.";
            info.Font = UiTheme.Font(9f);
            info.ForeColor = UiTheme.Muted;
            page.Controls.Add(info);

            return page;
        }

        private TabPage BuildLogTab()
        {
            TabPage page = new TabPage("Activity log");
            page.BackColor = UiTheme.Bg;
            page.Padding = new Padding(14);

            _logBox = new RichTextBox();
            _logBox.Dock = DockStyle.Fill;
            _logBox.ReadOnly = true;
            _logBox.BorderStyle = BorderStyle.None;
            _logBox.BackColor = Color.White;
            _logBox.Font = UiTheme.Mono(9f);
            _logBox.ForeColor = UiTheme.Text;
            _logBox.WordWrap = false;
            _logBox.ScrollBars = RichTextBoxScrollBars.Both;
            page.Controls.Add(_logBox);

            Panel buttons = new Panel();
            buttons.Dock = DockStyle.Top;
            buttons.Height = 46;
            buttons.BackColor = UiTheme.Bg;
            page.Controls.Add(buttons);

            FlowLayoutPanel flow = new FlowLayoutPanel();
            flow.Dock = DockStyle.Fill;
            flow.WrapContents = false;
            flow.Padding = new Padding(0, 4, 0, 0);
            buttons.Controls.Add(flow);

            Button openLog = UiTheme.SecondaryButton("Open log folder");
            openLog.Click += delegate { Shell.OpenFolder(Logger.LogDir); };
            flow.Controls.Add(openLog);

            Button clear = UiTheme.SecondaryButton("Clear view");
            clear.Click += delegate { _logBox.Clear(); };
            flow.Controls.Add(clear);

            return page;
        }

        // --------------------------------------------------------------- lifecycle

        private async void MainFormLoad(object sender, EventArgs e)
        {
            if (_split != null)
            {
                try
                {
                    _split.Panel1MinSize = 400;
                    _split.Panel2MinSize = 380;
                    int wanted = Math.Max(400, (int)(_split.Width * 0.52));
                    int max = _split.Width - _split.Panel2MinSize - _split.SplitterWidth;
                    if (max > 400) _split.SplitterDistance = Math.Min(wanted, max);
                }
                catch
                {
                    // Splitter sizing is cosmetic; never block startup.
                }
            }

            BuildTree();
            await RefreshEverythingAsync();
        }

        private async Task RefreshEverythingAsync()
        {
            _statusLabel.Text = "Reading system state...";
            SystemSnapshot snap = await Task.Run(delegate { return SystemInfo.Capture(); });
            _snapshot = snap;
            UpdateDashboard(snap);
            RefreshStartupList();
            LoadBackups();
            _statusLabel.Text = "Ready.  " + snap.Processes + " processes, " +
                snap.RamUsedGb.ToString("0.0") + " GB in use.";
            UpdateApplyButton();
        }

        private void UpdateDashboard(SystemSnapshot snap)
        {
            _procValue.Text = snap.Processes.ToString();
            _procHint.Text = "goal <= 60";
            _memValue.Text = snap.RamUsedGb.ToString("0.0") + " GB";
            _memHint.Text = "of " + snap.RamTotalGb.ToString("0.0") + " GB  /  goal <= 1.5 GB";
            _winValue.Text = snap.WindowsName;
            _winHint.Text = "build " + snap.WindowsBuild;
            _headerBuild.Text = snap.WindowsBuild.ToUpperInvariant();

            _procBar.Maximum = 300;
            _procBar.Value = Math.Min(300, Math.Max(0, snap.Processes));
            _procTargetHint.Text = snap.Processes + " running  /  goal <= 60";
            _procTargetHint.ForeColor = snap.Processes <= 60 ? UiTheme.Green : UiTheme.Muted;

            int percent = snap.RamTotalGb > 0
                ? (int)Math.Round(snap.RamUsedGb / snap.RamTotalGb * 100.0)
                : 0;
            _memBar.Value = Math.Min(100, Math.Max(0, percent));
            _memTargetHint.Text = snap.RamUsedGb.ToString("0.0") + " GB used  /  goal <= 1.5 GB";
            _memTargetHint.ForeColor = snap.RamUsedGb <= 1.5 ? UiTheme.Green : UiTheme.Muted;

            _topList.BeginUpdate();
            _topList.Items.Clear();
            foreach (MemProcess p in snap.TopProcesses)
            {
                ListViewItem item = new ListViewItem(p.Name);
                item.SubItems.Add(p.RamMb.ToString("0"));
                double share = snap.RamTotalGb > 0 ? p.RamMb / (snap.RamTotalGb * 1024.0) * 100.0 : 0;
                item.SubItems.Add(share.ToString("0.0") + "%");
                _topList.Items.Add(item);
            }
            _topList.EndUpdate();
        }

        private void RefreshStartupList()
        {
            if (_startupList == null) return;
            List<StartupEntry> entries = SystemInfo.GetStartupEntries();
            _startupList.BeginUpdate();
            _startupList.Items.Clear();
            foreach (StartupEntry entry in entries)
            {
                ListViewItem item = new ListViewItem(entry.Name);
                item.SubItems.Add(entry.Command);
                item.SubItems.Add(entry.Location);
                _startupList.Items.Add(item);
            }
            _startupList.EndUpdate();
        }

        private void LoadBackups()
        {
            _backups = BackupStore.List();
            if (_backupList == null) return;

            _backupList.BeginUpdate();
            _backupList.Items.Clear();
            foreach (BackupFile b in _backups)
            {
                string when = b.CreatedLocal == DateTime.MinValue
                    ? b.Id
                    : b.CreatedLocal.ToString("yyyy-MM-dd HH:mm");
                if (b.IsReverted) when += "  (reverted)";
                ListViewItem item = new ListViewItem(when);
                item.SubItems.Add(b.Entries.Count.ToString());
                item.SubItems.Add(b.AppliedCount.ToString());
                item.SubItems.Add(b.Note);
                item.SubItems.Add(b.Windows);
                item.Tag = b;
                _backupList.Items.Add(item);
            }
            _backupList.EndUpdate();

            if (_revertBtn != null) _revertBtn.Enabled = _backups.Count > 0 && !_busy;
        }

        private void TabsSelectedIndexChanged(object sender, EventArgs e)
        {
            if (_busy || _tabs.SelectedTab == null) return;
            if (_tabs.SelectedTab.Text == "Backups") LoadBackups();
        }

        // ------------------------------------------------------------- tweak tree

        private void SeedDefaults()
        {
            foreach (Tweak t in Catalog.All)
            {
                if (t.DefaultOn) _checked.Add(t.Id);
            }
            _seeded = true;
        }

        private void BuildTree()
        {
            if (_tree == null) return;
            if (!_seeded) SeedDefaults();

            string filter = _search == null ? "" : _search.Text.Trim();

            _buildingTree = true;
            _tree.BeginUpdate();
            _tree.Nodes.Clear();

            foreach (string category in Catalog.Categories())
            {
                List<Tweak> visible = new List<Tweak>();
                foreach (Tweak t in Catalog.InCategory(category))
                {
                    if (filter.Length == 0 || Matches(t, filter)) visible.Add(t);
                }
                if (visible.Count == 0) continue;

                TreeNode categoryNode = new TreeNode(category);
                categoryNode.Tag = category;
                categoryNode.NodeFont = UiTheme.Font(9.5f, FontStyle.Bold);
                categoryNode.ForeColor = UiTheme.Navy;
                _tree.Nodes.Add(categoryNode);

                foreach (Tweak t in visible)
                {
                    TreeNode node = new TreeNode(t.Name);
                    node.Tag = t;
                    node.Checked = _checked.Contains(t.Id);
                    node.ForeColor = t.Risk == RiskLevel.Safe
                        ? UiTheme.Text
                        : UiTheme.RiskColor(t.Risk);
                    categoryNode.Nodes.Add(node);
                }

                categoryNode.Checked = AllChildrenChecked(categoryNode);
                categoryNode.Expand();
            }

            _tree.EndUpdate();
            _buildingTree = false;

            if (_tree.Nodes.Count > 0 && _tree.SelectedNode == null)
            {
                _tree.SelectedNode = _tree.Nodes[0];
            }

            UpdateApplyButton();
            UpdateDetail();
        }

        private static bool Matches(Tweak t, string filter)
        {
            return t.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || t.Description.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || t.Id.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0
                || t.Category.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool AllChildrenChecked(TreeNode node)
        {
            if (node.Nodes.Count == 0) return false;
            foreach (TreeNode child in node.Nodes)
            {
                if (!child.Checked) return false;
            }
            return true;
        }

        private void TreeAfterCheck(object sender, TreeViewEventArgs e)
        {
            if (_buildingTree) return;

            Tweak tweak = e.Node.Tag as Tweak;
            if (tweak != null)
            {
                if (e.Node.Checked) _checked.Add(tweak.Id);
                else _checked.Remove(tweak.Id);

                _buildingTree = true;
                if (e.Node.Parent != null)
                {
                    e.Node.Parent.Checked = AllChildrenChecked(e.Node.Parent);
                }
                _buildingTree = false;
            }
            else
            {
                string category = e.Node.Tag as string;
                if (category == null) return;

                _buildingTree = true;
                foreach (TreeNode child in e.Node.Nodes)
                {
                    child.Checked = e.Node.Checked;
                    Tweak childTweak = child.Tag as Tweak;
                    if (childTweak != null)
                    {
                        if (e.Node.Checked) _checked.Add(childTweak.Id);
                        else _checked.Remove(childTweak.Id);
                    }
                }
                _buildingTree = false;
            }

            UpdateApplyButton();
            UpdateDetail();
        }

        private void TreeAfterSelect(object sender, TreeViewEventArgs e)
        {
            UpdateDetail();
        }

        private void SelectPreset(string preset)
        {
            _checked.Clear();
            foreach (Tweak t in Catalog.SelectPreset(preset))
            {
                _checked.Add(t.Id);
            }
            _seeded = true;
            BuildTree();
            UpdateDetail();
            UpdateApplyButton();
            Logger.Info("Preset selected: " + preset + " (" + _checked.Count + " tweaks)");
        }

        private void UpdateApplyButton()
        {
            if (_applyBtn == null) return;
            int count = _checked.Count;
            _applyBtn.Text = "Apply selected (" + count + ")";
            _applyBtn.Enabled = count > 0 && !_busy;
        }

        private void UpdateDetail()
        {
            if (_detailTitle == null || _tree == null) return;

            TreeNode node = _tree.SelectedNode;
            if (node == null)
            {
                _detailTitle.Text = "Select a category or tweak";
                _detailMeta.Text = "";
                _detailDesc.Text = "Pick something on the left. Every change is explained before you apply it.";
                _detailChanges.Text = "";
                _detailRevert.Text = "";
                return;
            }

            Tweak tweak = node.Tag as Tweak;
            if (tweak == null)
            {
                string category = node.Tag as string;
                if (category == null) return;

                List<Tweak> inCategory = Catalog.InCategory(category);
                int selected = 0;
                foreach (Tweak t in inCategory)
                {
                    if (_checked.Contains(t.Id)) selected++;
                }

                _detailTitle.Text = category;
                _detailMeta.Text = inCategory.Count + " TWEAKS   /   " + selected + " SELECTED";
                _detailMeta.ForeColor = UiTheme.Accent;
                _detailDesc.Text = Catalog.CategoryDescription(category);

                StringBuilder sb = new StringBuilder();
                foreach (Tweak t in inCategory)
                {
                    if (_checked.Contains(t.Id)) sb.AppendLine("  [x] " + t.Name);
                }
                if (sb.Length == 0) sb.Append("Nothing selected in this category.");
                _detailChanges.Text = sb.ToString();
                _detailRevert.Text = "Every applied change is recorded in a backup file and can be undone from the Backups tab.";
            }
            else
            {
                _detailTitle.Text = tweak.Name;
                _detailMeta.Text = tweak.RiskLabel + "   /   " + tweak.KindLabel.ToUpperInvariant();
                _detailMeta.ForeColor = UiTheme.RiskColor(tweak.Risk);
                _detailDesc.Text = tweak.Description;
                _detailChanges.Text = DescribeChanges(tweak);
                _detailRevert.Text = RevertText(tweak);
            }
        }

        private static string DescribeChanges(Tweak t)
        {
            StringBuilder sb = new StringBuilder();

            if (t.Kind == TweakKind.Registry)
            {
                foreach (RegValue v in t.Values)
                {
                    sb.AppendLine(RegistryStore.Describe(v));
                    sb.AppendLine();
                }
            }
            else if (t.Kind == TweakKind.Service)
            {
                sb.AppendLine("Service:        " + t.ServiceName);
                sb.AppendLine("New start mode: " + t.ServiceStart +
                    (t.StopService ? "   (stops it if running)" : ""));
            }
            else if (t.Kind == TweakKind.Appx)
            {
                sb.AppendLine("Remove Store app packages matching:");
                sb.AppendLine("    " + t.AppxPattern);
                sb.AppendLine();
                sb.AppendLine("Removal applies to the current user. Other accounts keep their copy.");
            }
            else if (t.Kind == TweakKind.ScheduledTask)
            {
                sb.AppendLine("Disable scheduled task:");
                sb.AppendLine("    " + t.TaskPath);
            }
            else if (t.Kind == TweakKind.Command)
            {
                sb.AppendLine("Run command:");
                sb.AppendLine("    " + t.Command);
                if (!string.IsNullOrEmpty(t.RevertCommand))
                {
                    sb.AppendLine();
                    sb.AppendLine("Undo command:");
                    sb.AppendLine("    " + t.RevertCommand);
                }
            }

            return sb.ToString().Trim();
        }

        private static string RevertText(Tweak t)
        {
            string text;
            switch (t.Kind)
            {
                case TweakKind.Registry:
                    text = "Undo: restores the previous value, or deletes the value if it did not exist before.";
                    break;
                case TweakKind.Service:
                    text = "Undo: restores the previous start mode and starts the service again if it was running.";
                    break;
                case TweakKind.Appx:
                    text = "Undo: best effort re-register from the Store payload. If the payload is gone, reinstall the app from the Microsoft Store.";
                    break;
                case TweakKind.ScheduledTask:
                    text = "Undo: re-enables the scheduled task.";
                    break;
                default:
                    text = "Undo: runs the recorded revert command.";
                    break;
            }

            if (!string.IsNullOrEmpty(t.RevertNote)) text += "   " + t.RevertNote;
            return text;
        }

        // ------------------------------------------------------------------ apply

        private async void ApplyClick(object sender, EventArgs e)
        {
            if (_busy) return;

            List<Tweak> selected = new List<Tweak>();
            foreach (Tweak t in Catalog.All)
            {
                if (_checked.Contains(t.Id)) selected.Add(t);
            }

            if (selected.Count == 0)
            {
                MessageBox.Show(this, "Nothing is selected. Use a preset or tick the items you want.",
                    "LeanWin", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool restorePoint;
            using (ApplyDialog dialog = new ApplyDialog(selected))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                restorePoint = dialog.CreateRestorePoint;
            }

            await ApplyAsync(selected, restorePoint);
        }

        private async Task ApplyAsync(List<Tweak> tweaks, bool restorePoint)
        {
            SetBusy(true);
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Maximum = Math.Max(1, tweaks.Count);
            _progress.Value = 0;
            _statusLabel.Text = "Applying changes...";

            try
            {
                TweakRunner runner = new TweakRunner();
                Progress<ProgressInfo> progress = new Progress<ProgressInfo>(delegate(ProgressInfo p)
                {
                    _progress.Maximum = Math.Max(1, p.Total);
                    _progress.Value = Math.Min(p.Done, p.Total);
                    _statusLabel.Text = p.Message;
                });

                RunSummary summary = await Task.Run(delegate
                {
                    return runner.Apply(tweaks, restorePoint, progress, "GUI");
                });

                StringBuilder msg = new StringBuilder();
                msg.AppendLine("Applied: " + summary.Success);
                msg.AppendLine("Failed:  " + summary.Failed);
                msg.AppendLine("Skipped: " + summary.Skipped + "   (not present on this PC)");
                if (restorePoint)
                {
                    msg.AppendLine();
                    msg.AppendLine(summary.RestorePoint
                        ? "Restore point: created."
                        : "Restore point: NOT created - see the Activity log.");
                }
                if (summary.Errors.Count > 0)
                {
                    msg.AppendLine();
                    msg.AppendLine("First errors:");
                    int shown = 0;
                    foreach (string error in summary.Errors)
                    {
                        msg.AppendLine("  - " + error);
                        shown++;
                        if (shown >= 6) break;
                    }
                }
                msg.AppendLine();
                msg.AppendLine("A backup was saved. Undo from the Backups tab if needed.");

                MessageBox.Show(this, msg.ToString(), "LeanWin - apply complete",
                    MessageBoxButtons.OK,
                    summary.Failed > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Logger.Error("Apply failed: " + ex);
                MessageBox.Show(this, "Apply failed:\r\n" + ex.Message, "LeanWin",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }

            await RefreshEverythingAsync();
        }

        private async void RevertClick(object sender, EventArgs e)
        {
            if (_busy || _backupList == null || _backupList.SelectedItems.Count == 0) return;

            BackupFile backup = _backupList.SelectedItems[0].Tag as BackupFile;
            if (backup == null) return;

            if (backup.AppliedCount == 0)
            {
                MessageBox.Show(this,
                    "This backup has no applied changes left to restore - it was already reverted.",
                    "LeanWin", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string when = backup.CreatedLocal == DateTime.MinValue
                ? backup.Id
                : backup.CreatedLocal.ToString("yyyy-MM-dd HH:mm");

            DialogResult answer = MessageBox.Show(this,
                "Restore the settings backed up on " + when + "?\r\n\r\n" +
                "This undoes the changes LeanWin made in that session. Store apps are re-registered " +
                "on a best-effort basis; use the Microsoft Store if one cannot be restored.",
                "LeanWin - restore backup",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            await RevertAsync(backup);
        }

        private async Task RevertAsync(BackupFile backup)
        {
            SetBusy(true);
            _progress.Maximum = Math.Max(1, backup.Entries.Count);
            _progress.Value = 0;
            _statusLabel.Text = "Restoring settings...";

            try
            {
                TweakRunner runner = new TweakRunner();
                Progress<ProgressInfo> progress = new Progress<ProgressInfo>(delegate(ProgressInfo p)
                {
                    _progress.Maximum = Math.Max(1, p.Total);
                    _progress.Value = Math.Min(p.Done, p.Total);
                    _statusLabel.Text = p.Message;
                });

                RunSummary summary = await Task.Run(delegate
                {
                    return runner.Revert(backup, progress);
                });

                StringBuilder msg = new StringBuilder();
                msg.AppendLine("Restored: " + summary.Success);
                msg.AppendLine("Failed:   " + summary.Failed);
                if (summary.Errors.Count > 0)
                {
                    msg.AppendLine();
                    msg.AppendLine("First errors:");
                    int shown = 0;
                    foreach (string error in summary.Errors)
                    {
                        msg.AppendLine("  - " + error);
                        shown++;
                        if (shown >= 6) break;
                    }
                }
                msg.AppendLine();
                msg.AppendLine("Restart the PC (or at least Explorer) so every restored value takes effect.");

                MessageBox.Show(this, msg.ToString(), "LeanWin - restore complete",
                    MessageBoxButtons.OK,
                    summary.Failed > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Logger.Error("Restore failed: " + ex);
                MessageBox.Show(this, "Restore failed:\r\n" + ex.Message, "LeanWin",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }

            await RefreshEverythingAsync();
        }

        private async void CreateRestorePointClick(object sender, EventArgs e)
        {
            if (_busy) return;

            SetBusy(true);
            _statusLabel.Text = "Creating a System Restore point...";

            string message = "";
            bool ok = false;
            try
            {
                ok = await Task.Run(delegate
                {
                    string m;
                    bool result = RestorePoint.TryCreate(out m);
                    message = m;
                    return result;
                });
            }
            catch (Exception ex)
            {
                message = ex.Message;
            }
            finally
            {
                SetBusy(false);
            }

            MessageBox.Show(this, message,
                ok ? "Restore point created" : "Restore point",
                MessageBoxButtons.OK,
                ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void RestartExplorerClick(object sender, EventArgs e)
        {
            DialogResult answer = MessageBox.Show(this,
                "Restart File Explorer now? Open File Explorer windows will close.",
                "LeanWin - restart Explorer",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;

            Shell.Cmd("taskkill /f /im explorer.exe & ping -n 2 127.0.0.1 >nul & start explorer.exe", 20000);
            Logger.Info("Explorer restarted by user.");
        }

        private void OpenStartupSettings()
        {
            try
            {
                Process.Start("ms-settings:startupapps");
                return;
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not open the startup settings page: " + ex.Message);
            }

            try
            {
                Process.Start("taskmgr.exe");
            }
            catch (Exception ex)
            {
                Logger.Warn("Could not open Task Manager: " + ex.Message);
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (_tabs != null) _tabs.Enabled = !busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            if (!busy)
            {
                _progress.Value = 0;
                _statusLabel.Text = "Ready.";
            }
            if (_revertBtn != null) _revertBtn.Enabled = _backups.Count > 0 && !busy;
            UpdateApplyButton();
        }

        private void OnLogLine(string line)
        {
            if (IsDisposed) return;

            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(OnLogLine), line); }
                catch { }
                return;
            }

            if (_logBox == null || _logBox.IsDisposed) return;
            if (_logBox.TextLength > 400000) _logBox.Clear();
            _logBox.AppendText(line + Environment.NewLine);
            _logBox.SelectionStart = _logBox.TextLength;
            _logBox.ScrollToCaret();
        }
    }
}
