using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using Microsoft.Win32;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace OneClickPackager
{
    public class PayloadSummary
    {
        public int FileCount;
        public long TotalBytes;
        public int ExcludedDirectories;
        public int CustomExcludedFiles;
    }

    public class BuildResult
    {
        public bool Success;
        public string Message = "";
        public string OutputPath = "";
        public string OutputFileName = "";
        public long SizeBytes;
        public string Sha256 = "";
        public string ScriptPath = "";
        public string LogPath = "";
    }

    public class ResolvedInputs
    {
        public string SourceDir;
        public string MainExeFull;
        public string MainExeRelative;
        public string OutputDir;
        public string OutputBaseName;
        public string OutputPath;
        public string VersionFourPart;
        public string AppId;
    }

    public static class BuildService
    {
        private class ExcludeRule
        {
            public Regex Pattern;
            public bool Anchored;
            public string Original;
        }

        public static string GetOutputBaseName(string appName, string version)
        {
            string app = MakeSafeStem(appName, "MyApp");
            string ver = MakeSafeStem(version, "1.0.0");
            return app + "_Setup_" + ver;
        }

        public static string GetOutputFileName(BuilderSettings settings)
        {
            return GetOutputBaseName(settings.AppName, settings.AppVersion) + ".exe";
        }

        public static PayloadSummary ScanPayload(string sourceDir, bool excludeDoNotShip)
        {
            return ScanPayload(sourceDir, excludeDoNotShip, "");
        }

        public static PayloadSummary ScanPayload(string sourceDir, bool excludeDoNotShip, string customExcludes)
        {
            PayloadSummary summary;
            CollectIncludedFiles(sourceDir, excludeDoNotShip, customExcludes, out summary);
            return summary;
        }

        private static List<FileInfo> CollectIncludedFiles(string sourceDir, bool excludeDoNotShip, string customExcludes, out PayloadSummary summary)
        {
            if (string.IsNullOrWhiteSpace(sourceDir))
            {
                throw new ApplicationException("请先选择程序目录。");
            }
            if (!Directory.Exists(sourceDir))
            {
                throw new ApplicationException("程序目录不存在：" + sourceDir);
            }

            DirectoryInfo root = new DirectoryInfo(Path.GetFullPath(sourceDir));
            string rootPath = root.FullName.TrimEnd('\\', '/');
            List<ExcludeRule> rules = ParseExcludeRules(customExcludes);
            HashSet<string> debugDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<FileInfo> included = new List<FileInfo>();
            summary = new PayloadSummary();

            FileInfo[] allFiles = root.GetFiles("*", SearchOption.AllDirectories);
            foreach (FileInfo file in allFiles)
            {
                string relative = file.FullName.Substring(rootPath.Length + 1);
                if (excludeDoNotShip && HasDoNotShipAncestor(relative, debugDirectories))
                {
                    continue;
                }
                if (IsCustomExcluded(relative, rules))
                {
                    summary.CustomExcludedFiles++;
                    continue;
                }
                included.Add(file);
                summary.FileCount++;
                summary.TotalBytes += file.Length;
            }
            summary.ExcludedDirectories = debugDirectories.Count;
            included.Sort(delegate(FileInfo a, FileInfo b)
            {
                return string.Compare(MakeRelative(a.FullName, rootPath), MakeRelative(b.FullName, rootPath), StringComparison.OrdinalIgnoreCase);
            });
            return included;
        }

        public static ResolvedInputs ResolveInputs(BuilderSettings settings)
        {
            if (settings == null)
            {
                throw new ApplicationException("配置为空。");
            }

            string appName = CleanValue(settings.AppName);
            RequireText("应用名称", appName, 80, true);
            ValidateFilenameText("应用名称", appName);

            string version = CleanValue(settings.AppVersion);
            RequireText("版本号", version, 30, true);
            string fourPartVersion = ToFourPartVersion(version);

            ValidateText("发布者", settings.Publisher, 160, false);
            ValidateText("版权", settings.Copyright, 240, false);

            string appId = CleanValue(settings.AppId);
            Guid parsedId;
            if (appId.Length < 3 || appId[0] != '{' || appId[appId.Length - 1] != '}' ||
                !Guid.TryParse(appId.Substring(1, appId.Length - 2), out parsedId))
            {
                throw new ApplicationException("应用 ID 无效。请点击“新建项目”生成新的应用 ID。");
            }

            string sourceRaw = CleanValue(settings.SourceDir);
            RequireText("程序目录", sourceRaw, 2048, true);
            string sourceDir = Path.GetFullPath(sourceRaw);
            if (sourceDir.Length > Path.GetPathRoot(sourceDir).Length)
            {
                sourceDir = sourceDir.TrimEnd('\\', '/');
            }
            if (!Directory.Exists(sourceDir))
            {
                throw new ApplicationException("程序目录不存在：" + sourceDir);
            }
            ValidatePathCharacters("程序目录", sourceDir);

            string exeRaw = CleanValue(settings.MainExe);
            RequireText("启动程序", exeRaw, 2048, true);
            string exeFull = Path.IsPathRooted(exeRaw)
                ? Path.GetFullPath(exeRaw)
                : Path.GetFullPath(Path.Combine(sourceDir, exeRaw.Replace('/', '\\')));
            if (!IsSameOrUnder(exeFull, sourceDir))
            {
                throw new ApplicationException("启动程序必须位于程序目录内。");
            }
            if (!File.Exists(exeFull))
            {
                throw new ApplicationException("找不到启动程序：" + exeFull);
            }
            if (!string.Equals(Path.GetExtension(exeFull), ".exe", StringComparison.OrdinalIgnoreCase))
            {
                throw new ApplicationException("启动程序必须是 .exe 文件。");
            }
            ValidatePathCharacters("启动程序路径", exeFull);
            string mainRelative = MakeRelative(exeFull, sourceDir);
            if (!string.IsNullOrEmpty(settings.CustomExcludes) && settings.CustomExcludes.Length > 4000)
            {
                throw new ApplicationException("自定义排除内容太长，请控制在 4000 个字符以内。");
            }
            List<ExcludeRule> excludeRules = ParseExcludeRules(settings.CustomExcludes);
            if ((settings.ExcludeDoNotShip && HasDoNotShipAncestor(mainRelative, null)) || IsCustomExcluded(mainRelative, excludeRules))
            {
                throw new ApplicationException("启动程序“" + mainRelative + "”被排除规则排除了。不能排除启动程序，请修改自定义排除。");
            }
            PayloadSummary scanSummary;
            List<FileInfo> includedFiles = CollectIncludedFiles(sourceDir, settings.ExcludeDoNotShip, settings.CustomExcludes, out scanSummary);
            if (includedFiles.Count == 0)
            {
                throw new ApplicationException("自定义排除后没有剩余可打包的文件，请放宽排除规则。");
            }

            string outputRaw = CleanValue(settings.OutputDir);
            RequireText("安装包保存目录", outputRaw, 2048, true);
            string outputDir = Path.GetFullPath(outputRaw);
            if (outputDir.Length > Path.GetPathRoot(outputDir).Length)
            {
                outputDir = outputDir.TrimEnd('\\', '/');
            }
            ValidatePathCharacters("安装包保存目录", outputDir);
            if (File.Exists(outputDir))
            {
                throw new ApplicationException("保存目录路径被一个同名文件占用：" + outputDir);
            }
            if (IsSameOrUnder(outputDir, sourceDir))
            {
                throw new ApplicationException("安装包保存目录不能位于程序目录内，否则会把安装包自身也打进去。请换到程序目录之外。");
            }

            string iconRaw = CleanValue(settings.IconPath);
            if (iconRaw.Length > 0)
            {
                string iconFull = Path.GetFullPath(iconRaw);
                ValidatePathCharacters("安装器图标路径", iconFull);
                if (!File.Exists(iconFull))
                {
                    throw new ApplicationException("找不到安装器图标：" + iconFull);
                }
                if (!string.Equals(Path.GetExtension(iconFull), ".ico", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ApplicationException("安装器图标必须是 .ico 文件。");
                }
            }

            ResolvedInputs result = new ResolvedInputs();
            result.SourceDir = sourceDir;
            result.MainExeFull = exeFull;
            result.MainExeRelative = mainRelative;
            result.OutputDir = outputDir;
            result.OutputBaseName = GetOutputBaseName(appName, version);
            result.OutputPath = Path.Combine(outputDir, result.OutputBaseName + ".exe");
            result.VersionFourPart = fourPartVersion;
            result.AppId = appId.ToUpperInvariant();
            return result;
        }

        public static BuildResult Build(BuilderSettings settings, string workDir, string appDir, bool payloadTest)
        {
            BuildResult result = new BuildResult();
            string logPath = Path.Combine(workDir, "last-build.log");
            StringBuilder log = new StringBuilder();
            result.LogPath = logPath;

            try
            {
                Directory.CreateDirectory(workDir);
                log.AppendLine("Inno Setup Desktop - 构建日志");
                log.AppendLine("时间：" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                log.AppendLine("模式：" + (payloadTest ? "测试载荷（省略快捷方式及卸载注册表）" : "正式安装包"));
                log.AppendLine("");

                ResolvedInputs inputs = ResolveInputs(settings);
                string iscc = FindIscc(settings, appDir);
                log.AppendLine("ISCC：" + iscc);
                log.AppendLine("程序目录：" + inputs.SourceDir);
                log.AppendLine("启动程序：" + inputs.MainExeRelative);
                log.AppendLine("应用名称：" + CleanValue(settings.AppName));
                log.AppendLine("版本号：" + CleanValue(settings.AppVersion));
                if (!string.IsNullOrWhiteSpace(settings.CustomExcludes))
                {
                    log.AppendLine("自定义排除：" + CleanValue(settings.CustomExcludes));
                }
                log.AppendLine("输出文件：" + inputs.OutputPath);
                log.AppendLine("");

                Directory.CreateDirectory(inputs.OutputDir);
                string iconPath = PrepareIcon(settings, workDir, inputs.MainExeFull, log);
                string scriptPath = Path.Combine(workDir, "generated.iss");
                string script = GenerateInstallerScript(settings, inputs, iconPath, payloadTest);
                File.WriteAllText(scriptPath, script, new UTF8Encoding(true));
                result.ScriptPath = scriptPath;
                log.AppendLine("已生成安装脚本：" + scriptPath);
                log.AppendLine("正在调用 Inno Setup 编译器...");
                log.AppendLine("");

                ProcessStartInfo startInfo = new ProcessStartInfo();
                startInfo.FileName = iscc;
                startInfo.Arguments = "--quiet-progress \"" + scriptPath + "\"";
                startInfo.WorkingDirectory = Path.GetDirectoryName(iscc);
                startInfo.UseShellExecute = false;
                startInfo.CreateNoWindow = true;
                startInfo.RedirectStandardOutput = true;
                startInfo.RedirectStandardError = true;
                startInfo.StandardOutputEncoding = Encoding.Default;
                startInfo.StandardErrorEncoding = Encoding.Default;

                object gate = new object();
                using (Process process = new Process())
                {
                    process.StartInfo = startInfo;
                    process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data != null)
                        {
                            lock (gate) { log.AppendLine(e.Data); }
                        }
                    };
                    process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (e.Data != null)
                        {
                            lock (gate) { log.AppendLine(e.Data); }
                        }
                    };
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                    process.WaitForExit();
                    process.WaitForExit();

                    log.AppendLine("");
                    log.AppendLine("ISCC 退出码：" + process.ExitCode);
                    if (process.ExitCode != 0)
                    {
                        throw new ApplicationException("Inno Setup 编译失败（退出码 " + process.ExitCode + "）。请查看打包日志。");
                    }
                }

                if (!File.Exists(inputs.OutputPath))
                {
                    throw new ApplicationException("编译器已结束，但没有找到预期输出：" + inputs.OutputPath);
                }

                FileInfo outputInfo = new FileInfo(inputs.OutputPath);
                result.Success = true;
                result.OutputPath = inputs.OutputPath;
                result.OutputFileName = outputInfo.Name;
                result.SizeBytes = outputInfo.Length;
                result.Sha256 = ComputeSha256(inputs.OutputPath);
                log.AppendLine("");
                log.AppendLine("构建成功");
                log.AppendLine("文件大小：" + result.SizeBytes.ToString(CultureInfo.InvariantCulture) + " 字节");
                log.AppendLine("SHA-256：" + result.Sha256);
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Message = ex.Message;
                log.AppendLine("");
                log.AppendLine("构建失败：" + ex.Message);
            }

            try
            {
                File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(true));
            }
            catch
            {
            }
            return result;
        }

        public static string GenerateInstallerScript(BuilderSettings settings, ResolvedInputs inputs, string iconPath, bool payloadTest)
        {
            string appName = CleanValue(settings.AppName);
            string version = CleanValue(settings.AppVersion);
            string publisher = CleanValue(settings.Publisher);
            string copyright = CleanValue(settings.Copyright);
            string mainExe = inputs.MainExeRelative;
            StringBuilder sb = new StringBuilder();

            sb.AppendLine("; Generated by Inno Setup Desktop");
            sb.AppendLine("; This file is regenerated on every build.");
            sb.AppendLine("[Setup]");
            sb.AppendLine("AppId={" + inputs.AppId);
            sb.AppendLine("AppName=" + appName);
            sb.AppendLine("AppVersion=" + version);
            sb.AppendLine("AppVerName=" + appName + " " + version);
            if (publisher.Length > 0)
            {
                sb.AppendLine("AppPublisher=" + publisher);
            }
            if (copyright.Length > 0)
            {
                sb.AppendLine("AppCopyright=" + copyright);
            }
            sb.AppendLine("VersionInfoVersion=" + inputs.VersionFourPart);
            sb.AppendLine("VersionInfoProductVersion=" + inputs.VersionFourPart);
            sb.AppendLine("VersionInfoProductTextVersion=" + version);
            sb.AppendLine("VersionInfoDescription=" + appName + " Setup");
            sb.AppendLine("VersionInfoProductName=" + appName);
            if (publisher.Length > 0)
            {
                sb.AppendLine("VersionInfoCompany=" + publisher);
            }
            sb.AppendLine("DefaultDirName={autopf}\\" + appName);
            sb.AppendLine("DefaultGroupName=" + appName);
            sb.AppendLine("DisableProgramGroupPage=yes");
            if (settings.RequireAdmin)
            {
                sb.AppendLine("PrivilegesRequired=admin");
            }
            else
            {
                sb.AppendLine("PrivilegesRequired=lowest");
                sb.AppendLine("PrivilegesRequiredOverridesAllowed=dialog");
            }
            sb.AppendLine("ArchitecturesAllowed=x64compatible");
            sb.AppendLine("ArchitecturesInstallIn64BitMode=x64compatible");
            sb.AppendLine("OutputDir=" + InnoEscape(inputs.OutputDir));
            sb.AppendLine("OutputBaseFilename=" + inputs.OutputBaseName);
            if (!string.IsNullOrEmpty(iconPath))
            {
                sb.AppendLine("SetupIconFile=" + InnoEscape(iconPath));
            }
            sb.AppendLine("UninstallDisplayIcon={app}\\" + mainExe);
            sb.AppendLine("Compression=lzma2/max");
            sb.AppendLine("SolidCompression=yes");
            sb.AppendLine("WizardStyle=modern");
            sb.AppendLine("AllowNoIcons=yes");
            if (payloadTest)
            {
                sb.AppendLine("CreateUninstallRegKey=no");
            }
            sb.AppendLine();
            sb.AppendLine("[Languages]");
            sb.AppendLine("Name: \"chinesesimplified\"; MessagesFile: \"compiler:Languages\\ChineseSimplified.isl\"");
            sb.AppendLine("Name: \"english\"; MessagesFile: \"compiler:Default.isl\"");
            sb.AppendLine();

            if (settings.DesktopShortcut && !payloadTest)
            {
                sb.AppendLine("[Tasks]");
                sb.AppendLine("Name: \"desktopicon\"; Description: \"{cm:CreateDesktopIcon}\"; GroupDescription: \"{cm:AdditionalIcons}\"");
                sb.AppendLine();
            }

            sb.AppendLine("[Files]");
            PayloadSummary includedSummary;
            List<FileInfo> includedFiles = CollectIncludedFiles(inputs.SourceDir, settings.ExcludeDoNotShip, settings.CustomExcludes, out includedSummary);
            foreach (FileInfo file in includedFiles)
            {
                string relative = MakeRelative(file.FullName, inputs.SourceDir);
                string relativeDirectory = Path.GetDirectoryName(relative);
                string destination = "{app}";
                if (!string.IsNullOrEmpty(relativeDirectory))
                {
                    destination += "\\" + InnoEscape(relativeDirectory);
                }
                sb.AppendLine("Source: \"" + InnoEscape(file.FullName) + "\"; DestDir: \"" + destination + "\"; Flags: ignoreversion");
            }
            sb.AppendLine();

            if (!payloadTest)
            {
                sb.AppendLine("[Icons]");
                sb.AppendLine("Name: \"{autoprograms}\\" + appName + "\"; Filename: \"{app}\\" + mainExe + "\"; WorkingDir: \"{app}\"");
                if (settings.DesktopShortcut)
                {
                    sb.AppendLine("Name: \"{autodesktop}\\" + appName + "\"; Filename: \"{app}\\" + mainExe + "\"; WorkingDir: \"{app}\"; Tasks: desktopicon");
                }
                sb.AppendLine();

                if (settings.LaunchAfterInstall)
                {
                    string safeLaunchName = appName.Replace(",", " ");
                    sb.AppendLine("[Run]");
                    sb.AppendLine("Filename: \"{app}\\" + mainExe + "\"; Description: \"{cm:LaunchProgram," + safeLaunchName + "}\"; Flags: nowait postinstall skipifsilent");
                }
            }

            return sb.ToString();
        }

        public static string FindIscc(BuilderSettings settings, string appDir)
        {
            string configured = CleanValue(settings.IsccPath);
            if (configured.Length > 0)
            {
                string full = Path.GetFullPath(configured);
                if (File.Exists(full))
                {
                    return full;
                }
                throw new ApplicationException("配置的 ISCC.exe 路径不存在：" + full);
            }

            List<string> candidates = new List<string>();
            string[] names = new string[] { "InnoSetup_7.1.1", "InnoSetup", "InnoSetup7" };
            foreach (string name in names)
            {
                candidates.Add(Path.Combine(appDir, name, "ISCC.exe"));
            }
            DirectoryInfo parent = Directory.GetParent(appDir);
            if (parent != null)
            {
                foreach (string name in names)
                {
                    candidates.Add(Path.Combine(parent.FullName, name, "ISCC.exe"));
                }
            }
            string[] installRoots = new string[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
            };
            string[] installedFolderNames = new string[] { "Inno Setup 7", "Inno Setup 6", "Inno Setup" };
            foreach (string root in installRoots)
            {
                if (string.IsNullOrEmpty(root))
                {
                    continue;
                }
                foreach (string name in installedFolderNames)
                {
                    candidates.Add(Path.Combine(root, name, "ISCC.exe"));
                }
            }
            AddRegisteredInnoSetupCandidates(candidates);
            string env = Environment.GetEnvironmentVariable("INNO_SETUP_ISCC");
            if (!string.IsNullOrWhiteSpace(env))
            {
                candidates.Add(env);
            }
            string pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathEnv))
            {
                foreach (string part in pathEnv.Split(';'))
                {
                    if (!string.IsNullOrWhiteSpace(part))
                    {
                        candidates.Add(Path.Combine(part.Trim(), "ISCC.exe"));
                    }
                }
            }
            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }
            }
            throw new ApplicationException("找不到 Inno Setup 的 ISCC.exe。请先从 https://jrsoftware.org/isdl.php 安装 Inno Setup，或把绿色版 Inno Setup 放到本程序同目录（例如 InnoSetup_7.1.1\\ISCC.exe）。");
        }

        private static void AddRegisteredInnoSetupCandidates(List<string> candidates)
        {
            RegistryKey[] roots = new RegistryKey[] { Registry.CurrentUser, Registry.LocalMachine };
            string[] uninstallPaths = new string[]
            {
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall",
                @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            foreach (RegistryKey root in roots)
            {
                foreach (string uninstallPath in uninstallPaths)
                {
                    try
                    {
                        using (RegistryKey uninstall = root.OpenSubKey(uninstallPath))
                        {
                            if (uninstall == null)
                            {
                                continue;
                            }
                            foreach (string subKeyName in uninstall.GetSubKeyNames())
                            {
                                using (RegistryKey item = uninstall.OpenSubKey(subKeyName))
                                {
                                    if (item == null)
                                    {
                                        continue;
                                    }
                                    string displayName = item.GetValue("DisplayName") as string;
                                    if (displayName == null || !displayName.StartsWith("Inno Setup", StringComparison.OrdinalIgnoreCase))
                                    {
                                        continue;
                                    }
                                    string installLocation = item.GetValue("InstallLocation") as string;
                                    if (!string.IsNullOrWhiteSpace(installLocation))
                                    {
                                        candidates.Add(Path.Combine(installLocation.Trim(), "ISCC.exe"));
                                    }
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes >= 1024L * 1024L * 1024L)
            {
                return (bytes / 1073741824.0).ToString("0.00", CultureInfo.InvariantCulture) + " GiB";
            }
            if (bytes >= 1024L * 1024L)
            {
                return (bytes / 1048576.0).ToString("0.00", CultureInfo.InvariantCulture) + " MiB";
            }
            if (bytes >= 1024L)
            {
                return (bytes / 1024.0).ToString("0.0", CultureInfo.InvariantCulture) + " KiB";
            }
            return bytes.ToString(CultureInfo.InvariantCulture) + " 字节";
        }

        public static string ComputeSha256(string path)
        {
            using (FileStream stream = File.OpenRead(path))
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "");
            }
        }

        private static string PrepareIcon(BuilderSettings settings, string workDir, string mainExeFull, StringBuilder log)
        {
            string configured = CleanValue(settings.IconPath);
            if (configured.Length > 0)
            {
                string iconPath = Path.GetFullPath(configured);
                try
                {
                    using (Icon test = new Icon(iconPath))
                    {
                    }
                }
                catch (Exception ex)
                {
                    throw new ApplicationException("安装器图标不是有效的 .ico 文件：" + ex.Message);
                }
                log.AppendLine("使用自定义安装器图标：" + iconPath);
                return iconPath;
            }

            try
            {
                string autoIcon = Path.Combine(workDir, "auto-app.ico");
                using (Icon icon = Icon.ExtractAssociatedIcon(mainExeFull))
                {
                    if (icon != null)
                    {
                        using (FileStream fs = File.Create(autoIcon))
                        {
                            icon.Save(fs);
                        }
                        log.AppendLine("已自动从主程序提取安装器图标：" + autoIcon);
                        return autoIcon;
                    }
                }
            }
            catch (Exception ex)
            {
                log.AppendLine("未能自动提取主程序图标（将使用 Inno Setup 默认图标）：" + ex.Message);
            }
            return null;
        }

        private static bool IsDoNotShipDirectory(string name)
        {
            return name != null && name.EndsWith("_BurstDebugInformation_DoNotShip", StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasDoNotShipAncestor(string relativePath, HashSet<string> detectedDirectories)
        {
            string[] parts = relativePath.Split('\\');
            string current = "";
            for (int i = 0; i < parts.Length - 1; i++)
            {
                current = current.Length == 0 ? parts[i] : current + "\\" + parts[i];
                if (IsDoNotShipDirectory(parts[i]))
                {
                    if (detectedDirectories != null)
                    {
                        detectedDirectories.Add(current);
                    }
                    return true;
                }
            }
            return false;
        }

        private static List<ExcludeRule> ParseExcludeRules(string customExcludes)
        {
            List<ExcludeRule> rules = new List<ExcludeRule>();
            if (string.IsNullOrWhiteSpace(customExcludes))
            {
                return rules;
            }

            string normalized = customExcludes.Replace('；', ';');
            string[] tokens = normalized.Split(new char[] { ';', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            int index = 0;
            foreach (string token in tokens)
            {
                string raw = token.Trim();
                if (raw.Length == 0)
                {
                    continue;
                }
                index++;
                string pattern = raw.Replace('/', '\\').Trim();
                while (pattern.StartsWith(".\\", StringComparison.Ordinal))
                {
                    pattern = pattern.Substring(2);
                }
                pattern = pattern.TrimStart('\\').TrimEnd('\\');
                if (pattern.Length == 0)
                {
                    throw new ApplicationException("自定义排除第 " + index + " 条无效：不能排除整个程序目录。");
                }
                if (pattern.IndexOf(':') >= 0 || Path.IsPathRooted(pattern) || pattern.StartsWith("\\\\", StringComparison.Ordinal))
                {
                    throw new ApplicationException("自定义排除第 " + index + " 条无效：“" + raw + "”必须是相对于程序目录的路径或名称，不能是绝对路径。");
                }

                List<string> cleanParts = new List<string>();
                foreach (string part in pattern.Split('\\'))
                {
                    if (part.Length == 0)
                    {
                        continue;
                    }
                    if (part == "..")
                    {
                        throw new ApplicationException("自定义排除第 " + index + " 条无效：不能使用“..”跳出程序目录。");
                    }
                    if (part == ".")
                    {
                        continue;
                    }
                    cleanParts.Add(part);
                }
                if (cleanParts.Count == 0)
                {
                    throw new ApplicationException("自定义排除第 " + index + " 条无效。");
                }
                string cleanPattern = string.Join("\\", cleanParts.ToArray());
                ExcludeRule rule = new ExcludeRule();
                rule.Original = raw;
                rule.Anchored = cleanPattern.IndexOf('\\') >= 0;
                rule.Pattern = GlobToRegex(cleanPattern);
                rules.Add(rule);
            }
            return rules;
        }

        private static Regex GlobToRegex(string pattern)
        {
            StringBuilder sb = new StringBuilder("^");
            for (int i = 0; i < pattern.Length; i++)
            {
                char c = pattern[i];
                if (c == '*')
                {
                    if (i + 1 < pattern.Length && pattern[i + 1] == '*')
                    {
                        if (i + 2 < pattern.Length && pattern[i + 2] == '\\')
                        {
                            sb.Append("(?:.*\\\\)?");
                            i += 2;
                        }
                        else
                        {
                            sb.Append(".*");
                            i++;
                        }
                    }
                    else
                    {
                        sb.Append("[^\\\\]*");
                    }
                }
                else if (c == '?')
                {
                    sb.Append("[^\\\\]");
                }
                else
                {
                    sb.Append(Regex.Escape(c.ToString()));
                }
            }
            sb.Append("$");
            return new Regex(sb.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static bool IsCustomExcluded(string relativePath, List<ExcludeRule> rules)
        {
            if (rules.Count == 0)
            {
                return false;
            }
            string[] parts = relativePath.Split('\\');
            foreach (ExcludeRule rule in rules)
            {
                if (rule.Anchored)
                {
                    if (rule.Pattern.IsMatch(relativePath))
                    {
                        return true;
                    }
                    string prefix = "";
                    for (int i = 0; i < parts.Length - 1; i++)
                    {
                        prefix = prefix.Length == 0 ? parts[i] : prefix + "\\" + parts[i];
                        if (rule.Pattern.IsMatch(prefix))
                        {
                            return true;
                        }
                    }
                }
                else
                {
                    foreach (string part in parts)
                    {
                        if (rule.Pattern.IsMatch(part))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        private static string CleanValue(string value)
        {
            if (value == null)
            {
                return "";
            }
            return value.Trim();
        }

        private static void RequireText(string label, string value, int maxLength, bool required)
        {
            if (required && value.Length == 0)
            {
                throw new ApplicationException("请填写" + label + "。");
            }
            if (value.Length > maxLength)
            {
                throw new ApplicationException(label + "太长，请控制在 " + maxLength + " 个字符以内。");
            }
        }

        private static void ValidateText(string label, string value, int maxLength, bool required)
        {
            string text = CleanValue(value);
            RequireText(label, text, maxLength, required);
            if (text.IndexOfAny(new char[] { '\r', '\n', '"', '{', '}' }) >= 0)
            {
                throw new ApplicationException(label + "不能包含换行、双引号或大括号。");
            }
        }

        private static void ValidateFilenameText(string label, string value)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in value)
            {
                if (c == '{' || c == '}' || Array.IndexOf(invalid, c) >= 0)
                {
                    throw new ApplicationException(label + "不能包含文件或文件夹名称中的特殊字符。");
                }
            }
            if (value == "." || value == "..")
            {
                throw new ApplicationException(label + "无效。");
            }
        }

        private static void ValidatePathCharacters(string label, string path)
        {
            if (path.IndexOfAny(new char[] { '\r', '\n', '"', '{', '}' }) >= 0)
            {
                throw new ApplicationException(label + "不能包含换行、双引号或大括号。");
            }
        }

        private static string ToFourPartVersion(string version)
        {
            string[] parts = version.Split('.');
            if (parts.Length < 1 || parts.Length > 4)
            {
                throw new ApplicationException("版本号格式应为数字和点，例如 1.0.0 或 1.0.0.0。");
            }
            int[] numbers = new int[4];
            for (int i = 0; i < parts.Length; i++)
            {
                int number;
                if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out number) || number < 0 || number > 65535)
                {
                    throw new ApplicationException("版本号格式应为 0～65535 的数字和点，例如 1.0.0。");
                }
                numbers[i] = number;
            }
            return numbers[0] + "." + numbers[1] + "." + numbers[2] + "." + numbers[3];
        }

        private static string MakeSafeStem(string value, string fallback)
        {
            string input = CleanValue(value);
            StringBuilder sb = new StringBuilder();
            foreach (char c in input)
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_' || c == '.')
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('_');
                }
            }
            string result = sb.ToString().Trim('_', '.', '-');
            if (result.Length == 0)
            {
                return fallback;
            }
            if (result.Length > 80)
            {
                result = result.Substring(0, 80);
            }
            return result;
        }

        private static string InnoEscape(string value)
        {
            if (value == null)
            {
                return "";
            }
            return value.Replace("{", "{{").Replace("}", "}}");
        }

        public static string MakeRelative(string fullPath, string root)
        {
            string trimmedRoot = root.TrimEnd('\\', '/');
            if (fullPath.Length <= trimmedRoot.Length)
            {
                throw new ApplicationException("路径不在程序目录内。");
            }
            string relative = fullPath.Substring(trimmedRoot.Length).TrimStart('\\', '/');
            return relative.Replace('/', '\\');
        }

        public static bool IsSameOrUnder(string path, string directory)
        {
            string fullPath = Path.GetFullPath(path).TrimEnd('\\', '/');
            string fullDir = Path.GetFullPath(directory).TrimEnd('\\', '/');
            if (string.Equals(fullPath, fullDir, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            string prefix = fullDir + "\\";
            return fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }
    }
}
