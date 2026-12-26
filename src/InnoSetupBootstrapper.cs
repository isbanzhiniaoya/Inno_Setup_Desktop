using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace OneClickPackager
{
    public static class InnoSetupBootstrapper
    {
        public const string Version = "7.1.1";
        public const string OfficialDownloadsUrl = "https://jrsoftware.org/isdl.php";
        public const string DownloadUrl = "https://github.com/jrsoftware/issrc/releases/download/is-7_1_1/innosetup-7.1.1-x64.exe";
        public const string ExpectedSha256 = "8A5A6711C3766A6E5FB74F280BA0E3551E719CE94538D901FDBD1F8F9920B3F0";
        public const long ExpectedSize = 14336568;
        public const string ExpectedPublisher = "Pyrsys B.V.";

        public static string GetCachePath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "InnoSetupDesktop",
                "cache",
                "innosetup-7.1.1-x64.exe");
        }

        // Verifies the pinned official installer and returns its Authenticode signer subject.
        public static string VerifyInstaller(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                throw new ApplicationException("下载的安装器不存在：" + path);
            }
            FileInfo info = new FileInfo(path);
            if (info.Length != ExpectedSize)
            {
                throw new ApplicationException("安装器文件大小不符，可能下载不完整或文件已被替换。");
            }
            string actualHash = BuildService.ComputeSha256(path);
            if (!string.Equals(actualHash, ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new ApplicationException("安装器 SHA-256 与官方值不一致，已拒绝运行。");
            }
            string signer = CheckAuthenticodeSigner(path);
            if (signer.IndexOf(ExpectedPublisher, StringComparison.OrdinalIgnoreCase) < 0)
            {
                throw new ApplicationException("安装器数字签名的发布者不是 " + ExpectedPublisher + "。");
            }
            return signer;
        }

        private static string CheckAuthenticodeSigner(string path)
        {
            string escaped = path.Replace("'", "''");
            string script =
                "$ErrorActionPreference='Stop'; " +
                "try { " +
                "$s=Get-AuthenticodeSignature -LiteralPath '" + escaped + "'; " +
                "Write-Output ('STATUS=' + $s.Status.ToString()); " +
                "if($null -ne $s.SignerCertificate){ Write-Output ('SUBJECT=' + $s.SignerCertificate.Subject) } else { Write-Output 'SUBJECT=' } " +
                "} catch { Write-Output ('ERROR=' + $_.Exception.Message); exit 1 }";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            string powerShell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            if (!File.Exists(powerShell))
            {
                throw new ApplicationException("无法启动 Windows PowerShell 来校验数字签名。");
            }

            ProcessStartInfo startInfo = new ProcessStartInfo();
            startInfo.FileName = powerShell;
            startInfo.Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded;
            startInfo.UseShellExecute = false;
            startInfo.CreateNoWindow = true;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            string output;
            string error;
            int exitCode;
            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                process.Start();
                output = process.StandardOutput.ReadToEnd();
                error = process.StandardError.ReadToEnd();
                if (!process.WaitForExit(20000))
                {
                    try { process.Kill(); } catch { }
                    throw new ApplicationException("数字签名校验超时。");
                }
                exitCode = process.ExitCode;
            }
            if (exitCode != 0)
            {
                throw new ApplicationException("数字签名校验失败：" + (error + output).Trim());
            }

            string status = "";
            string subject = "";
            foreach (string line in output.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (line.StartsWith("STATUS=", StringComparison.Ordinal))
                {
                    status = line.Substring(7).Trim();
                }
                else if (line.StartsWith("SUBJECT=", StringComparison.Ordinal))
                {
                    subject = line.Substring(8).Trim();
                }
            }
            if (!string.Equals(status, "Valid", StringComparison.OrdinalIgnoreCase))
            {
                throw new ApplicationException("安装器数字签名状态无效：" + (status.Length == 0 ? "未知" : status));
            }
            if (subject.Length == 0)
            {
                throw new ApplicationException("无法读取安装器的签名发布者。");
            }
            return subject;
        }
    }
}
