<div align="center">

# 🔐 文件夹加密器

**苹果设置风格界面 · 兼容原版 v4.6 数据结构 · 免安装单文件**

![version](https://img.shields.io/badge/version-v1.0-blue)
![platform](https://img.shields.io/badge/platform-Windows%2010%2F11-lightgrey)
![.NET](https://img.shields.io/badge/.NET%20Framework-4.0-purple)
![license](https://img.shields.io/badge/license-MIT-green)

[⬇️ 下载最新版](../../releases/latest) · [📖 项目说明](项目说明.md) · [🐛 反馈问题](../../issues)

</div>

---

按原版「文件夹加密器 v4.6」（深圳恒波软件）1:1 复刻加密算法与磁盘结构，界面重新设计为苹果设置风格。加密后的文件夹与原版完全互通：原版加密的，本版能解；本版加密的，原版也能解。

## ✨ 功能

| 功能 | 说明 |
|---|---|
| 🔒 加密当前文件夹 | 把程序复制到目标文件夹内运行，输入两次密码即可加密 |
| 📁 加密其他文件夹 | 直接运行程序，选择目标目录（自动复制程序进去） |
| 👀 临时解密 | 临时还原内容供查看；关闭小窗后自动恢复加密状态 |
| 🔓 完全解密 | 彻底还原内容并清除加密容器 |
| 🙈 隐藏加密标志 | 关闭后不显示锁图标（更隐蔽），仍可正常解密 |
| 🌙 深色模式 | 界面内开关实时切换，自动记忆 |
| ❓ 使用说明 / 特别提示 | 加密窗、解密窗内各有帮助页 |

## 📸 界面预览

> 截图占位：加密窗口 / 解密窗口 / 深色模式（待补充）

<!-- ![加密窗口](docs/screenshot-encrypt.png) -->
<!-- ![解密窗口](docs/screenshot-decrypt.png) -->

## ⬇️ 下载与使用

1. 到 [Releases](../../releases/latest) 下载 `文件夹加密器.exe`（单文件，免安装）
2. **加密**：把 exe 放进要加密的文件夹，双击运行，设密码
3. **解密**：双击加密文件夹里的 exe，输入密码，选择临时解密或完全解密

> 运行环境：Windows 10 / 11 自带 .NET Framework 4.x，无需额外安装。程序需要管理员权限（会弹 UAC）。

⚠️ **重要**：请牢记密码。密码丢失将无法解密（与原版机制一致）。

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

## 🧩 技术栈

- **语言**：C#（.NET Framework 4.0），WinForms 整窗自绘（GDI+ + GDI ClearType）
- **目标平台**：x86，`requireAdministrator`，`dpiAware=true`（高分屏清晰）
- **界面**：苹果设置风，系统蓝 `#007AFF`，浅色/深色双主题

## 📂 源码结构

| 文件 | 说明 |
|---|---|
| `Program.cs` | 入口：判断是否已加密 → 打开加密窗或解密窗 |
| `FolderCrypto.cs` | **核心算法**：加密 / 解密 / 临时解密、磁盘结构读写 |
| `EncryptForm.cs` / `DecryptForm.cs` | 加密 / 解密窗口（自绘） |
| `TempDecryptForm.cs` | 临时解密小窗 + 托盘图标 |
| `IosControls.cs` / `Theme.cs` | 自绘控件、DPI 缩放、双主题色板 |
| `HelpForm.cs` / `CleanupHelper.cs` | 帮助窗口、残留容器清理 |

## 📋 版本记录

| 版本 | 日期 | 说明 |
|---|---|---|
| v1.0 | 2026-12-17 | 1:1 复刻原版 v4.6 算法与磁盘结构；界面重做苹果设置风（含深色模式、高 DPI）；新图标；帮助窗重写 |

---

<div align="center">

作者：李建涛 · 详细技术说明见 [项目说明.md](项目说明.md)

</div>
