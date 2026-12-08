<div align="center">

<img src="assets/icon.png" width="120" alt="赛博牛棚图标">

# 赛博牛棚 · CyberBarn

**鼠标 100%，键盘 100%，人的精神电量 3%。**

打工人的 Windows 桌面小部件：外设电量、音量媒体、搬砖进度、便签、白噪音，还有一只陪你敲键盘的 Bongo Cat。

![Windows](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows&logoColor=white)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.x%20(系统自带)-512BD4)
![零环境安装](https://img.shields.io/badge/零环境安装-双击即用-3FBFB3)
![隐私](https://img.shields.io/badge/外设只读-按键不记录-E2795E)
![License](https://img.shields.io/badge/License-MIT-yellow)

</div>

![赛博牛棚功能总览](docs/images/overview.png)

---

## ✨ 功能

| 模块 | 能做什么 |
|---|---|
| 🔋 **外设电量** | 最多 4 个电量环（鼠标 / 键盘 / 耳机 / 手柄优先）。覆盖罗技、雷蛇、赛睿、海盗船、华硕、HyperX、VGN、迈从、ATK、狼蛛、雷柏、达尔优、Keychron 等数十个品牌的私有协议，蓝牙设备走系统原生读取。低电量变红，充电显示闪电，休眠的 2.4G 设备保留上次读数，点一下电量环强制刷新。「全部外设」面板列出每个设备的连接方式和适配程度。 |
| 🎵 **音量 & 媒体** | 音量条与系统主音量双向同步，滚轮 ±2%；上一首 / 播放暂停 / 下一首 / 静音。 |
| 💰 **牛马仪表盘** | 防窥脱敏的搬砖进度（默认不显示金额，点一下切换精确工时与金额，可选翻牌数字）；距下班 / 周五 / 发薪日 / 下一个法定节假日倒计时；带薪摸鱼计时；请假、调休一键标记。 |
| 📝 **多条便签** | 回车添加、勾选完成、置顶、5 种颜色、双击编辑、一键清除已完成，主页可预览 0~5 条。 |
| 🍅 **专注 & 声景** | 番茄专注、续命提醒（喝水 / 活动）、饭点盲盒；10 种程序化白噪音（雨夜铁皮棚、壁炉、绿皮火车……），可换成自己的 `.wav` 录音。 |
| 🐱 **Bongo Cat** | 跟着你敲键盘、点鼠标的桌面猫。键盘猫 / 标准猫两种模型，跟随光标转头、按键落爪；可拖动、滚轮缩放、镜像、置顶、点击穿透。**可选皮肤：经典白猫 / 银虎斑。** |
| 🛡️ **职场保命** | 老板键一秒伪装成 CPU / RAM 监控、防锁屏保活、一键把剪贴板洗成纯文本、点击穿透。 |
| ⚙️ **个性化** | 6 套主题（奶油牧场、赛博暗夜、极光幻紫、极简磨砂、莫兰迪抹茶、樱花奶霜），**开机自启动**，托盘菜单快捷开关。 |

### 🐱 Bongo Cat 皮肤

![Bongo Cat 皮肤对比](docs/images/skins.png)

- 在 **设置 → Bongo 猫 → 猫猫皮肤** 切换，或直接右键猫猫选择。
- 银虎斑皮肤沿用原版骨架和动作，只重绘毛色：银灰渐变、额头 M 纹、白下巴、绿眼睛、粉鼻子。
- 想自己调颜色：修改 `tools/make_bongo_skin.py` 顶部的色值后运行它，会重新生成 `assets/bongo/skins/silver/`（需要 Python + Pillow + numpy）。

---

## 🚀 快速开始

> 不需要安装 Python、Node 或 Visual Studio，只用 Windows 10/11 自带的 .NET Framework 4.x 编译器。

1. 下载或克隆本仓库。
2. 双击 **`一键打包免脚本发布版.bat`**，会在 `dist\` 生成 `CyberBarn.exe`，同时复制素材和电量引擎。
3. 双击 `dist\CyberBarn.exe`。桌面出现牛棚卡片，托盘出现小牛图标。
4. 打开设置面板，按需开启各项功能。

整个 `dist` 文件夹可以直接打包发给别人，对方双击就能用。

### exe 一生成就消失了？

这是杀毒软件误报（多为 Windows Defender 的 `Wacatac!ml` 类规则）：本机现场编译的 exe 没有数字签名，也没有下载信誉。打包脚本会自动检测并提示，处理方法任选其一：

- **Windows 安全中心** → 病毒和威胁防护 → 保护历史记录 → 找到 `CyberBarn.exe` → 还原 / 允许。
- 把项目文件夹加入排除项（管理员 PowerShell）：
  ```powershell
  Add-MpPreference -ExclusionPath "<项目文件夹路径>"
  ```
- 查看是哪条规则拦截的：
  ```powershell
  Get-MpThreatDetection | Select-Object -Last 3 | Format-List
  ```

源码完全公开，可以自行检查。

---

## 🕹️ 使用

| 操作 | 方式 |
|---|---|
| 主窗口点击穿透 | `Ctrl + Alt + L` |
| 老板键（切换伪装、停止白噪音、隐藏猫猫） | `Ctrl + Alt + B` |
| 显示牛棚 | 左键托盘小牛 |
| 托盘菜单 | 右键托盘小牛：Bongo Cat 开关、关闭猫猫穿透、请假 / 调休、置顶模式、开机自启动、退出 |
| 开机自启动 | 设置 → 常规 → 系统，或托盘菜单勾选（写入当前用户启动项，无需管理员；exe 换位置后自动修正路径） |
| Bongo Cat | 拖动移动 · 滚轮缩放 · 右键切换模型、皮肤、镜像和大小 |

**数据保存位置**：配置 `widget-config.json`、假期缓存 `holidays-cache.json`、外设识别记忆 `family-memory.json` 都放在 exe 同目录。除「开机自启动」的启动项外，不写注册表。

**排查问题**：`battery-debug.log`（电量引擎日志）、`crash.log`（界面异常日志）。

### 🔒 隐私

- 读取外设电量全程**只读**，不会改写任何外设设置。
- Bongo Cat 只在开启时通过 Raw Input 获取「哪一侧有键按下」和鼠标按键状态，**不记录、不保存任何按键内容**。
- 网络请求只有节假日数据（Nager.Date / holiday-cn），结果缓存在本地。

---

## 🧱 项目结构

```
cyber-barn/
├─ 一键打包免脚本发布版.bat   # 一键编译 + 复制资源到 dist\
├─ src/                       # C# / WPF 源码
│  ├─ MainWindow*.cs          #   主卡片、设置面板、托盘、UI 组件
│  ├─ ThemeKit.cs             #   主题与控件样式
│  ├─ BatteryBridge.cs        #   电量引擎进程托管（崩溃自动重启）
│  ├─ BongoCatWindow.cs       #   桌面猫（Raw Input + 预渲染帧 + 皮肤）
│  ├─ AutoStart.cs            #   开机自启动
│  └─ SoundscapeEngine.cs     #   程序化白噪音
├─ engine/                    # Python 电量引擎（自带便携运行库 engine/runtime）
│  ├─ providers/              #   各品牌协议实现
│  └─ families/               #   协议族探测与识别记忆
├─ assets/
│  ├─ icon.ico / icon.png
│  └─ bongo/                  # Bongo Cat 预渲染帧、按键爪子、skins/ 皮肤
├─ sounds/                    # 可选：用真实录音替换白噪音
├─ tools/make_bongo_skin.py   # 皮肤生成脚本
└─ docs/                      # 使用说明与 README 配图
```

---

## 🙏 致谢与二次开发说明

赛博牛棚基于以下开源项目二次开发，感谢原作者：

| 项目 | 用在哪里 | 许可证 |
|---|---|---|
| [**MyFinder Device Battery**](https://github.com/wushuai0802/myfinder-device-battery) | 电量引擎的基础（本仓库使用的是含 ATK A9 Plus 等补丁的定制版） | 见原仓库 |
| [**Halo Battery**](https://github.com/HeyOkay/HaloBattery) | 大量设备的私有电量协议与设备支持表 | MIT（[engine/licenses/HaloBattery-MIT.txt](engine/licenses/HaloBattery-MIT.txt)） |
| [**BongoCat**](https://github.com/ayangweb/BongoCat)（ayangweb） | Bongo Cat 的模型与美术素材，本项目将其离线预渲染为静态帧，并在此基础上生成银虎斑皮肤 | MIT（[assets/bongo/LICENSE-BongoCat.txt](assets/bongo/LICENSE-BongoCat.txt)） |
| [cython-hidapi](https://github.com/trezor/cython-hidapi) / [hidapi](https://github.com/libusb/hidapi) | 引擎的 HID 通信 | 见 `engine/runtime/hidapi-*/licenses` |
| [Nager.Date](https://date.nager.at) · [holiday-cn](https://github.com/NateScarlet/holiday-cn) | 法定节假日与调休数据 | 各自许可 |

此外，电量协议还参考了 OpenRazer、HeadsetControl、OpenMouse 等众多社区项目，逐项来源见 [engine/upstream-credits.md](engine/upstream-credits.md) 和 [engine/upstream-protocols.md](engine/upstream-protocols.md)。

此前独立的 bongo-cat 项目已合并进本仓库，作为可开关的功能。

## 📄 许可证

本项目以 [MIT](LICENSE) 许可证开源。引用的第三方代码与素材保留各自的许可证（见上表及对应 LICENSE 文件）。

---

<div align="center">

如果它让你今天的班上得开心了一点，欢迎点个 ⭐

</div>
