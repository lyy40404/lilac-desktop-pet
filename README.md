# Lilac · 白龙娘桌宠

一只住在 Windows 桌面上的白龙娘。平时她会眨眼、散步，偶尔瞥一眼鼠标。Agent 忙起来时，她会坐下敲键盘，偶尔冒一句「小爪子，跟上脑子呀」。

**原画出处**　GPT 娘图集来自 [weit0529/gpt-pet](https://github.com/weit0529/gpt-pet)，署名 **GPT Pet contributors**。上游列出的参考图创作者为哔哩哔哩的 **@ZipZipPipe** 和 **@这个刀子真甜**。感谢原作者和社区贡献者。[完整引用及许可](credits/ATTRIBUTION.md)

![敲键盘、开心两连跳和双手比心](docs/poses.png)

[观看拖动侧跑与水平转身预览](docs/level-turn.mp4) · 8.6 秒，含正常速度与 0.25 倍慢放

## 开始使用

1. 在 Windows x64 上[下载完整 ZIP](https://github.com/lyy40404/lilac-desktop-pet/archive/refs/heads/main.zip)，解压到可写目录。保留 DLL 和 Live2D 文件夹。基础动画使用 .NET Framework 4.8，无需另装宠物图集、Python 或 FFmpeg。
2. 双击 **Lilac.exe**。程序未签名，也可以按下方说明自行编译。
3. 按住角色拖动，单击打开聊天或工作面板。右键可以切换活动程度、点播动作、控制微风与气泡。托盘菜单可以找回窗口或退出。

公开包提供白龙娘原画版。备用高清皮肤、第三方视频包及外部参考图均未收录。此为社区项目，与 OpenAI 无隶属关系。

## 她会做什么

- **待机与散步**　正脸紫瞳，呼吸和眨眼独立计时。鼠标移近时偶尔瞥一眼，约 0.64 秒后收回。左右侧跑各使用八帧原画。
- **拖动与转身**　按住角色左右拖动，她会顺着方向跑。竖直拖动保持朝向，轻微抖动不会触发掉头。反向拖动时会经过正脸，松手后约 0.3 秒收步转回正面，视线保持水平。如果 Codex 还在工作，她会接着敲键盘。
- **互动**　右键选择「小动作 → 开心两连跳」或「双手比心」。两种挥手招呼均约 2.2 秒。头发、裙摆和尾巴随动作及风势回摆。
- **Codex 联动**　默认启用「跟随 Agent 敲键盘」。程序在本机只读检查 CODEX_HOME 下 sessions 目录的任务事件头，默认路径为 %USERPROFILE%\.codex\sessions。监听器不上传会话。多个任务结束后收起键盘。无记录的任务可能无法识别，文件连续 20 分钟不更新时会停止打字。可在右键菜单关闭监听。
- **聊天与工作**　聊天面板使用 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) 打开 ChatGPT 官网，需要自行登录和确认发送。在「Agent」标签中可选择本机已安装的 Codex、DSH 或 Claude Code。确认任务前请核对目录、账号和权限。Codex 默认只读，其他工具沿用各自的权限。设置、网页资料和默认工作区保存在 %LOCALAPPDATA%\LilacDragon。
- **接入其他 Agent**　[快速接入指南](Agent接入.md)包含安装识别方式和示例。通过 [LilacEvent.ps1](LilacEvent.ps1) 发送开始、思考、完成等事件，也可以单独让她挥手、比心或说句话。状态联动在本机运行，不消耗模型额度。提交真实任务会使用所选工具的额度。

![原画版动作分镜](docs/motion.png)

## 从源码构建

在项目根目录打开 PowerShell，退出正在使用同一目录的桌宠后运行下列命令。构建脚本调用系统的 64 位 .NET Framework C# 编译器，使用仓库内的 WebView2 程序集。

~~~powershell
powershell -NoProfile -File .\source\build.ps1
.\Lilac.exe
~~~

运行窗口测试时，请先创建一个空的 qa 目录，再执行下列命令。测试会暂时显示桌宠和面板，使用模拟任务事件，不会提交线上任务。完成后查看 check.png.ok 或 check.png.error。check.png.agents 记录本地回显、停止任务、切换工具和并发联动测试结果。

~~~powershell
New-Item -ItemType Directory -Path .\qa
.\Lilac.exe --ui-test "$PWD\qa\check.png"
~~~

[LiveMotion.cs](source/LiveMotion.cs) 控制动作节奏，[SecondaryMotion.cs](source/SecondaryMotion.cs) 处理网格和惯性，[CodexActivity.cs](source/CodexActivity.cs) 负责本地任务检测。局部动态由播放器计算，单独打开模型不会看到全部效果。

[Dragging.cs](source/Dragging.cs) 区分单击和拖动，[LevelTurn.cs](source/LevelTurn.cs) 按落脚姿势和眼睛位置衔接侧脸、斜侧脸与正脸。窗口测试还会生成 check.png.drag 和 check.png.flow，分别记录拖动检查结果及转身时眼睛高度的采样数据。

需要重新生成模型时，准备 Python 3、NumPy、FFmpeg 和上游原图集。指定一个尚不存在的输出目录。日常使用可跳过这一步。

~~~powershell
powershell -NoProfile -File .\source\original\BuildModel.ps1 -Sheet .\spritesheet.webp -Out .\rebuilt
~~~

上游图集的 [MIT 许可](credits/gpt-pet-LICENSE.txt) 和运行组件的许可分别保留。仓库未对全部代码、角色设计或第三方商标统一授予新许可。详见[来源与制作说明](credits/ATTRIBUTION.md)。
