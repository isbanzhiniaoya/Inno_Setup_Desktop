using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Inno Setup Desktop - 可视化便携打包工具")]
[assembly: AssemblyDescription("Inno Setup 可视化便携打包工具 · MITNC-1.1")]
[assembly: AssemblyProduct("Inno Setup Desktop")]
[assembly: AssemblyCompany("isbanzhiniaoya")]
[assembly: AssemblyCopyright("Copyright (c) 2026 isbanzhiniaoya. Licensed under MITNC-1.1.")]
[assembly: AssemblyVersion("1.0.2.0")]
[assembly: AssemblyFileVersion("1.0.2.0")]
[assembly: AssemblyInformationalVersion("1.0.2")]

namespace OneClickPackager
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool headlessBuild = false;
            bool payloadTest = false;
            string configPath = null;
            string screenshotPath = null;
            string dialogScreenshotPath = null;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--build")
                {
                    headlessBuild = true;
                }
                else if (args[i] == "--payload-test")
                {
                    payloadTest = true;
                }
                else if (args[i] == "--config" && i + 1 < args.Length)
                {
                    configPath = args[++i];
                }
                else if (args[i] == "--screenshot" && i + 1 < args.Length)
                {
                    screenshotPath = args[++i];
                }
                else if (args[i] == "--dialog-screenshot" && i + 1 < args.Length)
                {
                    dialogScreenshotPath = args[++i];
                }
            }

            string appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\', '/');
            if (string.IsNullOrEmpty(configPath))
            {
                configPath = Path.Combine(appDir, "settings.ini");
            }
            configPath = Path.GetFullPath(configPath);

            if (headlessBuild)
            {
                BuilderSettings settings = BuilderSettings.Load(configPath);
                BuildResult result = BuildService.Build(settings, Path.Combine(appDir, "_work"), appDir, payloadTest);
                return result.Success ? 0 : 1;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            if (!string.IsNullOrEmpty(screenshotPath))
            {
                using (BuilderForm form = new BuilderForm(configPath, false))
                {
                    form.StartPosition = FormStartPosition.Manual;
                    form.Location = new Point(40, 40);
                    form.Show();
                    form.Refresh();
                    Application.DoEvents();
                    Thread.Sleep(500);
                    Application.DoEvents();
                    using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(bitmap, new Rectangle(0, 0, form.Width, form.Height));
                        bitmap.Save(Path.GetFullPath(screenshotPath), ImageFormat.Png);
                    }
                    form.Close();
                }
                return 0;
            }

            if (!string.IsNullOrEmpty(dialogScreenshotPath))
            {
                BuilderSettings settings = BuilderSettings.Load(configPath);
                using (InnoSetupDialog dialog = new InnoSetupDialog(settings, appDir))
                {
                    dialog.StartPosition = FormStartPosition.Manual;
                    dialog.Location = new Point(40, 40);
                    dialog.Show();
                    dialog.Refresh();
                    Application.DoEvents();
                    Thread.Sleep(500);
                    Application.DoEvents();
                    using (Bitmap bitmap = new Bitmap(dialog.Width, dialog.Height))
                    {
                        dialog.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height));
                        bitmap.Save(Path.GetFullPath(dialogScreenshotPath), ImageFormat.Png);
                    }
                    dialog.Close();
                }
                return 0;
            }

            Application.Run(new BuilderForm(configPath, true));
            return 0;
        }
    }
}
