# 文件夹加密器 v1.0 项目说明

- **作者**：李建涛
- **版本**：v1.0（第一版）
- **日期**：2026-12-17
- **背景**：按原版「文件夹加密器 v4.6」（深圳恒波软件）1:1 复刻其加密算法与磁盘结构，界面重新设计为苹果设置风格。

---

## 一、功能清单

| 功能 | 说明 |
|---|---|
| 加密当前文件夹 | 把本程序复制到目标文件夹内运行，输入两次密码即可加密 |
| 加密其他文件夹 | 直接运行程序，「加密其他文件夹」选择目标目录（自动复制程序进去） |
| 临时解密 | 临时还原内容供查看；关闭小窗后自动恢复加密状态 |
| 完全解密 | 彻底还原内容并清除加密容器 |
| 显示 / 隐藏加密标志 | 关闭后加密文件夹不显示锁图标（更隐蔽），仍可正常解密 |
| 深色模式 | 界面内开关实时切换，自动记忆到本地配置 |
| 使用说明（加密窗 ?） | 6 条使用说明 + 版本 + 作者 |
| 特别提示（解密窗 ?） | 4 条常见问题 Q&A |

---

## 二、目录结构

```
00\
├─ 文件夹加密器.exe            ← 最终程序（双击运行，会弹 UAC）
├─ 文件夹加密器_v1.0_源码.zip   ← 源码打包（解压即可用）
├─ 项目说明.md                 ← 本文件
├─ 源代码\                     ← 正式源码（只保留构建所需文件）
└─ 归档\                       ← 开发过程资料（不参与构建）
   ├─ 原版程序\                ← 原版 v4.6 exe、脱壳 exe、UPX
   ├─ 分析脚本\                ← 逆向分析脚本（Python / PowerShell）
   ├─ 分析报告\                ← 反汇编、字符串、勘验报告
   ├─ 测试程序\                ← 开发期测试用源码 / exe
   ├─ 编译日志\                ← 空日志 / 临时输出
   └─ 旧测试目录\              ← 历史加密 / 解密测试目录
```

---

## 三、技术栈与环境

- **语言**：C#（.NET Framework 4.0），WinForms **整窗自绘**（GDI+ 图形 + GDI ClearType 文字）
- **编译器**：`C:\WINDOWS\Microsoft.NET\Framework\v4.0.30319\csc.exe`
- **目标平台**：x86；`requireAdministrator`（管理员权限）；`dpiAware=true`（高分屏清晰）
- **运行环境**：Windows 10 / 11 系统自带 .NET Framework 4.x，无需额外安装
- **图标**：`app.ico`（256/128/64/48/32/24/16 共 7 个尺寸），由 `make_icon.cs` 生成

---

## 四、源码文件说明（`源代码\`）

| 文件 | 说明 |
|---|---|
| `Program.cs` | 入口：判断当前目录是否已加密 → 打开加密窗或解密窗；处理残留加密容器 |
| `FolderCrypto.cs` | **核心算法**：密码加密、加密 / 解密 / 临时解密 / 恢复加密、磁盘结构与属性读写 |
| `EncryptForm.cs` | 加密窗口（苹果设置风格，自绘） |
| `DecryptForm.cs` | 解密窗口（自绘） |
| `TempDecryptForm.cs` | 临时解密独立小窗 + 托盘图标 |
| `HelpForm.cs` | 通用帮助窗口（使用说明 / 特别提示） |
| `IosControls.cs` | 自绘基础：DPI 缩放工具 `Dpi`、窗口基类 `IosCanvasForm`、开关 / 分段控件 / 按钮 / 输入框绘制、文字渲染 |
| `Theme.cs` | 浅色 / 深色主题色板 + 持久化（`%LocalAppData%\FolderEncryptor\theme.txt`） |
| `CleanupHelper.cs` | 异常残留容器清理 |
| `make_icon.cs` | 图标生成工具（生成 `app.ico`） |
| `app.manifest` | 管理员权限 + DPI 感知清单 |
| `app.ico` | 应用图标 |
| `编译.bat` | 一键编译 |

---

## 五、编译方法

**方式一（推荐）**：双击 `源代码\编译.bat`，成功后在上一级目录生成 `文件夹加密器.exe`。

**方式二**：命令行：

```bat
cd /d "…\00\源代码"
C:\WINDOWS\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /target:winexe /platform:x86 ^
  /win32manifest:app.manifest /win32icon:app.ico ^
  /out:"..\文件夹加密器.exe" ^
  Program.cs FolderCrypto.cs EncryptForm.cs DecryptForm.cs TempDecryptForm.cs HelpForm.cs CleanupHelper.cs Theme.cs IosControls.cs
```

