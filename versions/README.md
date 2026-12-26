# 版本下载

这里按版本保存可直接下载的 Inno Setup Desktop 成品。每个版本文件夹提供：

- `InnoSetupDesktop.exe`：可直接运行的单文件程序。
- `InnoSetupDesktop-v版本号-win64-portable.zip`：包含程序、许可证、README、使用说明和界面截图，适合保存或分享给其他人。
- v1.0.2 起还提供 `InnoSetupDesktop-Setup-版本号.exe`：带开始菜单/桌面快捷方式和卸载功能的安装版。

| 版本 | 状态 | 许可证 | 主要变化 |
| --- | --- | --- | --- |
| [v1.0.2](v1.0.2/README.md) | 当前版本 | MIT + No Capture License (MITNC-1.1) | 内置获取 Inno Setup 的下载/校验/安装引导；新增软件自身安装程序 |
| [v1.0.1](v1.0.1/README.md) | 历史版本 | MIT + No Capture License (MITNC-1.1) | 新增自定义排除；完善版本、版权元数据与界面标识 |
| [v1.0.0](v1.0.0/README.md) | 历史版本 | MIT License | 首次公开发布，更换原创图标 |

## 使用前提示

本仓库和下载包都**不包含** Inno Setup 本体。运行打包前，请先从 [Inno Setup 官网](https://jrsoftware.org/isdl.php) 安装 Inno Setup（推荐 7.1.1）。如果只下载了 `InnoSetupDesktop.exe`，也请阅读仓库根目录的 [README](../README.md) 和 [使用说明](../使用说明.txt)。

适合 Windows 10/11 x64。下载后可用 PowerShell 校验 SHA-256：

```powershell
Get-FileHash .\InnoSetupDesktop.exe -Algorithm SHA256
```

每个版本文件夹的 README 中列出了对应文件的大小、哈希和更新内容。旧版本仍保留其发布时的许可证；新版本适用各自的许可证。

## English

This folder keeps ready-to-download builds grouped by version. Pick the version folder you need: each contains a standalone executable and a portable ZIP; v1.0.2 also includes an installer EXE. Inno Setup 7.1.1 must be installed separately from the official website. See each version's README for checksums and release notes.
