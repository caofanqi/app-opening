# Windows Codex 任务单：在本机完善开场秀的 Windows 兼容性

你负责 Windows 端的复现、源码修改、编译、桌面回归和交付。先用下面的基线包验证真实 FinalShell 4.6.5 的冷启动、窗口交接和 git-cmd 的单次播放。基线通过的场景保留实测结果；能稳定复现的问题，直接在这台 Windows 上改代码，用相同操作对照修复前后表现。

## 从源码接手

在已有的开场秀仓库中使用包含 `f424ed2` 的最新 `main`；若本机没有仓库，从 [GitHub](https://github.com/caofanqi/app-opening) 或 [Gitee](https://gitee.com/bobbycao/app-opening) 克隆。记录起始提交，在独立的 `codex/windows-compat` 分支工作，保留已有未提交改动。已有桌面测试和待验项目见[验证记录](compatibility.md#windows)。

遇到漏播或抢焦点，先记录快捷方式的实际目标、启动 EXE、可见主窗的所属进程和焦点时间线，再检查 `Windows/Target.cs`（窗口归属）、`Observer.cs`（监听与去重）、`Launcher.cs`（播放与交接）。重复添加后选中项异常时，检查 `Manager.cs` 和 `Profiles.cs`。复用现有匹配与去重规则，避免将另一应用或另一套 Java 的窗口误当目标。

## 领取基线包

下载提交 `f424ed2` 的便携 ZIP，核对下列 SHA256。已发布的 `v0.1.0-beta.1` 可用于对照。[GitHub 下载](https://github.com/caofanqi/app-opening/raw/f424ed2beb408dbb4cb2305dafe5aafe02dd8c4a/downloads/App-Opening-Windows-x64.zip) · [Gitee 下载](https://gitee.com/bobbycao/app-opening/raw/f424ed2beb408dbb4cb2305dafe5aafe02dd8c4a/downloads/App-Opening-Windows-x64.zip)

```powershell
Get-FileHash -Algorithm SHA256 .\App-Opening-Windows-x64.zip
```

预期值为 `583e59364bc0ad482552b400206c8018c9a1081d6f0a11ef4850c3cd52305ef8`。完整解压到固定的新目录，保留 Media。记录原配置、监听状态和登录启动项。各版本共用监听助手，请先在旧配置中心暂停原有监听，再退出旧版，等旧助手退出后启动新包。启用测试监听后，用任务管理器的「打开文件所在的位置」核对配置中心和带 `--observe` 的助手都来自新目录。

## 桌面操作

| 场景 | 操作与预期 |
| --- | --- |
| FinalShell 原图标 | 配置项选原来的 `finalshell.exe` 和「星门回眸」，启用监听并保存。正常退出 FinalShell（含托盘），从桌面或开始菜单原图标打开。记录主窗出现时间、实际播放次数、最终前台窗口和对应进程。预期只有一次动画，交接到 FinalShell 主窗。在本地界面点开菜单验证可操作，别在远程终端输入命令。 |
| 帮助窗、重复启动与退出重开 | 播放中再次点图标，打开帮助窗、切走再切回。记录每一步是否重播。完全退出后再冷启动一次，预期新一轮仍只播放一次。若无法实际点击快捷方式，注明替代入口。 |
| git-cmd 对照 | 为原 `git-cmd.exe` 选择另一段易区分的动画并启用监听。分别测试原图标冷启动、启动中再点图标、切回已有窗口、从配置中心手动启动。逐项记录播放次数，预期分别为一次、整轮共一次、零次、一次。两轮分别让动画自然结束、按 Esc 跳过，再在本地命令行键入一个字符后退格，核对焦点。 |
| 其他 Java 程序 | 若已有另一套 Java GUI，单独启动它并切换其窗口，预期不会触发 FinalShell 动画。 |

完成上表后，按本机实际安装情况检查普通 EXE、带参数或工作目录的快捷方式，以及 Claude、Codex／ChatGPT、Gemini、Antigravity、DSH 的 Windows 桌面客户端。记录真实安装形态、界面标示和触发结果。额外复核上轮报告中的重复添加问题：从 B 再次选择已添加的 A，确认列表数量不变且选中项切回 A。已复现的 Windows 兼容问题纳入本次修复；未安装的客户端标记为未测。

## 编译并复验修复包

在仓库根目录使用 .NET 8 SDK 构建 x64 便携包：

```powershell
dotnet restore Windows/AppOpening.csproj
dotnet msbuild Windows/AppOpening.csproj -t:PackageWindows -p:Configuration=Release
Get-FileHash -Algorithm SHA256 .\dist\App-Opening-Windows-x64.zip
```

把刚生成的 ZIP 完整解压到另一个目录，确认配置中心和监听助手来自该目录，再重跑失败用例、FinalShell 和 git-cmd 对照用例。核对包中 EXE、九个内置 MP4 与随包许可说明。若基线已通过且没有复现其他问题，交回基线包哈希和记录即可。

请记录 Windows / FinalShell / Git 版本、实测包哈希、每组操作的次数和结果。失败时附窗口标题、窗口所属 EXE 相对安装目录的路径和时间线；PID 只需区分本次进程。截图裁到相关窗口，遮住终端内容和主机地址。结束时关闭测试监听、移除新增配置，并按原记录恢复原有设置及监听助手。未执行的项目写明原因。

请将报告保存为 `开场秀_Windows_Codex复测报告_v1.md`，按「操作｜修复前｜修复后实际播放次数｜最终前台窗口｜通过、失败或未测」逐项记录，并更新 `docs/compatibility.md`。如有改动，将源码与验证记录提交到工作分支，交回起始与最终提交号及可应用的源码补丁（可用 `git diff --binary --output=Windows-compat.patch 起始提交 HEAD`）。在 Windows Codex 对话里给出补丁、修复 ZIP、SHA256 和报告的实际位置，方便用户转交合并。