**重新生成图标**（改了 `make_icon.cs` 后）：

```bat
cd /d "…\00\源代码"
C:\WINDOWS\Microsoft.NET\Framework\v4.0.30319\csc.exe /nologo /platform:x86 /out:make_icon.exe make_icon.cs
make_icon.exe app.ico
```

---

## 六、兼容原版 v4.6 的数据结构与算法（升级时请勿改动）

**磁盘结构（实测与原版逐字节一致）**：

```
被加密文件夹\                        ← 保留原位，设 SYSTEM 属性，显示锁图标
 ├─ desktop.ini   [HIDDEN|SYSTEM]   81 字节 GB2312
 │    [.ShellClassInfo]\r\nInfoTip=加密的文件夹\r\nIconIndex=0\r\nIconFile=文件夹加密器.exe\r\n
 ├─ Thumbs.db\    [DIR|HIDDEN|SYSTEM]
 │   ├─ desktop.ini                  65 字节，普通属性（不设隐藏）
 │   │    [.ShellClassInfo]\r\nCLSID={2227a280-3aea-1069-a2de-08002b30309d}\r\n
 │   └─ sys + U+E347 + U+E347\       ← 目录名含两个私有区不可见字符
 │       └─ system..\                ← 两个尾点（hex 2e 2e），访问需 \\?\ 前缀
 │           ├─ ps.fod                第1行=密码密文，第2行=文件夹名（GB2312 + CRLF）
 │           ├─ dir.fod               子文件夹名列表（每行一个 + CRLF，空则 0 字节）
 │           ├─ file.fod              散文件名列表（同上）
 │           └─ Thumbs.db.{d3e34b21-9d75-101a-8c3d-00aa001a1652}\
 │               └─ 内容文件夹\       [DIR|SYSTEM]
 └─ 文件夹加密器.exe
```

**密码加密算法（两段式，GB2312 编码）**：

1. 每个字节 `b → (b - 1) & 0xFF`
2. 固定替换表：`'1'→'i'`、`'5'→'K'`、`'3'→'M'`、`'7'→'N'`、`'0'→'N'`、`'6'→'8'`、`'e'→'o'`，其余字节不变

示例：`2004` → `1//3` → `i//M`。

**已通过验证**：复刻版可解密原版 v4.6 加密的样本文件夹（密码 2004）；往返加密→解密内容无损还原；磁盘结构名称与属性逐字节一致。

---

## 七、界面设计与修改指引

- **风格**：苹果设置风（纯白 / 浅灰卡片，深色为黑底深灰卡片）
- **主色**：系统蓝 `#007AFF`（深色 `#0A84FF`）；开关绿 `#34C759`；危险红 `#FF3B30`
- **底色**：`#F2F2F7` / 深色 `#000000`；卡片 `#FFFFFF` / 深色 `#1C1C1E`
- **文字渲染**：统一走 `IosCanvasForm.DrawText()`（GDI `TextRenderer`，ClearType 锐利渲染）
- **高 DPI**：设计坐标按 96 DPI 写，统一用 `Dpi.S(int)` / `Dpi.SF(float)` 放大；字体用点（pt）自动随系统 DPI 缩放
- **改界面**：对应 Form 的 `BuildLayout()`（布局）与 `OnCanvasPaint()`（绘制）；点击命中在 `OnCanvasMouseDown()`，悬停在 `OnCanvasMouseMove()`
- **改配色**：`Theme.cs`
- **帮助文案**：`EncryptForm.ShowHelp()`（使用说明）与 `DecryptForm.ShowHelp()`（特别提示）

---

## 八、版本记录

| 版本 | 日期 | 说明 |
|---|---|---|
| v1.0（第一版） | 2026-12-17 | 1:1 复刻原版 v4.6 加密/解密算法与磁盘结构；界面重做为苹果设置风（含深色模式、高 DPI 适配）；新图标（深蓝底 + 蓝文件夹 + 黄色挂锁）；帮助窗重写；去掉原版网址 |

---

## 九、归档目录说明（非构建所需）

- `归档\原版程序\`：原版 `文件夹加密器.exe`（v4.6）、`unpacked.exe`（脱壳版）、`upx.exe`
- `归档\分析脚本\`：逆向分析脚本（Python / PowerShell）
- `归档\分析报告\`：反汇编输出、字符串提取、勘验报告
- `归档\测试程序\`：开发期测试用源码与 exe
- `归档\编译日志\`：空日志 / 临时输出
- `归档\旧测试目录\`：历史加密 / 解密测试目录
