<div align="center">

# 🔐 文件夹加密器

**苹果设置风格界面 · 免安装单文件 · 临时解密自动恢复**

![version](https://img.shields.io/badge/version-v1.0-blue)
![platform](https://img.shields.io/badge/platform-Windows%2010%2F11-lightgrey)
![.NET](https://img.shields.io/badge/.NET%20Framework-4.0-purple)
![size](https://img.shields.io/badge/size-单文件%2065KB-brightgreen)

[⬇️ 下载最新版](../../releases/latest) · [📖 项目说明](项目说明.md) · [🐛 反馈问题](../../issues)

一款轻巧的 Windows 文件夹加密工具：把程序放进文件夹、设个密码，整个文件夹就被锁起来；需要查看时临时解密，关掉窗口自动恢复加密状态。

</div>

---

## ✨ 功能一览

| 功能 | 说明 |
|---|---|
| 🔒 加密当前文件夹 | 把程序复制到目标文件夹内运行，输入两次密码即可加密 |
| 📁 加密其他文件夹 | 直接运行程序，选择任意目标目录，程序会自动复制进去 |
| 👀 临时解密 | 临时还原内容供查看；关闭小窗后自动恢复加密状态，不怕忘记重新加密 |
| 🔓 完全解密 | 彻底还原内容并清除加密容器，文件夹恢复原样 |
| 🙈 显示 / 隐藏加密标志 | 关闭后加密文件夹不显示锁图标，更低调，仍可正常解密 |
| 🌙 深色模式 | 界面内开关实时切换，自动记忆到本地配置 |
| ❓ 使用说明 / 特别提示 | 加密窗、解密窗内各有帮助页，常见问题一查便知 |

## 🎯 适合场景

- 个人资料、证件扫描件、账单等隐私文件收纳
- 工作文档、项目资料在共用电脑上隔离存放
- U 盘 / 移动硬盘里的文件夹加一道密码门

## 📸 界面预览

> 截图占位：加密窗口 / 解密窗口 / 深色模式（待补充）

<!-- ![加密窗口](docs/screenshot-encrypt.png) -->
<!-- ![解密窗口](docs/screenshot-decrypt.png) -->

## ⬇️ 下载与使用

1. 到 [Releases](../../releases/latest) 下载 `文件夹加密器.exe`（单文件，免安装）
2. **加密**：把 exe 放进要加密的文件夹，双击运行，设置密码
3. **临时查看**：双击加密文件夹里的 exe，输入密码选「临时解密」，看完关闭小窗即自动恢复加密
4. **完全解密**：双击 exe，输入密码选「完全解密」，内容彻底还原

> 运行环境：Windows 10 / 11 自带 .NET Framework 4.x，无需额外安装。程序需要管理员权限（会弹 UAC 确认）。

⚠️ **重要**：请牢记密码。密码丢失将无法解密，建议把密码记在可靠的地方。

## ❓ 常见问题

**加密后文件夹里的文件去哪了？**
内容被收进加密容器并隐藏，文件夹只保留程序和锁图标；解密后完整还原。

**临时解密中途关机了怎么办？**
重新运行程序输入密码即可恢复处理，不会丢失内容。

**可以加密子文件夹吗？**
可以，加密会一并处理文件夹内的子文件夹与散文件。

**换台电脑能解密吗？**
能。程序就在加密文件夹里，拷到另一台 Windows 电脑双击输密码即可。

## 🛠️ 从源码编译

双击 `源代码\编译.bat`，成功后在上一级目录生成 `文件夹加密器.exe`。

或命令行：

```bat
cd /d "源代码"
C:\WINDOWS\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:winexe /platform:x86 ^
  /win32manifest:app.manifest /win32icon:app.ico ^
  /out:"..\文件夹加密器.exe" ^
  Program.cs FolderCrypto.cs EncryptForm.cs DecryptForm.cs TempDecryptForm.cs HelpForm.cs CleanupHelper.cs Theme.cs IosControls.cs
```

重新生成图标：先编译 `make_icon.cs` 再运行 `make_icon.exe app.ico`。

## 🧩 技术栈

- **语言**：C#（.NET Framework 4.0），WinForms 整窗自绘（GDI+ 图形 + GDI ClearType 文字）
- **目标平台**：x86，`requireAdministrator`，`dpiAware=true`（高分屏清晰）
- **界面**：苹果设置风，系统蓝 `#007AFF`，浅色 / 深色双主题，卡片式布局

## 📂 源码结构

| 文件 | 说明 |
|---|---|
| `Program.cs` | 入口：判断当前目录是否已加密 → 打开加密窗或解密窗 |
| `FolderCrypto.cs` | **核心**：密码处理、加密 / 解密 / 临时解密、磁盘结构与属性读写 |
| `EncryptForm.cs` / `DecryptForm.cs` | 加密 / 解密窗口（自绘） |
| `TempDecryptForm.cs` | 临时解密独立小窗 + 托盘图标 |
| `IosControls.cs` / `Theme.cs` | 自绘控件、DPI 缩放、双主题色板 |
| `HelpForm.cs` / `CleanupHelper.cs` | 帮助窗口、异常残留容器清理 |
| `make_icon.cs` / `app.ico` | 图标生成工具与图标（7 个尺寸） |

## 📋 版本记录

| 版本 | 日期 | 说明 |
|---|---|---|
| v1.0 | 2026-12-17 | 首个版本：加密 / 临时解密 / 完全解密、隐藏加密标志、苹果设置风界面（含深色模式、高 DPI 适配）、新图标、帮助窗 |

---

<div align="center">

作者：李建涛 · 详细技术说明见 [项目说明.md](项目说明.md)

</div>
