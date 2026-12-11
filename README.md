# PdfCompressor · PDF 压缩工具

极简 Windows PDF 压缩工具，支持扫描 PDF 和可调压缩强度。

**作者：Ningwei (@JuneoXIE) 与 OpenAI Codex 协作开发。** 用户提出需求和测试反馈，OpenAI Codex 协助设计、实现、排错与打包。本仓库由 [@JuneoXIE](https://github.com/JuneoXIE) 维护，不是 OpenAI 官方产品。

## 下载与运行

**[下载当前 Windows 版本](https://github.com/JuneoXIE/PdfCompressor/releases/latest)** · Windows 10/11 x64，需系统 .NET Framework 4.8。

1. 下载完整 Windows ZIP 并解压，保留 `engine`、配置和许可文件。
2. 运行 `PdfCompressor.exe`，选择 PDF、调整压缩强度并开始。
3. 输出在原目录追加 `_压缩`，不覆盖原件；没有压缩收益时不另存。

## 功能与范围

- 离线压缩普通 PDF 和扫描 PDF。
- 五档压缩强度，清晰度与文件大小可权衡。
- 强力压缩可能降低图片清晰度；数字签名在重写后不再有效。

## 从源码构建

Windows 上安装 .NET Framework 4.8，执行：
```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File source/build.ps1
```
独立源码目录构建的输出位于 `source/dist/PdfCompressor-1.0`；使用时需配套 Release 的 `engine` 和许可文件。

## 使用说明与验证边界

原有集成验收通过；此前完整桌面点击流程未完成验收。

详细说明见 [使用说明](docs/使用说明.txt)。这是截至 **2026-12-11** 的现有版本公开归档，本次发布未改动应用功能或重新编译 exe。

## License

原项目自编代码采用 **AGPL-3.0-or-later**，详见 [LICENSE](LICENSE)。第三方模型、引擎及运行库保留各自许可证，不能据此统一重新授权。

Ghostscript 为 AGPL；微软 VC Runtime 使用微软单独条款。Release 同时提供 Ghostscript 上游源码归档；图片转换还附主要渲染库源码。详见 `licenses/` 与第三方来源文件。

## 作者与协作

- **Ningwei / [JuneoXIE](https://github.com/JuneoXIE)**：需求、反馈、项目所有者与维护者。
- **OpenAI Codex**：协作开发助手。

欢迎通过 Issues 反馈可复现问题；请勿上传 API Key、个人文档或其他敏感信息。
