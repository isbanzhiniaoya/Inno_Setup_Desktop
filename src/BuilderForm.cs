using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace OneClickPackager
{
    public class BuilderForm : Form
    {
        private static readonly Color HeaderColor = Color.FromArgb(28, 55, 92);
        private static readonly Color WindowColor = Color.FromArgb(243, 246, 250);
        private static readonly Color TextColor = Color.FromArgb(31, 41, 55);
        private static readonly Color MutedColor = Color.FromArgb(100, 112, 128);
        private static readonly Color AccentColor = Color.FromArgb(15, 122, 96);
        private static readonly Color AccentHoverColor = Color.FromArgb(12, 103, 81);
        private static readonly Color AccentDarkColor = Color.FromArgb(10, 88, 69);
        private static readonly Color SuccessColor = Color.FromArgb(11, 122, 83);
        private static readonly Color ErrorColor = Color.FromArgb(180, 35, 24);

        private readonly string _settingsPath;
        private readonly bool _persistSettingsOnClose;
        private BuilderSettings _settings;
        private BackgroundWorker _worker;
        private bool _busy;
        private string _lastOutputPath = "";
        private ToolTip _tips;

        private Panel _card1;
        private Panel _card2;
        private Panel _card3;
        private TextBox _appNameBox;
        private TextBox _versionBox;
        private TextBox _publisherBox;
        private TextBox _copyrightBox;
        private TextBox _sourceDirBox;
        private ComboBox _exeBox;
        private TextBox _outputDirBox;
        private TextBox _iconBox;
        private CheckBox _desktopCheck;
        private CheckBox _launchCheck;
        private CheckBox _adminCheck;
        private CheckBox _excludeCheck;
        private TextBox _customExcludesBox;
        private Label _outputPreview;
        private Label _summaryLabel;
        private Label _statusLabel;
        private ProgressBar _progress;
        private Button _btnBuild;
        private Button _btnGetInno;
        private Button _btnNewProject;

        private Font _bodyFont;
        private Font _smallFont;
        private Font _titleFont;
        private Font _cardTitleFont;

        public BuilderForm(string settingsPath, bool persistSettingsOnClose)
        {
            _settingsPath = settingsPath;
            _persistSettingsOnClose = persistSettingsOnClose;
            _settings = BuilderSettings.Load(settingsPath);

            Text = "Inno Setup Desktop v1.0.2 - 可视化便携打包工具";
            ClientSize = new Size(920, 746);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            BackColor = WindowColor;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;
            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
            }

            _bodyFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            _smallFont = new Font("Microsoft YaHei UI", 8.3F, FontStyle.Regular, GraphicsUnit.Point);
            _titleFont = new Font("Microsoft YaHei UI", 19F, FontStyle.Bold, GraphicsUnit.Point);
            _cardTitleFont = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
            _tips = new ToolTip();
            _tips.AutoPopDelay = 12000;
            _tips.InitialDelay = 400;
            _tips.ReshowDelay = 100;

            BuildUi();
            WireEvents();
            LoadSettingsToUi();
            FormClosing += OnFormClosing;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_tips != null) { _tips.Dispose(); }
                if (_bodyFont != null) { _bodyFont.Dispose(); }
                if (_smallFont != null) { _smallFont.Dispose(); }
                if (_titleFont != null) { _titleFont.Dispose(); }
                if (_cardTitleFont != null) { _cardTitleFont.Dispose(); }
            }
            base.Dispose(disposing);
        }

        private void BuildUi()
        {
            Panel header = new Panel();
            header.Location = new Point(0, 0);
            header.Size = new Size(920, 68);
            header.BackColor = HeaderColor;
            Controls.Add(header);

            Label title = new Label();
            title.Text = "Inno Setup Desktop";
            title.Font = _titleFont;
            title.ForeColor = Color.White;
            title.BackColor = Color.Transparent;
            title.AutoSize = false;
            title.Location = new Point(24, 8);
            title.Size = new Size(480, 34);
            title.TextAlign = ContentAlignment.MiddleLeft;
            header.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "Inno Setup 可视化便携打包工具 · 填好信息，一键生成 Windows 安装包";
            subtitle.Font = new Font("Microsoft YaHei UI", 9.2F, FontStyle.Regular, GraphicsUnit.Point);
            subtitle.ForeColor = Color.FromArgb(208, 224, 240);
            subtitle.BackColor = Color.Transparent;
            subtitle.AutoSize = false;
            subtitle.Location = new Point(26, 43);
            subtitle.Size = new Size(570, 20);
            subtitle.TextAlign = ContentAlignment.MiddleLeft;
            header.Controls.Add(subtitle);

            Label copyrightBadge = new Label();
            copyrightBadge.Text = "© 2026 isbanzhiniaoya · MITNC-1.1";
            copyrightBadge.Font = _smallFont;
            copyrightBadge.ForeColor = Color.FromArgb(180, 204, 227);
            copyrightBadge.BackColor = Color.Transparent;
            copyrightBadge.AutoSize = false;
            copyrightBadge.Location = new Point(604, 43);
            copyrightBadge.Size = new Size(292, 20);
            copyrightBadge.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(copyrightBadge);

            Label toolBadge = new Label();
            toolBadge.Text = "v1.0.2 · Inno Setup 7.1.1";
            toolBadge.Font = _smallFont;
            toolBadge.ForeColor = Color.FromArgb(208, 224, 240);
            toolBadge.BackColor = Color.Transparent;
            toolBadge.AutoSize = false;
            toolBadge.Location = new Point(690, 24);
            toolBadge.Size = new Size(210, 20);
            toolBadge.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(toolBadge);

            _card1 = AddCard("① 程序信息", 20, 76, 880, 226);
            _card2 = AddCard("② 安装包设置", 20, 308, 880, 170);
            _card3 = AddCard("③ 打包内容", 20, 484, 880, 146);

            BuildProgramInfoCard();
            BuildOptionsCard();
            BuildContentCard();

            _btnBuild = new Button();
            _btnBuild.Text = "一键打包";
            _btnBuild.Location = new Point(20, 638);
            _btnBuild.Size = new Size(210, 46);
            _btnBuild.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold, GraphicsUnit.Point);
            _btnBuild.FlatStyle = FlatStyle.Flat;
            _btnBuild.FlatAppearance.BorderSize = 0;
            _btnBuild.FlatAppearance.MouseOverBackColor = AccentHoverColor;
            _btnBuild.FlatAppearance.MouseDownBackColor = AccentDarkColor;
            _btnBuild.BackColor = AccentColor;
            _btnBuild.ForeColor = Color.White;
            _btnBuild.Cursor = Cursors.Hand;
            _btnBuild.UseVisualStyleBackColor = false;
            _btnBuild.Click += delegate { StartBuild(); };
            Controls.Add(_btnBuild);

            Button openOutput = CreateSecondaryButton("打开输出文件夹", 242, 643, 136, 36);
            openOutput.Click += delegate { OpenOutputFolder(); };
            Controls.Add(openOutput);

            Button viewLog = CreateSecondaryButton("查看打包日志", 388, 643, 122, 36);
            viewLog.Click += delegate { ViewBuildLog(); };
            Controls.Add(viewLog);

            _btnGetInno = CreateSecondaryButton("获取 Inno Setup", 522, 643, 190, 36);
            _btnGetInno.Click += delegate { ConfigureInnoSetup(); };
            Controls.Add(_btnGetInno);

            _btnNewProject = CreateSecondaryButton("新建另一个程序", 730, 643, 170, 36);
            _btnNewProject.Click += delegate { NewProject(); };
            _tips.SetToolTip(_btnNewProject, "清空当前表单，并为另一款程序生成独立的应用 ID");
            Controls.Add(_btnNewProject);

            _statusLabel = new Label();
            _statusLabel.Text = "填写或修改信息后，点击“一键打包”。设置会自动记住，下次打开不用重填。";
            _statusLabel.Location = new Point(20, 690);
            _statusLabel.Size = new Size(880, 22);
            _statusLabel.Font = _bodyFont;
            _statusLabel.ForeColor = MutedColor;
            _statusLabel.BackColor = Color.Transparent;
            _statusLabel.AutoSize = false;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            _statusLabel.AutoEllipsis = true;
            Controls.Add(_statusLabel);

            _progress = new ProgressBar();
            _progress.Location = new Point(20, 718);
            _progress.Size = new Size(880, 14);
            _progress.Minimum = 0;
            _progress.Maximum = 100;
            _progress.Value = 0;
            _progress.Style = ProgressBarStyle.Continuous;
            Controls.Add(_progress);
        }

        private Panel AddCard(string titleText, int x, int y, int width, int height)
        {
            Panel card = new Panel();
            card.Location = new Point(x, y);
            card.Size = new Size(width, height);
            card.BackColor = Color.White;
            card.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(card);

            Label title = new Label();
            title.Text = titleText;
            title.Font = _cardTitleFont;
            title.ForeColor = HeaderColor;
            title.BackColor = Color.White;
            title.AutoSize = false;
            title.Location = new Point(16, 7);
            title.Size = new Size(500, 22);
            title.TextAlign = ContentAlignment.MiddleLeft;
            card.Controls.Add(title);
            return card;
        }

        private Label AddLabel(Control parent, string text, int x, int y, int width, int height)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = _bodyFont;
            label.ForeColor = TextColor;
            label.BackColor = parent.BackColor;
            label.AutoSize = false;
            label.Location = new Point(x, y);
            label.Size = new Size(width, height);
            label.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(label);
            return label;
        }

        private Label AddHint(Control parent, string text, int x, int y, int width, int height)
        {
            Label label = AddLabel(parent, text, x, y, width, height);
            label.Font = _smallFont;
            label.ForeColor = MutedColor;
            return label;
        }

        private TextBox AddTextBox(Control parent, int x, int y, int width)
        {
            TextBox box = new TextBox();
            box.Location = new Point(x, y);
            box.Size = new Size(width, 25);
            box.Font = _bodyFont;
            box.AutoSize = false;
            box.BorderStyle = BorderStyle.FixedSingle;
            parent.Controls.Add(box);
            return box;
        }

        private Button AddSmallButton(Control parent, string text, int x, int y, int width, int height)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.Font = _bodyFont;
            button.UseVisualStyleBackColor = true;
            button.Cursor = Cursors.Hand;
            parent.Controls.Add(button);
            return button;
        }

        private Button CreateSecondaryButton(string text, int x, int y, int width, int height)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.Font = _bodyFont;
            button.UseVisualStyleBackColor = true;
            button.Cursor = Cursors.Hand;
            return button;
        }

        private CheckBox AddCheckBox(Control parent, string text, int x, int y, int width, bool isChecked)
        {
            CheckBox check = new CheckBox();
            check.Text = text;
            check.Location = new Point(x, y);
            check.Size = new Size(width, 24);
            check.Font = _bodyFont;
            check.BackColor = Color.White;
            check.ForeColor = TextColor;
            check.UseVisualStyleBackColor = false;
            check.Checked = isChecked;
            check.Cursor = Cursors.Hand;
            parent.Controls.Add(check);
            return check;
        }

        private void BuildProgramInfoCard()
        {
            AddLabel(_card1, "程序目录", 18, 37, 76, 23);
            _sourceDirBox = AddTextBox(_card1, 100, 34, 615);
            Button browseSource = AddSmallButton(_card1, "选择文件夹…", 728, 33, 136, 27);
            browseSource.Click += delegate { BrowseSourceFolder(); };
            _tips.SetToolTip(_sourceDirBox, "选择包含主程序和全部运行文件的文件夹");

            AddLabel(_card1, "启动程序", 18, 71, 76, 23);
            _exeBox = new ComboBox();
            _exeBox.Location = new Point(100, 68);
            _exeBox.Size = new Size(400, 26);
            _exeBox.Font = _bodyFont;
            _exeBox.DropDownStyle = ComboBoxStyle.DropDown;
            _exeBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            _exeBox.AutoCompleteSource = AutoCompleteSource.ListItems;
            _card1.Controls.Add(_exeBox);
            Button browseExe = AddSmallButton(_card1, "选择主程序…", 510, 67, 136, 27);
            browseExe.Click += delegate { BrowseMainExe(); };
            AddHint(_card1, "通常选择程序目录里的主 .exe 文件", 656, 68, 205, 25);
            _tips.SetToolTip(_exeBox, "从程序目录里选择启动的 exe，或直接输入相对路径");

            AddLabel(_card1, "应用名称", 18, 105, 76, 23);
            _appNameBox = AddTextBox(_card1, 100, 102, 230);
            AddLabel(_card1, "版本号", 348, 105, 52, 23);
            _versionBox = AddTextBox(_card1, 407, 102, 100);
            AddHint(_card1, "例如 1.0.0", 520, 103, 200, 24);
            _tips.SetToolTip(_appNameBox, "会显示在安装向导、开始菜单快捷方式和“应用和功能”里");
            _tips.SetToolTip(_versionBox, "使用数字和点，例如 1.0.0 或 1.2.3.4");

            AddLabel(_card1, "发布者", 18, 138, 76, 23);
            _publisherBox = AddTextBox(_card1, 100, 135, 300);
            AddLabel(_card1, "版权", 420, 138, 44, 23);
            _copyrightBox = AddTextBox(_card1, 474, 135, 390);
            _tips.SetToolTip(_publisherBox, "可选，填写开发者或公司名称");
            _tips.SetToolTip(_copyrightBox, "可选，例如 (c) 2026 Your Company");

            AddLabel(_card1, "安装器图标", 18, 173, 78, 23);
            _iconBox = AddTextBox(_card1, 100, 170, 500);
            Button browseIcon = AddSmallButton(_card1, "选择 .ico…", 610, 169, 138, 27);
            browseIcon.Click += delegate { BrowseIcon(); };
            Button clearIcon = AddSmallButton(_card1, "清除", 758, 169, 106, 27);
            clearIcon.Click += delegate { _iconBox.Text = ""; };
            _tips.SetToolTip(_iconBox, "可留空。留空时会自动从启动程序提取图标；也可以选择自己的 .ico 文件。");
        }

        private void BuildOptionsCard()
        {
            AddLabel(_card2, "保存到", 18, 38, 76, 23);
            _outputDirBox = AddTextBox(_card2, 100, 35, 615);
            Button browseOutput = AddSmallButton(_card2, "选择文件夹…", 728, 34, 136, 27);
            browseOutput.Click += delegate { BrowseOutputFolder(); };
            _tips.SetToolTip(_outputDirBox, "生成的安装包放在这里；不能位于程序目录内");

            AddLabel(_card2, "输出文件", 18, 71, 76, 23);
            _outputPreview = AddLabel(_card2, "", 100, 70, 750, 24);
            _outputPreview.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            _outputPreview.ForeColor = HeaderColor;

            _desktopCheck = AddCheckBox(_card2, "创建桌面快捷方式", 18, 100, 180, true);
            _launchCheck = AddCheckBox(_card2, "安装完成后可立即启动", 214, 100, 235, true);
            _adminCheck = AddCheckBox(_card2, "为所有用户安装（需要管理员）", 464, 100, 320, false);
            _tips.SetToolTip(_adminCheck, "不勾选时默认安装给当前用户，不需要管理员权限");

            AddHint(_card2, "不勾选“为所有用户安装”时，默认安装到当前用户目录（LocalAppData），无需管理员权限。", 18, 134, 845, 22);
        }

        private void BuildContentCard()
        {
            _excludeCheck = AddCheckBox(_card3, "排除 Tuanjie 调试信息目录（*_BurstDebugInformation_DoNotShip）", 18, 31, 720, true);
            _excludeCheck.CheckedChanged += delegate { UpdateSummary(); };

            AddLabel(_card3, "自定义排除", 18, 62, 78, 23);
            _customExcludesBox = AddTextBox(_card3, 100, 58, 500);
            _customExcludesBox.MaxLength = 4000;
            _tips.SetToolTip(_customExcludesBox, "可填文件名、文件夹名、相对路径或通配符；多个用分号分隔。\r\n匹配的目录会连同其中所有文件一起排除，例如：*.pdb; logs\\*; temp");

            Button excludeFile = AddSmallButton(_card3, "选择文件…", 610, 57, 110, 27);
            excludeFile.Click += delegate { BrowseExcludeFiles(); };
            _tips.SetToolTip(excludeFile, "选择要从安装包中排除的一个或多个文件，自动填入相对路径");

            Button excludeFolder = AddSmallButton(_card3, "选择文件夹…", 728, 57, 136, 27);
            excludeFolder.Click += delegate { BrowseExcludeFolder(); };
            _tips.SetToolTip(excludeFolder, "选择要从安装包中排除的子文件夹，其中所有内容都会被排除");

            _summaryLabel = AddLabel(_card3, "请选择程序目录。", 18, 91, 845, 24);
            _summaryLabel.Font = new Font("Microsoft YaHei UI", 9.3F, FontStyle.Bold, GraphicsUnit.Point);
            _summaryLabel.ForeColor = MutedColor;

            AddHint(_card3, "自定义排除支持文件名、通配符 * / ** / ? 或相对路径，多个用分号分隔，例如：*.pdb; logs\\*; temp。", 18, 117, 845, 21);
        }

        private void WireEvents()
        {
            _appNameBox.TextChanged += delegate { UpdatePreview(); };
            _versionBox.TextChanged += delegate { UpdatePreview(); };
            _outputDirBox.TextChanged += delegate { UpdatePreview(); };
            _sourceDirBox.Leave += delegate
            {
                if (Directory.Exists(_sourceDirBox.Text.Trim()))
                {
                    RefreshExeList(_exeBox.Text.Trim());
                }
                UpdateSummary();
            };
            _exeBox.Leave += delegate { UpdateSummary(); };
            _customExcludesBox.TextChanged += delegate { UpdateSummary(); };
        }

        private void LoadSettingsToUi()
        {
            _appNameBox.Text = _settings.AppName;
            _versionBox.Text = _settings.AppVersion;
            _publisherBox.Text = _settings.Publisher;
            _copyrightBox.Text = _settings.Copyright;
            _sourceDirBox.Text = _settings.SourceDir;
            _exeBox.Text = _settings.MainExe;
            _outputDirBox.Text = _settings.OutputDir;
            _iconBox.Text = _settings.IconPath;
            _desktopCheck.Checked = _settings.DesktopShortcut;
            _launchCheck.Checked = _settings.LaunchAfterInstall;
            _adminCheck.Checked = _settings.RequireAdmin;
            _excludeCheck.Checked = _settings.ExcludeDoNotShip;
            _customExcludesBox.Text = _settings.CustomExcludes;

            RefreshExeList(_settings.MainExe);
            UpdatePreview();
            UpdateSummary();
            RefreshInnoSetupButton();
            this.AcceptButton = _btnBuild;
        }

        private void RefreshExeList(string preferred)
        {
            string dir = _sourceDirBox.Text.Trim();
            _exeBox.BeginUpdate();
            try
            {
                _exeBox.Items.Clear();
                if (Directory.Exists(dir))
                {
                    string[] files;
                    try
                    {
                        files = Directory.GetFiles(dir, "*.exe", SearchOption.TopDirectoryOnly);
                    }
                    catch
                    {
                        files = new string[0];
                    }
                    Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                    foreach (string file in files)
                    {
                        _exeBox.Items.Add(Path.GetFileName(file));
                    }
                }
            }
            finally
            {
                _exeBox.EndUpdate();
            }

            if (!string.IsNullOrWhiteSpace(preferred))
            {
                _exeBox.Text = preferred;
            }
            else if (_exeBox.Items.Count > 0)
            {
                _exeBox.SelectedIndex = 0;
            }
            else
            {
                _exeBox.Text = "";
            }
        }

        private void BrowseSourceFolder()
        {
            if (_busy) { return; }
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择要打包的程序所在文件夹";
                dialog.ShowNewFolderButton = true;
                dialog.SelectedPath = GetExistingFolder(_sourceDirBox.Text.Trim(), Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    string selected = dialog.SelectedPath;
                    string oldSource = _sourceDirBox.Text.Trim();
                    _sourceDirBox.Text = selected;
                    if (string.IsNullOrWhiteSpace(_appNameBox.Text))
                    {
                        _appNameBox.Text = new DirectoryInfo(selected).Name;
                    }
                    if (string.IsNullOrWhiteSpace(_outputDirBox.Text))
                    {
                        DirectoryInfo parent = Directory.GetParent(selected);
                        string parentPath = parent == null ? selected : parent.FullName;
                        _outputDirBox.Text = Path.Combine(parentPath, new DirectoryInfo(selected).Name + "_安装包");
                    }
                    RefreshExeList(null);
                    UpdatePreview();
                    UpdateSummary();
                }
            }
        }

        private void BrowseMainExe()
        {
            if (_busy) { return; }
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择要启动的主程序";
                dialog.Filter = "Windows 程序 (*.exe)|*.exe";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                string currentDir = _sourceDirBox.Text.Trim();
                if (Directory.Exists(currentDir))
                {
                    dialog.InitialDirectory = currentDir;
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    string selected = dialog.FileName;
                    string selectedDir = Path.GetDirectoryName(selected);
                    _sourceDirBox.Text = selectedDir;
                    if (string.IsNullOrWhiteSpace(_appNameBox.Text))
                    {
                        _appNameBox.Text = new DirectoryInfo(selectedDir).Name;
                    }
                    RefreshExeList(Path.GetFileName(selected));
                    UpdatePreview();
                    UpdateSummary();
                }
            }
        }

        private void BrowseOutputFolder()
        {
            if (_busy) { return; }
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择安装包的保存位置";
                dialog.ShowNewFolderButton = true;
                string current = _outputDirBox.Text.Trim();
                dialog.SelectedPath = GetExistingFolder(current, Path.GetDirectoryName(Application.ExecutablePath));
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _outputDirBox.Text = dialog.SelectedPath;
                    UpdatePreview();
                }
            }
        }

        private void BrowseIcon()
        {
            if (_busy) { return; }
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择安装器图标（.ico）";
                dialog.Filter = "图标文件 (*.ico)|*.ico";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                string current = _iconBox.Text.Trim();
                if (current.Length > 0 && File.Exists(current))
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(current);
                }
                else if (Directory.Exists(_sourceDirBox.Text.Trim()))
                {
                    dialog.InitialDirectory = _sourceDirBox.Text.Trim();
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _iconBox.Text = dialog.FileName;
                }
            }
        }

        private void BrowseExcludeFiles()
        {
            if (_busy) { return; }
            string source = _sourceDirBox.Text.Trim();
            if (source.Length == 0 || !Directory.Exists(source))
            {
                MessageBox.Show(this, "请先在“程序目录”里选择要打包的程序。", "还没有程序目录", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择要从安装包里排除的文件（可多选）";
                dialog.Filter = "所有文件 (*.*)|*.*";
                dialog.CheckFileExists = true;
                dialog.Multiselect = true;
                dialog.InitialDirectory = Path.GetFullPath(source);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                List<string> patterns = new List<string>();
                int skipped = 0;
                foreach (string file in dialog.FileNames)
                {
                    string full = Path.GetFullPath(file);
                    if (!BuildService.IsSameOrUnder(full, source))
                    {
                        skipped++;
                        continue;
                    }
                    patterns.Add(BuildService.MakeRelative(full, source));
                }
                AppendExclusionPatterns(patterns);
                if (skipped > 0)
                {
                    MessageBox.Show(this, "有 " + skipped + " 个所选文件不在程序目录内，已忽略。", "部分文件未添加", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void BrowseExcludeFolder()
        {
            if (_busy) { return; }
            string source = _sourceDirBox.Text.Trim();
            if (source.Length == 0 || !Directory.Exists(source))
            {
                MessageBox.Show(this, "请先在“程序目录”里选择要打包的程序。", "还没有程序目录", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择要从安装包中排除的子文件夹";
                dialog.ShowNewFolderButton = false;
                dialog.SelectedPath = Path.GetFullPath(source);
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                string selected = Path.GetFullPath(dialog.SelectedPath).TrimEnd('\\', '/');
                string sourceFull = Path.GetFullPath(source).TrimEnd('\\', '/');
                if (string.Equals(selected, sourceFull, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "不能排除整个程序目录（里面包含启动程序）。请选择程序目录里的子文件夹。", "不能排除根目录", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!BuildService.IsSameOrUnder(selected, source))
                {
                    MessageBox.Show(this, "只能排除程序目录内的子文件夹。", "文件夹不在程序目录内", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                AppendExclusionPatterns(new string[] { BuildService.MakeRelative(selected, source) });
            }
        }

        private void AppendExclusionPatterns(IEnumerable<string> newPatterns)
        {
            List<string> patterns = new List<string>();
            string existing = _customExcludesBox.Text.Replace('；', ';');
            foreach (string token in existing.Split(new char[] { ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string trimmed = token.Trim();
                if (trimmed.Length > 0)
                {
                    patterns.Add(trimmed);
                }
            }
            foreach (string newPattern in newPatterns)
            {
                string pattern = newPattern.Trim();
                if (pattern.Length == 0)
                {
                    continue;
                }
                bool alreadyPresent = false;
                foreach (string item in patterns)
                {
                    if (string.Equals(item, pattern, StringComparison.OrdinalIgnoreCase))
                    {
                        alreadyPresent = true;
                        break;
                    }
                }
                if (!alreadyPresent)
                {
                    patterns.Add(pattern);
                }
            }
            _customExcludesBox.Text = string.Join("; ", patterns.ToArray());
        }

        private static string GetExistingFolder(string requested, string fallback)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(requested))
                {
                    string full = Path.GetFullPath(requested.Trim());
                    if (Directory.Exists(full)) { return full; }
                    DirectoryInfo parent = Directory.GetParent(full);
                    if (parent != null && parent.Exists) { return parent.FullName; }
                }
            }
            catch
            {
            }
            if (!string.IsNullOrEmpty(fallback) && Directory.Exists(fallback))
            {
                return fallback;
            }
            return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        }

        private void UpdatePreview()
        {
            if (_outputPreview == null) { return; }
            BuilderSettings current = CollectSettings();
            string fileName = BuildService.GetOutputFileName(current);
            _outputPreview.Text = "将生成  " + fileName;
            string directory = _outputDirBox.Text.Trim();
            if (directory.Length == 0)
            {
                _tips.SetToolTip(_outputPreview, "请先选择保存位置");
            }
            else
            {
                try
                {
                    _tips.SetToolTip(_outputPreview, Path.Combine(Path.GetFullPath(directory), fileName));
                }
                catch
                {
                    _tips.SetToolTip(_outputPreview, directory);
                }
            }
        }

        private void UpdateSummary()
        {
            if (_summaryLabel == null) { return; }
            string source = _sourceDirBox.Text.Trim();
            if (source.Length == 0)
            {
                _summaryLabel.Text = "请选择程序目录。";
                _summaryLabel.ForeColor = MutedColor;
                return;
            }
            try
            {
                PayloadSummary summary = BuildService.ScanPayload(source, _excludeCheck.Checked, _customExcludesBox.Text);
                if (summary.FileCount == 0)
                {
                    _summaryLabel.Text = "没有可打包的文件，请检查自定义排除规则。";
                    _summaryLabel.ForeColor = ErrorColor;
                    return;
                }
                string text = string.Format("已检测：{0} 个文件，约 {1}，将全部打包。", summary.FileCount, BuildService.FormatBytes(summary.TotalBytes));
                if (summary.ExcludedDirectories > 0)
                {
                    text += string.Format(" 已排除 {0} 个调试目录。", summary.ExcludedDirectories);
                }
                if (summary.CustomExcludedFiles > 0)
                {
                    text += string.Format(" 自定义排除了 {0} 个文件。", summary.CustomExcludedFiles);
                }
                _summaryLabel.Text = text;
                _summaryLabel.ForeColor = SuccessColor;
            }
            catch (Exception ex)
            {
                _summaryLabel.Text = "无法预览：" + ex.Message;
                _summaryLabel.ForeColor = ErrorColor;
            }
        }

        private BuilderSettings CollectSettings()
        {
            BuilderSettings current = new BuilderSettings();
            current.AppName = _appNameBox.Text.Trim();
            current.AppVersion = _versionBox.Text.Trim();
            current.Publisher = _publisherBox.Text.Trim();
            current.Copyright = _copyrightBox.Text.Trim();
            current.SourceDir = _sourceDirBox.Text.Trim();
            current.MainExe = _exeBox.Text.Trim();
            current.OutputDir = _outputDirBox.Text.Trim();
            current.IconPath = _iconBox.Text.Trim();
            current.IsccPath = _settings.IsccPath;
            current.AppId = _settings.AppId;
            current.DesktopShortcut = _desktopCheck.Checked;
            current.LaunchAfterInstall = _launchCheck.Checked;
            current.RequireAdmin = _adminCheck.Checked;
            current.ExcludeDoNotShip = _excludeCheck.Checked;
            current.CustomExcludes = _customExcludesBox.Text.Trim();
            return current;
        }

        private void SaveSettingsFromUi()
        {
            _settings = CollectSettings();
            _settings.Save(_settingsPath);
        }

        private void SaveSettingsQuietly()
        {
            try
            {
                SaveSettingsFromUi();
            }
            catch
            {
            }
        }

        private void SetStatus(string text, Color color)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = color;
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            _card1.Enabled = !busy;
            _card2.Enabled = !busy;
            _card3.Enabled = !busy;
            _btnNewProject.Enabled = !busy;
            _btnGetInno.Enabled = !busy;
            _btnBuild.Enabled = !busy;
            _btnBuild.Text = busy ? "正在打包…" : "一键打包";
            _btnBuild.BackColor = busy ? Color.FromArgb(137, 164, 155) : AccentColor;
            _btnBuild.Cursor = busy ? Cursors.WaitCursor : Cursors.Hand;
            _progress.Style = busy ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            if (!busy)
            {
                _progress.Value = 0;
            }
            UseWaitCursor = busy;
        }

        private void RefreshInnoSetupButton()
        {
            if (_btnGetInno == null) { return; }
            string path = null;
            try
            {
                path = BuildService.FindIscc(_settings, Application.StartupPath);
            }
            catch
            {
            }
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                _btnGetInno.Text = "Inno Setup 已就绪";
                _btnGetInno.ForeColor = SuccessColor;
                _tips.SetToolTip(_btnGetInno, "已检测到 Inno Setup：\r\n" + path + "\r\n\r\n点击可查看状态、重新检测或选择本地编译器。");
            }
            else
            {
                _btnGetInno.Text = "获取 Inno Setup";
                _btnGetInno.ForeColor = TextColor;
                _tips.SetToolTip(_btnGetInno, "未检测到 Inno Setup。点击下载官方编译器并校验，或选择本地已有的 ISCC.exe。");
            }
        }

        private void ConfigureInnoSetup()
        {
            if (_busy) { return; }
            using (InnoSetupDialog dialog = new InnoSetupDialog(_settings, Application.StartupPath))
            {
                DialogResult result = dialog.ShowDialog(this);
                if (!string.IsNullOrEmpty(dialog.SelectedIsccPath))
                {
                    BuilderSettings current = CollectSettings();
                    current.IsccPath = dialog.SelectedIsccPath;
                    _settings = current;
                    try
                    {
                        current.Save(_settingsPath);
                        SetStatus("Inno Setup 已就绪：" + dialog.SelectedIsccPath, SuccessColor);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "无法保存 Inno Setup 路径设置：" + ex.Message + "\r\n\r\n已应用到本次运行，但下次启动可能需要重新选择。", "保存设置失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        SetStatus("Inno Setup 已就绪：" + dialog.SelectedIsccPath, SuccessColor);
                    }
                }
                else if (result == DialogResult.OK && !string.IsNullOrEmpty(dialog.DetectedIsccPath))
                {
                    SetStatus("Inno Setup 已就绪：" + dialog.DetectedIsccPath, SuccessColor);
                }
            }
            RefreshInnoSetupButton();
        }

        private void StartBuild()
        {
            if (_busy)
            {
                return;
            }
            BuilderSettings input = CollectSettings();
            try
            {
                BuildService.ResolveInputs(input);
            }
            catch (Exception ex)
            {
                SetStatus("请检查填写内容：" + ex.Message, ErrorColor);
                MessageBox.Show(this, ex.Message, "请检查填写内容", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                input.Save(_settingsPath);
                _settings = input;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法保存设置：" + ex.Message, "保存设置失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _lastOutputPath = "";
            SetBusy(true);
            SetStatus("正在打包，请稍候…（通常约 10～30 秒）", HeaderColor);

            string appDir = Application.StartupPath;
            string workDir = Path.Combine(appDir, "_work");
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                BuilderSettings buildSettings = (BuilderSettings)e.Argument;
                try
                {
                    e.Result = BuildService.Build(buildSettings, workDir, appDir, false);
                }
                catch (Exception ex)
                {
                    BuildResult failed = new BuildResult();
                    failed.Success = false;
                    failed.Message = ex.Message;
                    e.Result = failed;
                }
            };
            worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
            {
                _worker = null;
                SetBusy(false);
                if (e.Error != null)
                {
                    SetStatus("打包失败：" + e.Error.Message, ErrorColor);
                    MessageBox.Show(this, "打包失败：\r\n\r\n" + e.Error.Message, "打包失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                BuildResult result = e.Result as BuildResult;
                if (result == null)
                {
                    SetStatus("打包失败：未知原因，请查看日志。", ErrorColor);
                    return;
                }
                if (result.Success)
                {
                    _lastOutputPath = result.OutputPath;
                    _progress.Value = 100;
                    SetStatus("打包成功：" + result.OutputPath, SuccessColor);
                    string message = "安装包已生成！\r\n\r\n" +
                        "文件：" + result.OutputPath + "\r\n" +
                        "大小：" + BuildService.FormatBytes(result.SizeBytes) + "（" + result.SizeBytes.ToString() + " 字节）\r\n" +
                        "SHA-256：\r\n" + result.Sha256 + "\r\n\r\n" +
                        "可以点击“打开输出文件夹”查看。";
                    MessageBox.Show(this, message, "打包成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    SetStatus("打包失败：" + result.Message + "  可以点击“查看打包日志”排查。", ErrorColor);
                    MessageBox.Show(this, "打包失败：\r\n\r\n" + result.Message + "\r\n\r\n请点击“查看打包日志”查看详细原因。", "打包失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            _worker = worker;
            worker.RunWorkerAsync(input);
        }

        private void OpenOutputFolder()
        {
            BuilderSettings current = CollectSettings();
            try
            {
                if (_lastOutputPath.Length > 0 && File.Exists(_lastOutputPath))
                {
                    Process.Start("explorer.exe", "/select,\"" + _lastOutputPath + "\"");
                    return;
                }
                string dir = current.OutputDir;
                if (dir.Length == 0 || !Directory.Exists(dir))
                {
                    MessageBox.Show(this, "输出目录还不存在。请先点击“一键打包”，生成后就能在这里打开。", "还没有安装包", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开输出文件夹：" + ex.Message, "打开失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ViewBuildLog()
        {
            string logPath = Path.Combine(Application.StartupPath, "_work", "last-build.log");
            if (!File.Exists(logPath))
            {
                MessageBox.Show(this, "还没有打包日志。先点击一次“一键打包”后，这里会显示编译详情。", "暂无日志", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                Process.Start("notepad.exe", "\"" + logPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开日志：" + ex.Message + "\r\n\r\n日志位置：" + logPath, "打开失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void NewProject()
        {
            if (_busy)
            {
                return;
            }
            DialogResult answer = MessageBox.Show(
                this,
                "将清空当前表单，并为另一款程序生成新的应用 ID（避免和已有程序共用卸载信息）。\r\n\r\n是否继续？",
                "新建另一个程序",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            BuilderSettings blank = BuilderSettings.CreateDefault();
            blank.AppId = BuilderSettings.NewAppId();
            blank.AppName = "";
            blank.AppVersion = "1.0.0";
            blank.Publisher = "";
            blank.Copyright = "";
            blank.SourceDir = "";
            blank.MainExe = "";
            blank.OutputDir = "";
            blank.IconPath = "";
            blank.IsccPath = _settings.IsccPath;
            blank.DesktopShortcut = true;
            blank.LaunchAfterInstall = true;
            blank.RequireAdmin = false;
            blank.ExcludeDoNotShip = true;
            blank.CustomExcludes = "";
            _settings = blank;
            _lastOutputPath = "";
            LoadSettingsToUi();
            SaveSettingsQuietly();
            SetStatus("已新建空白项目。请先点击“选择文件夹…”指定要打包的程序。", HeaderColor);
            _sourceDirBox.Focus();
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_busy)
            {
                e.Cancel = true;
                MessageBox.Show(this, "正在打包，请等它完成后再关闭窗口。", "正在打包", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (_persistSettingsOnClose)
            {
                SaveSettingsQuietly();
            }
        }
    }
}
