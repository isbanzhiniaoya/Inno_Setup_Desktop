# Inno Setup Desktop

[![License: MITNC-1.1](https://img.shields.io/badge/License-MITNC--1.1-red.svg)](https://github.com/the-shop/mitnc/blob/v1.1/LICENSE)
[![Version](https://img.shields.io/badge/version-1.0.2-blue.svg)](versions/v1.0.2/README.md)

**Inno Setup 可视化便携打包工具** —— 不用编辑 `.iss` 脚本，在窗口里填好信息，一键把 Windows 程序封装成安装包。

*A portable Windows desktop front-end for Inno Setup: edit installer metadata in a simple window and build an installer with one click.*

<p align="center">
  <img src="docs/icon.png" width="136" alt="Inno Setup Desktop 图标：深蓝底上的薄荷绿安装箭头落入白色托盘">
</p>

![Inno Setup Desktop 界面预览](docs/preview.png)

![获取 Inno Setup 对话框](docs/inno-setup-dependency.png)

> Inno Setup Desktop 是第三方桌面前端，不是 Inno Setup 官方产品。打包和生成安装包由用户本机安装的 [Inno Setup](https://jrsoftware.org/inno-setup/) 完成。

## 功能

- 原生 Windows 窗口，绿色便携，单个 exe 即可启动。
- 内置“获取 Inno Setup”向导：缺少编译器时可下载官方 Inno Setup 7.1.1，校验 SHA-256 与数字签名后由你确认运行；安装完成自动检测。也支持选择本地已有的 `ISCC.exe`。
- 原创深蓝与薄荷绿图标：向下的箭头落入托盘，寓意把程序打包成安装包；包含 16–256 像素多尺寸资源。
- 编辑应用名称、版本号、发布者、版权、启动程序与安装器图标。
- 选择整个程序目录，自动包含其中全部文件和子目录。
- 自动排除 Tuanjie/Unity 构建的 `*_BurstDebugInformation_DoNotShip` 调试目录。
- 支持自定义排除：按文件名、文件夹名、相对路径或通配符（`*`、`**`、`?`）跳过不需要打包的文件；多个规则用分号分隔，可手动填写，也可通过“选择文件…”“选择文件夹…”自动加入。
- 可选创建桌面快捷方式、安装完成后立即启动、为所有用户安装（需要管理员）。
- 中文/英文安装向导；支持当前用户免管理员安装。
- 自动从启动程序提取安装器图标，也可手动选择 `.ico`。
- 修改自动保存到同目录 `settings.ini`，下次打开不用重填。
- “新建另一个程序”自动生成新的应用 ID，避免不同软件共用卸载信息。
- 后台编译并显示输出文件、大小与 SHA-256；可打开输出文件夹或编译日志。
- 平时纯本地运行；只有主动点击“获取 Inno Setup”才会联网下载官方安装器。无遥测、无第三方包依赖。

## 下载和使用

可以直接在仓库的 [versions 版本目录](versions/README.md) 中选择需要的版本：

- 当前版本：[v1.0.2](versions/v1.0.2/README.md)，同时提供安装版 EXE、绿色 EXE 和便携 ZIP；
- 历史版本：[v1.0.1](versions/v1.0.1/README.md)，提供可执行文件和便携 ZIP；
- 历史版本：[v1.0.0](versions/v1.0.0/README.md)，首次公开发布的 MIT 版本。

下载后解压便携 ZIP，或直接运行 `InnoSetupDesktop.exe`。

运行打包前需要一个可用的 Inno Setup 编译器（推荐 Inno Setup 7.1.1）。最简单的方式是启动软件后点击主窗口底部的 **获取 Inno Setup**，在对话框中下载并安装官方编译器：

- 直接下载：<https://github.com/jrsoftware/issrc/releases/download/is-7_1_1/innosetup-7.1.1-x64.exe>
- 官方下载：<https://jrsoftware.org/isdl.php>
- 或使用 winget：`winget install --id JRSoftware.InnoSetup.7 -e -s winget -i`
- 也可以使用绿色版：让 `InnoSetup_7.1.1` 文件夹和 `InnoSetupDesktop.exe` 位于同一个目录。

Inno Setup Desktop 会自动查找：

1. `settings.ini` 中手动填写的 `IsccPath`；
2. 同级或上级目录的 `InnoSetup_7.1.1`、`InnoSetup`、`InnoSetup7`；
3. 标准安装目录和“应用和卸载”注册信息中的 Inno Setup；
4. 环境变量 `INNO_SETUP_ISCC` 或 `PATH`。

### 获取并配置 Inno Setup

1. 主窗口底部按钮显示“获取 Inno Setup”时，点击打开配置对话框；如果已检测到编译器，则显示“Inno Setup 已就绪”。
2. 点击“下载并安装”，程序会从 Inno Setup 官方 GitHub Release 下载固定版本 **7.1.1 x64**（14,336,568 字节），显示进度并可取消。
3. 下载完成后先校验固定 SHA-256 `8A5A6711C3766A6E5FB74F280BA0E3551E719CE94538D901FDBD1F8F9920B3F0`，再用 Windows Authenticode 验证签名状态为 `Valid`、发布者为 `Pyrsys B.V.`。校验失败的文件会被删除，绝不会运行。
4. 校验通过后会询问是否运行官方安装程序；只有你确认后才会启动。安装完成后对话框会自动重新检测，无需重启 Inno Setup Desktop。
5. 下载文件缓存于 `%LOCALAPPDATA%\InnoSetupDesktop\cache\innosetup-7.1.1-x64.exe`；再次打开可直接复用。
6. 网络受限时可点“打开官网”手动下载；也可点“选择本地 ISCC.exe…”指定到离线编译器（路径会保存到 `settings.ini` 的 `IsccPath`）。

本软件的分发包仍然**不包含** Inno Setup 本体。下载、缓存和官方安装器均由用户主动发起。

### 打包步骤

1. 点“选择文件夹…”选中要打包的程序目录。
2. 选择或确认主程序 `.exe`（例如 Unity/Tuanjie 构建里的游戏启动 exe）。
3. 填写应用名称、版本号、发布者等信息。
4. 选择安装包输出目录（不能位于程序目录内）。
5. 按需调整桌面快捷方式、安装后启动、所有用户安装等选项。
6. 如有不需要打包的文件或目录，在“自定义排除”里填写，或点“选择文件…”“选择文件夹…”自动填入。
7. 点击绿色的 **一键打包**，完成后按提示打开输出文件夹。

### 自定义排除

- 多个规则用半角分号 `;` 分隔（也支持全角分号 `；`）；窗口会实时显示“自定义排除了 N 个文件”。
- 不含反斜杠的规则按名称匹配任意层级的文件或文件夹，例如 `*.pdb`、`Thumbs.db`、`logs`。
- 含反斜杠的规则相对程序目录匹配，例如 `ENDBird_Data\Managed\System.*.dll`、`data\cache`、`**\*.bak`。
- `*` 匹配一层内的任意字符，`**` 可跨多层目录，`?` 匹配一个非路径分隔字符；匹配到文件夹时，其中所有文件一并排除。
- 规则会自动保存到 `settings.ini` 的 `CustomExcludes`；不能使用绝对路径、`..` 或排除启动程序本身。
- 示例：`*.pdb; logs; *.json; **\app.info; ENDBird_Data\Managed\System.*.dll`

详细中文说明见 [`使用说明.txt`](使用说明.txt)。

## 环境要求

- Windows 10 / 11 x64（界面也可在 Windows 上运行，但仅生成 x64 安装包）。
- .NET Framework 4.8（Windows 10/11 自带；编译使用系统自带的 C# 5 编译器）。
- 本机安装的 Inno Setup（推荐 7.1.1；查找逻辑也考虑 6.x）。没有时可用软件内下载向导安装。

## 从源码构建

仓库不依赖 NuGet 或第三方代码，直接用系统自带的 .NET Framework `csc.exe` 编译：

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
.\build.ps1
```

产物：`dist\InnoSetupDesktop.exe`。

制作软件自身的安装程序（需要本机已有 Inno Setup 的 `ISCC.exe`）：

```powershell
.\build-installer.ps1 -IsccPath 'C:\path\to\InnoSetup_7.1.1\ISCC.exe'
```

也可以设置环境变量 `INNO_SETUP_ISCC`。输出：`release-artifacts\InnoSetupDesktop-Setup-1.0.2.exe`。该安装程序只安装 Inno Setup Desktop 本体和文档，**不包含** Inno Setup 编译器。

源码结构：

```text
inno-setup-desktop/
├─ src/
│  ├─ Program.cs       入口、程序集信息、自动化测试入口
│  ├─ BuilderForm.cs   WinForms 窗口、字段校验、后台打包
│  ├─ BuildService.cs  Inno 脚本生成、ISCC 查找与调用、哈希
│  ├─ InnoSetupBootstrapper.cs  官方安装器下载校验与签名验证
│  ├─ InnoSetupDialog.cs       获取 Inno Setup 的下载/重检/离线选择对话框
│  └─ Settings.cs      settings.ini 读写和默认值
├─ assets/
│  ├─ app.ico             16–256 像素多尺寸应用图标
│  ├─ app-icon.png        512 像素图标预览
│  ├─ icon-size-preview.png 小尺寸辨识度检查图
│  └─ make_icon.py        Pillow/NumPy 图标生成脚本
├─ docs/
│  ├─ icon.png           README 用图标
│  ├─ preview.png        界面截图
│  └─ inno-setup-dependency.png  获取 Inno Setup 对话框截图
├─ installer/
│  └─ InnoSetupDesktop.iss  软件自身安装程序的 Inno Setup 脚本
├─ versions/            按版本保存的成品、校验值和版本说明
├─ build.ps1           编译脚本
├─ build-installer.ps1 编译软件自身安装程序的脚本
├─ 使用说明.txt         面向普通用户的说明
├─ LICENSE             MIT + No Capture License (MITNC-1.1)
└─ THIRD_PARTY_NOTICES.md
```

仅供测试/自动化的隐藏命令行开关：

```text
InnoSetupDesktop.exe --build [--config 配置文件] [--payload-test]
InnoSetupDesktop.exe --screenshot 输出.png [--config 配置文件]
InnoSetupDesktop.exe --dialog-screenshot 输出.png [--config 配置文件]
```

`--payload-test` 仅用于无桌面沙箱的安装验证：省略快捷方式和卸载注册表写入，其余仍走相同的文件收集、脚本生成、压缩与卸载器逻辑。正常窗口打包不会使用它。

## 当前限制

- 只生成 x64 兼容的安装包；默认语言含简体中文和英文。
- 生成的安装包未做商业数字签名，首次运行可能出现 SmartScreen 提示。
- 软件自身的安装程序同样未做数字签名，首次运行可能出现 SmartScreen 提示。
- “获取 Inno Setup”固定使用经过验证的 7.1.1 x64 官方安装器，需要网络连接；网络受限时可改用官网手动下载或本地编译器。
- 安装器输出不能位于程序目录内，以免把安装包自身打进去；程序目录/路径中含有 `{ } "` 等 Inno 脚本特殊字符时会被拒绝并提示。
- 这是可视化封装工具，不替代开发构建；源程序需要先由 Unity/Tuanjie 等工具导出。
- 快捷方式与卸载注册表写入的完整回归需要普通桌面环境；仓库的自动化沙箱验证采用测试载荷模式。

## 已验证

当前 `v1.0.2` 构建（`dist\InnoSetupDesktop.exe`，437,248 字节，SHA-256 `F4EA123FD4134AB40292DCFD74F1E58D88154BFC7CE4A8AF076464D35B11E601`）完成了以下验证：

- 对一份 Tuanjie/Unity x64 程序运行测试载荷打包：安装退出码 0，176/176 个文件 SHA-256 与源文件一致（126,692,967 字节），无缺失、无多余文件，调试目录未安装；卸载退出码 0，安装目录已清理。详见 `verification-report.json`。
- 自定义排除测试：使用 `*.json; ENDBird_Data\Managed\System.*.dll; MonoBleedingEdge\etc\mono\2.0; **\app.info` 精确排除了 26 个文件，剩余 150/150 个文件安装后 SHA-256 全部一致；被排除的 26 个文件均未出现在安装目录，卸载成功。
- 非法规则测试：`..\secret`、绝对路径、`ENDBird.exe` 和 `*` 均被拦截并给出中文提示；设置文件能完整保存并重新读取自定义排除。
- Inno Setup 下载测试：使用软件相同的 .NET `WebClient` 路径从官方 GitHub Release 下载成功，文件 14,336,568 字节，SHA-256 与固定值一致；Windows Authenticode 验证为 `Valid`，签名者为 `Pyrsys B.V.`；错误文件会被拒绝。
- 软件自身安装程序 `InnoSetupDesktop-Setup-1.0.2.exe` 编译成功；隔离测试版安装后 5 个文件全部存在、`InnoSetupDesktop.exe` 哈希与 `1.0.2` 版本一致，未包含 Inno Setup 编译器、设置或工具，卸载成功且目录已移除。成品大小、SHA-256 与下载见 [versions/v1.0.2](versions/v1.0.2/README.md)。
- 正式模式编译成功，生成脚本包含 `[Tasks]`、`[Icons]`、`[Run]`，没有测试开关遗留。
- 中英文路径、中文应用名、版本号修改、管理员安装和关闭快捷方式/启动项等编辑场景均已开发测试。
- 窗口截图与 `settings.ini` 自动保存、目录文件统计和图标自动提取均正常；`--screenshot` 不会改写用户配置。

测试采用隔离目录和测试载荷编译模式，不修改用户原有安装包和项目设置。

## 许可证

本项目的源代码和发布的可执行文件采用 **[MIT + No Capture License (MITNC-1.1)](https://github.com/the-shop/mitnc/blob/v1.1/LICENSE)**，SPDX 标识为 `LicenseRef-MITNC-1.1`，完整条款见 [LICENSE](LICENSE)。

这是对非排除方提供类 MIT 权限（使用、复制、修改、合并、发布、分发、再许可和销售）的**源码可见许可证（Source-Available）**，**不是 OSI 批准的开源许可证**；名称中的 `NC` 是 “No Capture”，不是“非商业”。它排除实施条款所列“获取公共知识后限制公共研究”或“特权式限制前沿模型访问”等行为的特定 AI 机构及相关主体；其他个人、团队和公司仍可正常商用。只要不触发排除条款，使用本项目打包和分发你自己的软件不受限制。

**历史版本说明：** 已经公开发布的 `v1.0.0` 标签最初以 MIT License 发布。许可证变更适用于之后的版本（从 v1.0.1 起），不能撤销此前已经授予的 MIT 权利。历史成品仍保存在 [versions/v1.0.0](versions/v1.0.0/README.md)。

可执行文件的 Windows 版本资源也已写入软件自身版权信息：`CompanyName` 为 `isbanzhiniaoya`，`LegalCopyright` 为 `Copyright (c) 2026 isbanzhiniaoya. Licensed under MITNC-1.1.`；窗口顶部也会显示 `© 2026 isbanzhiniaoya · MITNC-1.1`。

Inno Setup 是 Jordan Russell 和 Martijn Laan 的独立项目，有独立的许可证。当前仓库和 Release 压缩包**不包含** Inno Setup 的二进制文件；请从官方渠道获取并遵守其许可证。详见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

## 贡献

欢迎提交 issue 或 pull request。修改后至少应执行：

```powershell
.\build.ps1
```

并手工在窗口中测试一次打包流程。提交前请不要带上本机的 `settings.ini`、输出安装包或个人路径。
