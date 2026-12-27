# ☁️ Dot Desktop Pet

A tiny animated cloud companion for Windows. It blinks, peeks, naps, and quietly keeps you company.

一只轻巧的 Windows 桌面小云朵。无须安装，不需要 ChatGPT 登录，也不需要联网；它只是一款独立的桌宠，并不是 OpenAI 官方应用。

## 下载 / Download

**[⬇ Download Dot Pet for Windows · v5](./dist/Dot-Pet-Windows-v5.zip?raw=true)**

1. 解压 ZIP 压缩包。
2. 双击 `Dot Pet.exe` 即可运行。
3. 若旧版正在运行，先右键旧桌宠退出，再启动新版。

Windows 10/11，需 .NET Framework 4.x。程序为便携式、未签名应用；只从本仓库下载，并在运行前按需检查源码或自行编译。

## 功能 / Features

- 自由拖动，吸附左、右、下屏幕边缘；吸附后只露出小脸，不会自己脱离。
- 四档大小（55%、70%、85%、100%）。
- 自动、普通、思考、睡觉模式。手动模式持续保持。
- 随机大小眼、交替 wink、左右探看、转圈、压扁弹跳；平滑眨眼。
- 思考时看向灯泡；睡觉时闭眼并冒出逐渐淡去的绿色 Z。
- 语音输入或系统麦克风使用时自动显示 🎤；不录音、不读取声音内容。
- 自定义计时器、日程提醒、随机碎碎念。

右键桌宠即可打开菜单。个人设置保存在本机 AppData，压缩包不含个人日程、设置或账号信息。

## Build from source

在 Windows PowerShell 中从仓库根目录运行：

    .\build.ps1

生成的程序位于 `build\Dot Pet.exe`。源码使用 C#、Windows Forms 和 .NET Framework，自带绘制、动画以及系统麦克风使用状态检测功能。

See [CHANGELOG.md](CHANGELOG.md) for version history.