# 开场秀 · App Opening

给每个桌面应用配一段自己的开场动画。比如 Gemini 用「Gemini娘·星门回眸」，备忘录用你选的 MP4。打开开场秀可以管理所有配置，日常仍可点击原来的 App 图标。

## 下载 0.1.0 测试版

**v0.1.0-beta.1** · [GitHub 测试版发行页](https://github.com/caofanqi/app-opening/releases/tag/v0.1.0-beta.1) · [Gitee 测试版发行页](https://gitee.com/bobbycao/app-opening/releases/tag/v0.1.0-beta.1)

| 平台 | GitHub 下载 | Gitee 下载 | 安装 |
| --- | --- | --- | --- |
| macOS 13 及以上，Intel 或 Apple 芯片 | [Mac DMG](https://github.com/caofanqi/app-opening/releases/download/v0.1.0-beta.1/App-Opening-macOS-universal.dmg) | [Mac DMG](https://gitee.com/bobbycao/app-opening/releases/download/v0.1.0-beta.1/App-Opening-macOS-universal.dmg) | 打开 DMG，将 App Opening 拖到「应用程序」，再从那里打开 |
| Windows 10 / 11 x64，.NET Framework 4.8 | [Windows 便携 ZIP](https://github.com/caofanqi/app-opening/releases/download/v0.1.0-beta.1/App-Opening-Windows-x64.zip) | [Windows 便携 ZIP](https://gitee.com/bobbycao/app-opening/releases/download/v0.1.0-beta.1/App-Opening-Windows-x64.zip) | 完整解压到固定目录，双击 App Opening.exe，保留旁边的 Media 文件夹 |

下载后可用同一发行版的 SHA256 清单校验安装包。[GitHub 校验文件](https://github.com/caofanqi/app-opening/releases/download/v0.1.0-beta.1/SHA256SUMS.txt) · [Gitee 校验文件](https://gitee.com/bobbycao/app-opening/releases/download/v0.1.0-beta.1/SHA256SUMS.txt)

**Windows 兼容性测试包**（`3515e26`）包含 FinalShell 修复、商店版 ChatGPT 监听和「创建桌面启动图标」。试用这三项请下载此 ZIP，并使用对应的校验清单。[GitHub 下载](https://github.com/caofanqi/app-opening/raw/3515e268e20b01c6b4bbdfe749a7c29257e6feed/downloads/App-Opening-Windows-x64.zip) · [Gitee 下载](https://gitee.com/bobbycao/app-opening/raw/3515e268e20b01c6b4bbdfe749a7c29257e6feed/downloads/App-Opening-Windows-x64.zip) · [校验清单](https://github.com/caofanqi/app-opening/blob/3515e268e20b01c6b4bbdfe749a7c29257e6feed/downloads/SHA256SUMS.txt)

Mac 测试包采用本地 ad hoc 签名，尚未公证。[本版验证记录](docs/compatibility.md)

### Mac 首次打开

1. 从上方发行页下载 DMG 和 `SHA256SUMS.txt`。在下载目录执行 `shasum -a 256 App-Opening-macOS-universal.dmg`，与清单中同名文件的值核对。两者一致后，打开 DMG，将 **App Opening** 拖入「应用程序」，再从「应用程序」双击它。
2. 如果直接看到「开场秀 · App Opening」配置中心，安装就完成了。在 macOS 15.5 上，通过浏览器首次打开此测试版可能出现「未打开“App Opening.app”」，提示 Apple 无法验证它是否包含恶意软件。此时点 **「完成」**。
3. 如果你信任这份测试版，打开 **系统设置 → 隐私与安全性**，向下找到「安全性」里的「已阻止“App Opening.app”以保护 Mac」，点旁边的 **「仍要打开」**。
4. 在「打开“App Opening.app”？」确认框中再点一次 **「仍要打开」**，按系统提示使用管理员触控 ID 或管理员密码。其他 macOS 版本的确认按钮也可能叫「打开」。这项许可只针对这个 App。[Apple 官方操作说明](https://support.apple.com/zh-cn/102445)

如果校验值不一致，或系统提示 App「已损坏」或「将损坏你的电脑」，请停止安装，重新核对发行包。

### 一句话发给 Agent

> 请帮我安装开场秀（https://github.com/caofanqi/app-opening 或 https://gitee.com/bobbycao/app-opening），根据这台电脑的系统下载 README 中对应的安装包，用同一版本的 SHA256 清单校验，安装后打开配置中心。

## 波子哥 开源 · 去支持一下

开源不易，喜欢开场秀的话，欢迎关注支持一下。

<table>
<thead><tr><th>平台</th><th>主页</th><th>二维码名片</th></tr></thead>
<tbody>
<tr>
  <td>抖音</td>
  <td><a href="https://www.douyin.com/user/MS4wLjABAAAAqfTLdIWYEIvollbyqL6yeU2anTbgSXkD_2-N-FNuztk">波子哥 · BobbyCao</a></td>
  <td><details><summary>查看二维码</summary><img src="docs/social/douyin.png" width="220" alt="抖音 · 波子哥 · BobbyCao二维码"></details></td>
</tr>
<tr>
  <td>B 站</td>
  <td><a href="https://b23.tv/X2NEjU0">波子哥Bobby</a></td>
  <td><details><summary>查看二维码</summary><img src="docs/social/bilibili.png" width="220" alt="B 站 · 波子哥Bobby二维码"></details></td>
</tr>
<tr>
  <td>小红书</td>
  <td><a href="https://www.xiaohongshu.com/user/profile/609b1a310000000001006e90">波子哥 · 1140612912</a></td>
  <td><details><summary>查看二维码</summary><img src="docs/social/xiaohongshu.jpg" width="220" alt="小红书 · 波子哥 · 1140612912二维码"></details></td>
</tr>
<tr>
  <td>快手</td>
  <td><a href="https://v.kuaishou.com/f/YgB4QAlJD">波子哥 · 2319178813</a></td>
  <td><details><summary>查看二维码</summary><img src="docs/social/kuaishou.jpg" width="220" alt="快手 · 波子哥 · 2319178813二维码"></details></td>
</tr>
<tr>
  <td>微信公众号</td>
  <td><a href="http://weixin.qq.com/r/mp/mRF7Y-XEMahOrbEA90SL">提效宝</a></td>
  <td><details><summary>查看二维码</summary><img src="docs/social/wechat-official.jpg" width="220" alt="微信公众号 · 提效宝二维码"></details></td>
</tr>
</tbody>
</table>

### ☕ 请波子哥喝杯咖啡

开源不易，支持一杯咖啡，给牛马上上动力！

<img src="docs/social/wechat-tip.png" width="240" alt="波子哥的微信赞赏码">

## 配置第一个开场

1. 在左栏选择应用，或点「添加」选取 Mac 的 `.app`、Windows 的 `.exe` 或可解析的 `.lnk`。重复选择会定位到已有配置。
2. 在右栏按角色名选择内置动画，也可选择本地 MP4。Gemini娘有「经典版」「水彩绘本」「霓虹都市」「换班」「星门回眸」五款。新增配置时，Codex／ChatGPT 默认选择「银白龙娘·雨夜赛璐璐」，Claude 默认选择「Claude娘·铅笔原画」，DSH 默认选择「鲸鱼娘·雨夜赛璐璐」，也可切换到「鲸鱼娘·新艺术彩窗」。已保存的选择优先。点「预览动画」可以重播或返回设置。自选视频按路径引用，移动文件后可在同一处重新选择。
3. 点「保存」记住这组设置。点「启动」会保存设置、打开目标，并从第一帧开始全屏播放动画。按 Esc 或点「跳过」即可进入目标 App。
4. 如果平时习惯从 Dock、桌面或开始菜单启动，勾选该应用的原图标监听，再点「保存」。完全退出目标 App 后，从原图标打开一次即可看到效果。切回已打开的窗口可以继续原来的工作。

每组监听默认关闭。开启第一组时注册当前用户的后台助手，关闭或移除最后一组时注销。配置中心可以关闭。移除配置只会移除开场秀里的记录。移动启动器或 Windows 便携目录前，先关闭监听，在新位置打开后再启用。

「经典版」带有普通话女声“即刻出发”。其余八段均为静音版。

## 应用识别与交接

开场秀会查找本机的 Claude、Codex／ChatGPT、Gemini、Antigravity 和 DeepSeek Harness（DSH）桌面客户端。列表使用实际客户端的名称和图标。Mac 按 Bundle ID 建组，Windows 按可执行文件路径或商店应用标识建组。Codex 与 ChatGPT 分别安装且标识不同时可分别配置。

DSH 可以选用共用片库或本地 MP4。Windows 上测试原图标冷启动时，请先从系统托盘退出 DeepSeek Harness，再重新打开。

在 Windows 配置中心选中应用和动画，点 **创建桌面启动图标**。以后双击桌面的「应用名（先播动画）」即可。开场秀先显示动画，播放期间启动应用，主窗口就绪后在动画末尾交接。按 Esc 可提前跳过，已打开的受支持应用会直接切回。原应用图标仍使用窗口出现后触发的监听模式。

- **Mac** 根据应用启动通知匹配 Bundle ID。应用换位置后会尝试通过系统重新定位。Gemini 的动画会向输入区域收拢，其他应用会向其真实窗口淡出。
- **Windows** 普通桌面 EXE 通过新进程和可见顶层窗口配对。同一运行实例切换窗口不会重播。可解析的快捷方式保留参数和工作目录。对于商店版 ChatGPT（`OpenAI.Codex_2p2nqsd0c76g0!App`），监听器同时核对客户端进程名和 Windows 应用标识，识别其可见主窗。启用并保存后，从原图标冷启动可触发动画。其他商店预设、带参数的快捷方式、已识别的启动壳和请求提权的程序按「仅手动启动」处理。部分第三方启动壳会另起不同名称的进程，需选取实际桌面 EXE 才能使用原图标监听。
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

代码基于 Antigravity Boot v1.1.0，沿用 [MIT 许可证](LICENSE) 和原版权声明。两款鲸鱼娘动画以 [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans) 提供，可按许可署名、非商业分享与改编。角色设计为 ZipZipPipe，原型为上善无形。其余七款角色动画不开源，禁止商业使用。具体参考图来源及待核实事项见[动画使用说明](Media/ANIMATION_NOTICE.md)。
