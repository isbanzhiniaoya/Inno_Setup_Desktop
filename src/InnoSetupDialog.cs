using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Windows.Forms;

namespace OneClickPackager
{
    public class InnoSetupDialog : Form
    {
        private static readonly Color HeaderColor = Color.FromArgb(28, 55, 92);
        private static readonly Color WindowColor = Color.FromArgb(243, 246, 250);
        private static readonly Color TextColor = Color.FromArgb(31, 41, 55);
        private static readonly Color MutedColor = Color.FromArgb(100, 112, 128);
        private static readonly Color AccentColor = Color.FromArgb(15, 122, 96);
        private static readonly Color AccentHoverColor = Color.FromArgb(12, 103, 81);
        private static readonly Color SuccessColor = Color.FromArgb(11, 122, 83);
        private static readonly Color ErrorColor = Color.FromArgb(180, 35, 24);

        private readonly BuilderSettings _settings;
        private readonly string _appDir;
        private readonly string _downloadPath;
        private WebClient _webClient;
        private BackgroundWorker _verifyWorker;
        private System.Windows.Forms.Timer _pollTimer;
        private DateTime _installerStartedAt;
        private bool _closing;

        private Label _statusLabel;
        private Label _percentLabel;
        private Label _detailLabel;
        private ProgressBar _progress;
        private Button _downloadButton;
        private Button _localButton;
        private Button _websiteButton;
        private Button _recheckButton;
        private Button _closeButton;

        public string SelectedIsccPath { get; private set; }
        public string DetectedIsccPath { get; private set; }

        public InnoSetupDialog(BuilderSettings settings, string appDir)
        {
            _settings = settings;
            _appDir = appDir;
            _downloadPath = InnoSetupBootstrapper.GetCachePath();

            Text = "获取 Inno Setup";
            ClientSize = new Size(680, 350);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = WindowColor;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AutoScaleMode = AutoScaleMode.Dpi;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            BuildUi();
            Shown += delegate { RefreshDetection(false); };
            FormClosing += OnFormClosing;
            FormClosed += OnFormClosed;
        }

        private void BuildUi()
        {
            Panel header = new Panel();
            header.Location = new Point(0, 0);
            header.Size = new Size(680, 72);
            header.BackColor = HeaderColor;
            Controls.Add(header);

            Label title = new Label();
            title.Text = "获取 Inno Setup";
            title.Font = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold, GraphicsUnit.Point);
            title.ForeColor = Color.White;
            title.BackColor = Color.Transparent;
            title.AutoSize = false;
            title.Location = new Point(24, 8);
            title.Size = new Size(500, 32);
            title.TextAlign = ContentAlignment.MiddleLeft;
            header.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "官方安装器下载、安全校验与安装引导";
            subtitle.Font = new Font("Microsoft YaHei UI", 9.2F, FontStyle.Regular, GraphicsUnit.Point);
            subtitle.ForeColor = Color.FromArgb(208, 224, 240);
            subtitle.BackColor = Color.Transparent;
            subtitle.AutoSize = false;
            subtitle.Location = new Point(26, 43);
            subtitle.Size = new Size(500, 20);
            subtitle.TextAlign = ContentAlignment.MiddleLeft;
            header.Controls.Add(subtitle);

            Label intro = new Label();
            intro.Text = "Inno Setup Desktop 需要 Inno Setup 编译器才能生成安装包。\r\n可以在这里下载官方 Inno Setup 7.1.1 x64 安装程序（约 14.3 MB），校验通过后由你确认运行。";
            intro.Font = new Font("Microsoft YaHei UI", 9.2F, FontStyle.Regular, GraphicsUnit.Point);
            intro.ForeColor = TextColor;
            intro.BackColor = WindowColor;
            intro.AutoSize = false;
            intro.Location = new Point(24, 86);
            intro.Size = new Size(632, 48);
            intro.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(intro);

