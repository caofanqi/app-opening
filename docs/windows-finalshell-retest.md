# Windows Codex 任务单：复测 FinalShell 和 git-cmd

请在当前 Windows 桌面实际执行以下测试，优先使用上轮的 FinalShell 4.6.5 和 Git for Windows。若某个客户端未安装或当前会话无法操作桌面，请在报告中注明，并完成其余可测项目。

## 领取复测包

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

请记录 Windows / FinalShell / Git 版本、实测包哈希、每组操作的次数和结果。失败时附窗口标题、窗口所属 EXE 相对安装目录的路径和时间线；PID 只需区分本次进程。截图裁到相关窗口，遮住终端内容和主机地址。结束时关闭测试监听、移除新增配置，并按原记录恢复原有设置及监听助手。未执行的项目写明原因。

请将报告保存为 `开场秀_Windows_Codex复测报告_v1.md`，按「操作｜实际播放次数｜最终前台窗口｜通过、失败或未测」逐项记录。在 Windows Codex 对话里贴出结论、报告路径和证据文件，供用户带回发出任务的对话。
