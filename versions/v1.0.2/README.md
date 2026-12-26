# Inno Setup Desktop v1.0.2

- 发布日期：2026-12-26
- 许可证：[MIT + No Capture License (MITNC-1.1)](../../LICENSE)
- 适用系统：Windows 10/11 x64

## 下载文件

| 文件 | 用途 | 大小 | SHA-256 |
| --- | --- | ---: | --- |
| [InnoSetupDesktop-Setup-1.0.2.exe](InnoSetupDesktop-Setup-1.0.2.exe) | 软件安装版：创建开始菜单/可选桌面快捷方式和卸载入口 | 2,553,901 字节 | `846CDDEA0B3C204E0C94BD5D490EAE254A3FB6C701976931330BDDD776D35B29` |
| [InnoSetupDesktop-v1.0.2-win64-portable.zip](InnoSetupDesktop-v1.0.2-win64-portable.zip) | 绿色便携包：exe、许可证、文档、截图 | 261,617 字节 | `DBA39FF1D6BEF7C17D85DCAACFA8A9D9714DDEAF5C152D664485BA31D808C27B` |
| [InnoSetupDesktop.exe](InnoSetupDesktop.exe) | 可直接运行的单文件程序 | 437,248 字节 | `F4EA123FD4134AB40292DCFD74F1E58D88154BFC7CE4A8AF076464D35B11E601` |

安装版和便携版都**不包含** Inno Setup 编译器本体。首次使用请启动软件，点击主窗口底部的 **获取 Inno Setup**，按窗口提示下载并安装官方编译器；也可以使用本地已有的 `ISCC.exe`。

## 更新内容

- 新增 **获取 Inno Setup** 引导：缺少编译器时，可从官方地址下载 Inno Setup 7.1.1 x64（约 14.3 MB），显示进度、支持取消。
- 下载完成后先验证固定 SHA-256，再验证 Windows Authenticode 数字签名状态与发布者 `Pyrsys B.V.`；只有校验通过且经你确认后才会启动官方安装程序。
- 安装完成后自动重新检测，无需重启 Inno Setup Desktop；下载文件可缓存复用。
- 支持“打开官网”手动下载和“选择本地 ISCC.exe…”离线配置，选择结果保存到 `settings.ini` 的 `IsccPath`。
- 新增软件自身的安装程序 `InnoSetupDesktop-Setup-1.0.2.exe`，默认按当前用户安装，不需要管理员权限；包含开始菜单快捷方式、可选桌面快捷方式和卸载入口。
- 版本更新为 v1.0.2；保留 v1.0.1 的自定义排除、版权元数据、原创图标与 MITNC-1.1 许可证。

## 验证摘要

- 软件 exe：437,248 字节，版本资源 `ProductVersion=1.0.2`、`FileVersion=1.0.2.0`。
- 下载校验：用与软件相同的 .NET `WebClient` 路径实际下载官方 7.1.1 x64 安装器成功，SHA-256 与固定官方值一致，Authenticode 状态为 `Valid`、签名者 `Pyrsys B.V.`；错误文件会被拒绝。
- 软件安装程序：隔离测试版安装后 5 个文件齐全，`InnoSetupDesktop.exe` 哈希与版本 `1.0.2` 一致，未夹带 Inno Setup 编译器/下载缓存/设置，卸载退出码 0 且安装目录已删除。
- 打包功能回归：默认 176/176 个文件、自定义排除后 150/150 个文件均通过安装哈希校验与卸载测试。
- 详细报告见仓库中的 [verification-report.json](../../verification-report.json)。

完整使用方法见 [README.md](../../README.md) 与 [使用说明.txt](../../使用说明.txt)。