            _statusLabel = new Label();
            _statusLabel.Text = "正在检测 Inno Setup…";
            _statusLabel.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            _statusLabel.ForeColor = HeaderColor;
            _statusLabel.BackColor = WindowColor;
            _statusLabel.AutoSize = false;
            _statusLabel.Location = new Point(24, 141);
            _statusLabel.Size = new Size(632, 44);
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_statusLabel);

            _progress = new ProgressBar();
            _progress.Location = new Point(24, 191);
            _progress.Size = new Size(632, 18);
            _progress.Minimum = 0;
            _progress.Maximum = 100;
            _progress.Value = 0;
            _progress.Style = ProgressBarStyle.Continuous;
            Controls.Add(_progress);

            _percentLabel = new Label();
            _percentLabel.Text = "";
            _percentLabel.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            _percentLabel.ForeColor = MutedColor;
            _percentLabel.BackColor = WindowColor;
            _percentLabel.AutoSize = false;
            _percentLabel.Location = new Point(24, 213);
            _percentLabel.Size = new Size(632, 20);
            _percentLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(_percentLabel);

            _detailLabel = new Label();
            _detailLabel.Text = "官方地址：jrsoftware.org 发布的 GitHub Release，下载后会验证 SHA-256 和数字签名（Pyrsys B.V.）。";
            _detailLabel.Font = new Font("Microsoft YaHei UI", 8.3F, FontStyle.Regular, GraphicsUnit.Point);
            _detailLabel.ForeColor = MutedColor;
            _detailLabel.BackColor = WindowColor;
            _detailLabel.AutoSize = false;
            _detailLabel.Location = new Point(24, 239);
            _detailLabel.Size = new Size(632, 40);
            _detailLabel.TextAlign = ContentAlignment.TopLeft;
            Controls.Add(_detailLabel);

            _downloadButton = new Button();
            _downloadButton.Text = "下载并安装";
            _downloadButton.Location = new Point(24, 294);
            _downloadButton.Size = new Size(150, 38);
            _downloadButton.Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            _downloadButton.FlatStyle = FlatStyle.Flat;
            _downloadButton.FlatAppearance.BorderSize = 0;
            _downloadButton.FlatAppearance.MouseOverBackColor = AccentHoverColor;
            _downloadButton.FlatAppearance.MouseDownBackColor = AccentHoverColor;
            _downloadButton.BackColor = AccentColor;
            _downloadButton.ForeColor = Color.White;
            _downloadButton.Cursor = Cursors.Hand;
            _downloadButton.UseVisualStyleBackColor = false;
            _downloadButton.Click += delegate { OnDownloadClick(); };
            Controls.Add(_downloadButton);

            _localButton = CreateSecondaryButton("选择本地 ISCC.exe…", 182, 294, 185, 38);
            _localButton.Click += delegate { ChooseLocalIscc(); };
            Controls.Add(_localButton);

            _websiteButton = CreateSecondaryButton("打开官网", 375, 294, 100, 38);
            _websiteButton.Click += delegate { OpenOfficialDownloadPage(); };
            Controls.Add(_websiteButton);

            _recheckButton = CreateSecondaryButton("重新检测", 483, 294, 85, 38);
            _recheckButton.Click += delegate { Recheck(); };
            Controls.Add(_recheckButton);

