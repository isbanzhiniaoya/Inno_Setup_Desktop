# Inno Setup Desktop v1.0.1

- 发布日期：2026-12-26
- 许可证：[MIT + No Capture License (MITNC-1.1)](../../LICENSE)
- 适用系统：Windows 10/11 x64

## 下载文件

| 文件 | 大小 | SHA-256 |
| --- | ---: | --- |
| [InnoSetupDesktop.exe](InnoSetupDesktop.exe) | 420,864 字节 | `9AEAC5789991B9433A7F11E3C0107D8ACCF77A0F1222BFD994210EDC60E697AD` |
| [InnoSetupDesktop-v1.0.1-win64-portable.zip](InnoSetupDesktop-v1.0.1-win64-portable.zip) | 232,778 字节 | `853E100A1BDE5AEDB109BF0D5A4462DE3F76C957A557843029DFB80ADA56D527` |

便携 ZIP 内含 `InnoSetupDesktop.exe`、`LICENSE`、`THIRD_PARTY_NOTICES.md`、`README.md`、`使用说明.txt`、`docs/icon.png` 和 `docs/preview.png`。只下载 exe 时，请同时保留同目录的 `LICENSE.txt`。

运行打包前，需要另行安装 [Inno Setup 7.1.1](https://jrsoftware.org/isdl.php)；本仓库不分发 Inno Setup 本体。

## 更新内容

- **新增自定义排除**：按文件名、文件夹名、相对路径以及 `*`、`**`、`?` 通配符排除不需要打包的内容；支持手动填写、多选文件或选择文件夹，并在界面中显示排除文件数量。
- 生成安装包时逐文件准确应用排除规则；会校验非法路径、`..` 以及误排除启动程序的情况。
- 版本更新为 `v1.0.1`，可执行文件的 `ProductVersion` 为 `1.0.1`、`FileVersion` 为 `1.0.1.0`，窗口标题与顶部标识显示 v1.0.1。
- 从本版本起采用 MITNC-1.1；可执行文件自身写入 `CompanyName=isbanzhiniaoya`、`LegalCopyright=Copyright (c) 2026 isbanzhiniaoya. Licensed under MITNC-1.1.`，窗口顶部显示版权标识。

## 验证摘要

- 默认打包：176/176 个文件 SHA-256 一致，安装与卸载退出码均为 0。
- 自定义排除：测试规则 `*.json; ENDBird_Data\Managed\System.*.dll; MonoBleedingEdge\etc\mono\2.0; **\app.info` 精确排除 26 个文件，剩余 150/150 个文件安装后校验一致，被排除文件未进入安装目录。
- 详细报告见仓库中的 [verification-report.json](../../verification-report.json)。

完整使用方法见 [README.md](../../README.md) 与 [使用说明.txt](../../使用说明.txt)。
