# 开场秀 · App Opening

给每个桌面应用配一段自己的开场动画。比如 Gemini 用「星门回眸」，备忘录用你选的 MP4。打开开场秀可以管理所有配置，日常仍可点击原来的 App 图标。

## 下载 0.1.0 测试版

| 平台 | GitHub 下载 | Gitee 下载 | 安装 |
| --- | --- | --- | --- |
| macOS 13 及以上，Intel 或 Apple 芯片 | [Mac DMG](https://github.com/caofanqi/app-opening/raw/refs/heads/main/downloads/App-Opening-macOS-universal.dmg) | [Mac DMG](https://gitee.com/bobbycao/app-opening/raw/main/downloads/App-Opening-macOS-universal.dmg) | 打开 DMG，将 App Opening 拖到「应用程序」，再从那里打开 |
| Windows 10 / 11 x64，.NET Framework 4.8 | [Windows 便携 ZIP](https://github.com/caofanqi/app-opening/raw/refs/heads/main/downloads/App-Opening-Windows-x64.zip) | [Windows 便携 ZIP](https://gitee.com/bobbycao/app-opening/raw/main/downloads/App-Opening-Windows-x64.zip) | 完整解压到固定目录，双击 App Opening.exe，保留旁边的 Media 文件夹 |

Gitee 下载这两个大文件需要登录账号；GitHub 下载入口可以匿名使用。

Mac 测试包采用本地 ad hoc 签名，尚未公证。两端试用通过后再发布首个正式 Release。[SHA256 校验清单](downloads/SHA256SUMS.txt) · [本版验证记录](docs/compatibility.md)

## 微信公众号 · 提效宝

<details>
<summary>展开公众号二维码</summary>

用微信扫一扫，关注「提效宝」，获取波子哥的视频配套教程和资料。

![提效宝微信公众号关注二维码](docs/social/wechat-official.jpg)

</details>

## 配置第一个开场

1. 在左栏选择应用，或点「添加」选取 Mac 的 `.app`、Windows 的 `.exe` 或可解析的 `.lnk`。重复选择会定位到已有配置。
2. 在右栏选择经典版、水彩绘本、霓虹都市、换班、静音版「星门回眸」，或选择本地 MP4。点「预览动画」可以重播或返回设置。自选视频按路径引用，移动文件后可在同一处重新选择。
3. 点「保存」记住这组设置。点「启动」会保存设置、打开目标并播放动画。按 Esc 或点「跳过」即可进入目标 App。
4. 如果平时习惯从 Dock、桌面或开始菜单启动，勾选该应用的原图标监听，再点「保存」。完全退出目标 App 后，从原图标打开一次即可看到效果。切回已打开的窗口可以继续原来的工作。

每组监听默认关闭。开启第一组时注册当前用户的后台助手，关闭或移除最后一组时注销。配置中心可以关闭。移除配置只会移除开场秀里的记录。移动启动器或 Windows 便携目录前，先关闭监听，在新位置打开后再启用。

## 应用识别与交接

开场秀会查找本机的 Claude、Codex／ChatGPT、Gemini 和 Antigravity。列表使用实际客户端的名称和图标。Mac 按 Bundle ID 建组，Windows 按可执行文件路径或商店应用标识建组。Codex 与 ChatGPT 分别安装且标识不同时可分别配置。

- **Mac** 根据应用启动通知匹配 Bundle ID。应用换位置后会尝试通过系统重新定位。Gemini 的动画会向输入区域收拢，其他应用会向其真实窗口淡出。
- **Windows** 普通桌面 EXE 通过新进程和可见顶层窗口配对。同一运行实例切换窗口不会重播。可解析的快捷方式保留参数和工作目录。商店预设、带参数的快捷方式、已识别的启动壳和请求提权的程序按「仅手动启动」处理。部分第三方启动壳会另起不同名称的进程，需选取实际桌面 EXE 才能使用原图标监听。
- **网页 Gemini** 在未发现 Windows Gemini 客户端且已安装 Edge 时，提供单独的应用窗口。普通浏览器标签页不会触发 Gemini 动画。无法确定目标窗口归属时，播放器结束并关闭。

开场秀与 Antigravity Boot v1.1.0 可并存。首次打开可以导入旧版 Gemini 和 Antigravity 的动画选择。新配置的监听默认关闭，Mac 检测到旧版已监听同一应用时会提示先关闭旧监听。打开「波子哥 开源 · 去支持一下」可查看作者主页和抖音二维码。

## 从源码构建

在装有 Xcode Command Line Tools 的 Mac 上运行：

```sh
./package.sh demo
```

在安装了 .NET 8 SDK 的环境中构建 Windows 便携包：

```sh
dotnet restore Windows/AppOpening.csproj
dotnet msbuild Windows/AppOpening.csproj -t:PackageWindows -p:Configuration=Release
```

两端产物均在 `dist/`。Mac 的 `./package.sh public` 可另行构建仅含星轨素材的精简包。

## 许可

代码基于 Antigravity Boot v1.1.0，沿用 [MIT 许可证](LICENSE) 和原版权声明。**五款角色动画不开源，禁止商业使用**。允许随开场秀完整项目或安装包一同提供，分享时请保留随包说明。详见[动画使用说明](Media/ANIMATION_NOTICE.md)。