            _closeButton = CreateSecondaryButton("关闭", 576, 294, 80, 38);
            _closeButton.Click += delegate { Close(); };
            Controls.Add(_closeButton);
        }

        private Button CreateSecondaryButton(string text, int x, int y, int width, int height)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, height);
            button.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            button.UseVisualStyleBackColor = true;
            button.Cursor = Cursors.Hand;
            return button;
        }

        private string TryDetect()
        {
            try
            {
                string path = BuildService.FindIscc(_settings, _appDir);
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    return path;
                }
            }
            catch
            {
            }
            return null;
        }

        private void RefreshDetection(bool closeOnFound)
        {
            string path = TryDetect();
            if (path != null)
            {
                DetectedIsccPath = path;
                SetStatus("已就绪：检测到 Inno Setup。\r\n" + path, SuccessColor);
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 100;
                _percentLabel.Text = "无需下载";
                _downloadButton.Text = "下载其他版本";
                _downloadButton.Enabled = true;
                _localButton.Enabled = true;
                _websiteButton.Enabled = true;
                _recheckButton.Enabled = true;
                _closeButton.Enabled = true;
                if (closeOnFound)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
                return;
            }
            if (closeOnFound)
            {
                SetStatus("仍未检测到 Inno Setup。请确认安装已完成，或直接选择本地 ISCC.exe。", ErrorColor);
                return;
            }
            SetStatus("未检测到 Inno Setup。请点击“下载并安装”，或选择本地已有的 ISCC.exe。", ErrorColor);
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Value = 0;
            _percentLabel.Text = "";
        }

        private void SetStatus(string text, Color color)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = color;
        }

        private void SetBusy(bool busy)
        {
            _downloadButton.Enabled = !busy;
            _localButton.Enabled = !busy;
            _websiteButton.Enabled = !busy;
            _recheckButton.Enabled = !busy;
            _closeButton.Enabled = !busy;
        }

        private void OnDownloadClick()
        {
            if (_webClient != null)
            {
                _downloadButton.Enabled = false;
                _downloadButton.Text = "正在取消…";
                _webClient.CancelAsync();
                return;
            }
            if (_verifyWorker != null && _verifyWorker.IsBusy)
            {
                return;
            }
            if (File.Exists(_downloadPath))
            {
                StartVerification();
                return;
            }
            StartDownload();
        }

        private void StartDownload()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_downloadPath));
                TryDelete(_downloadPath);
                ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
                WebClient client = new WebClient();
                client.Headers.Add("User-Agent", "InnoSetupDesktop/1.0.2");
                client.Proxy = WebRequest.GetSystemWebProxy();
                client.DownloadProgressChanged += OnDownloadProgress;
                client.DownloadFileCompleted += OnDownloadCompleted;
                _webClient = client;
                SetBusy(true);
                _downloadButton.Enabled = true;
                _downloadButton.Text = "取消下载";
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 0;
                _percentLabel.Text = "0%";
                _detailLabel.Text = "正在下载官方 Inno Setup 7.1.1 x64 安装器…";
                SetStatus("正在连接官方下载地址…", HeaderColor);
                client.DownloadFileAsync(new Uri(InnoSetupBootstrapper.DownloadUrl), _downloadPath);
            }
            catch (Exception ex)
            {
                if (_webClient != null) { _webClient.Dispose(); _webClient = null; }
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 0;
                _downloadButton.Text = "下载并安装";
                SetBusy(false);
                SetStatus("下载失败：" + ex.Message, ErrorColor);
            }
        }

        private void OnDownloadProgress(object sender, DownloadProgressChangedEventArgs e)
        {
            MethodInvoker apply = delegate
            {
                if (_webClient == null) { return; }
                if (e.ProgressPercentage >= 0 && e.ProgressPercentage <= 100)
                {
                    _progress.Style = ProgressBarStyle.Continuous;
                    _progress.Value = e.ProgressPercentage;
                }
                _percentLabel.Text = e.ProgressPercentage + "%   " + BuildService.FormatBytes(e.BytesReceived) +
                    (e.TotalBytesToReceive > 0 ? " / " + BuildService.FormatBytes(e.TotalBytesToReceive) : "");
                _detailLabel.Text = "正在从官方地址下载 Inno Setup 7.1.1 x64 安装器…";
            };
            if (InvokeRequired) { BeginInvoke(apply); } else { apply(); }
        }

        private void OnDownloadCompleted(object sender, AsyncCompletedEventArgs e)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<object, AsyncCompletedEventArgs>(OnDownloadCompleted), sender, e);
                return;
            }
            WebClient client = _webClient;
            _webClient = null;
            if (client != null) { client.Dispose(); }
            if (e.Cancelled)
            {
                TryDelete(_downloadPath);
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 0;
                _percentLabel.Text = "";
                _downloadButton.Text = "下载并安装";
                _detailLabel.Text = "官方地址：jrsoftware.org 发布的 GitHub Release，下载后会验证 SHA-256 和数字签名（Pyrsys B.V.）。";
                SetBusy(false);
                SetStatus("已取消下载。", MutedColor);
                return;
            }
            if (e.Error != null)
            {
                TryDelete(_downloadPath);
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 0;
                _percentLabel.Text = "";
                _downloadButton.Text = "下载并安装";
                _detailLabel.Text = "下载未完成。可以重试，或点击“打开官网”手动下载后选择本地 ISCC.exe。";
                SetBusy(false);
                SetStatus("下载失败：" + e.Error.Message, ErrorColor);
                return;
            }
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Value = 100;
            _percentLabel.Text = "100%";
            _detailLabel.Text = "下载完成，正在验证官方文件的 SHA-256 和数字签名…";
            StartVerification();
        }

        private void StartVerification()
        {
            SetBusy(true);
            _downloadButton.Text = "正在校验…";
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Value = Math.Min(100, _progress.Value);
            _detailLabel.Text = "正在验证官方文件的 SHA-256 和数字签名…";
            SetStatus("正在校验下载的安装器，请稍候…", HeaderColor);
            BackgroundWorker worker = new BackgroundWorker();
            worker.DoWork += delegate(object sender, DoWorkEventArgs e)
            {
                e.Result = InnoSetupBootstrapper.VerifyInstaller(_downloadPath);
            };
            worker.RunWorkerCompleted += OnVerificationCompleted;
            _verifyWorker = worker;
            worker.RunWorkerAsync();
        }

        private void OnVerificationCompleted(object sender, RunWorkerCompletedEventArgs e)
        {
            _verifyWorker = null;
            if (e.Error != null)
            {
                TryDelete(_downloadPath);
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 0;
                _percentLabel.Text = "";
                _downloadButton.Text = "下载并安装";
                _detailLabel.Text = "未通过校验的文件已被删除，不会运行。可以重试下载，或点击“打开官网”手动安装。";
                SetBusy(false);
                SetStatus("校验失败：" + e.Error.Message, ErrorColor);
                return;
            }
            string signer = e.Result as string;
            _progress.Style = ProgressBarStyle.Continuous;
            _progress.Value = 100;
            _percentLabel.Text = "校验通过";
            _detailLabel.Text = "官方安装器的 SHA-256 与预期一致，数字签名有效。";
            SetStatus("校验通过：SHA-256 与官方发布一致，数字签名有效。\r\n签名者：" + signer, SuccessColor);
            _downloadButton.Enabled = true;
            _downloadButton.Text = "重新下载/安装";
            _localButton.Enabled = true;
            _websiteButton.Enabled = true;
            _recheckButton.Enabled = true;
            _closeButton.Enabled = true;
            DialogResult answer = MessageBox.Show(
                this,
                "官方 Inno Setup 7.1.1 x64 安装程序已下载并通过校验。\r\n\r\n发布者签名：" + signer +
                "\r\n\r\n是否现在运行官方安装程序？\r\n安装过程中请按向导操作，完成后程序会自动重新检测。",
                "启动 Inno Setup 安装",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer == DialogResult.Yes)
            {
                LaunchInstaller();
            }
            else
            {
                _percentLabel.Text = "等待运行安装程序";
                SetStatus("已下载并通过校验。可稍后再次点击“下载并安装”使用缓存。", SuccessColor);
            }
        }

        private void LaunchInstaller()
        {
            try
            {
                Process.Start(_downloadPath);
                _installerStartedAt = DateTime.UtcNow;
                _progress.Style = ProgressBarStyle.Marquee;
                _percentLabel.Text = "等待 Inno Setup 安装完成…";
                _downloadButton.Enabled = false;
                _downloadButton.Text = "等待安装完成…";
                _localButton.Enabled = true;
                _websiteButton.Enabled = true;
                _recheckButton.Enabled = true;
                _closeButton.Enabled = true;
                _detailLabel.Text = "官方安装程序已启动。完成安装向导后，本窗口会自动检测；也可以点击“重新检测”。";
                SetStatus("已启动官方安装程序，请按向导完成安装。", HeaderColor);
                _pollTimer = new System.Windows.Forms.Timer();
                _pollTimer.Interval = 1500;
                _pollTimer.Tick += PollForInnoSetup;
                _pollTimer.Start();
            }
            catch (Exception ex)
            {
                _progress.Style = ProgressBarStyle.Continuous;
                _downloadButton.Enabled = true;
                _downloadButton.Text = "重新下载/安装";
                SetStatus("无法启动官方安装程序：" + ex.Message, ErrorColor);
            }
        }

        private void PollForInnoSetup(object sender, EventArgs e)
        {
            if (_closing) { return; }
            string path = TryDetect();
            if (path != null)
            {
                if (_pollTimer != null) { _pollTimer.Stop(); }
                DetectedIsccPath = path;
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Value = 100;
                _percentLabel.Text = "Inno Setup 已就绪";
                SetStatus("已检测到 Inno Setup，安装完成。", SuccessColor);
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            if ((DateTime.UtcNow - _installerStartedAt).TotalMinutes > 15.0)
            {
                if (_pollTimer != null) { _pollTimer.Stop(); }
                _progress.Style = ProgressBarStyle.Continuous;
                _downloadButton.Enabled = true;
                _downloadButton.Text = "重新下载/安装";
                SetStatus("还没有检测到 Inno Setup。请确认官方安装向导已完成，然后点击“重新检测”。", ErrorColor);
            }
        }

        private void Recheck()
        {
            if (_webClient != null || (_verifyWorker != null && _verifyWorker.IsBusy)) { return; }
            if (_pollTimer != null) { _pollTimer.Stop(); }
            RefreshDetection(true);
        }

        private void ChooseLocalIscc()
        {
            if (_webClient != null || (_verifyWorker != null && _verifyWorker.IsBusy)) { return; }
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 Inno Setup 的 ISCC.exe";
                dialog.Filter = "Inno Setup 编译器 (ISCC.exe)|ISCC.exe|程序 (*.exe)|*.exe";
                dialog.CheckFileExists = true;
                dialog.Multiselect = false;
                string saved = _settings == null ? "" : (_settings.IsccPath ?? "").Trim();
                if (saved.Length > 0 && File.Exists(saved))
                {
                    dialog.InitialDirectory = Path.GetDirectoryName(saved);
                }
                else
                {
                    dialog.InitialDirectory = _appDir;
                }
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                SelectedIsccPath = dialog.FileName;
                DetectedIsccPath = dialog.FileName;
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private void OpenOfficialDownloadPage()
        {
            try
            {
                Process.Start(InnoSetupBootstrapper.OfficialDownloadsUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "无法打开 Inno Setup 官网：" + ex.Message + "\r\n\r\n请手动访问：" + InnoSetupBootstrapper.OfficialDownloadsUrl, "打开网页失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) { File.Delete(path); } } catch { }
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_webClient != null || (_verifyWorker != null && _verifyWorker.IsBusy))
            {
                e.Cancel = true;
                MessageBox.Show(this, "正在下载或校验，请先点击“取消下载”或稍等片刻。", "请稍候", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            _closing = true;
            if (_pollTimer != null) { _pollTimer.Stop(); }
        }

        private void OnFormClosed(object sender, FormClosedEventArgs e)
        {
            if (_pollTimer != null) { _pollTimer.Dispose(); _pollTimer = null; }
            if (_webClient != null) { try { _webClient.CancelAsync(); } catch { } _webClient.Dispose(); _webClient = null; }
            if (_verifyWorker != null) { _verifyWorker.Dispose(); _verifyWorker = null; }
        }
    }
}
