# 来源与制作说明

## GPT 娘原画

- 直接来源为 [weit0529/gpt-pet](https://github.com/weit0529/gpt-pet) 的 spritesheet.webp，Copyright (c) 2026 GPT Pet contributors。[上游说明](https://github.com/weit0529/gpt-pet#readme) 将宠物图集及展示素材列入 MIT 许可范围。[许可全文](gpt-pet-LICENSE.txt)
- 上游记载图像用 AI 工具生成，灵感来自社区鲸鱼娘形象及 dsh-pet，参考图片出自哔哩哔哩创作者 **@ZipZipPipe** 和 **@这个刀子真甜**。此处沿用上游的来源记录，未附带原始参考图。
- 使用的图集 SHA-256 为 868a844e88c213e44b04f6b8389ce077d8591be0df74c40bf686abcc48e47d77。左右跑步及转身帧提取为 source/SideRun.png 与 source/Turn.png。Live2D 纹理、动作展示和模型基于此图集制作。
- 本项目完成分层、补绘、绑定和桌面播放。正脸的眼睑、手臂和袖口分开驱动，双手比心增加手绘指尖轮廓，局部网格和弹簧模拟衣物与发梢。角色形象的来源归属沿用上游标注。

## 参考项目和组件

| 项目 | 用途 | 署名与许可 |
| --- | --- | --- |
| [PC2005-cloud/dsh-pet](https://github.com/PC2005-cloud/dsh-pet) | 桌宠交互灵感 | PC2005-cloud · [MIT](dsh-pet-MIT.txt) |
| [SakuraMotion/PurismCore](https://github.com/SakuraMotion/PurismCore) | PurismCore.dll 解析并驱动模型 | Sakura Motion Project · [MIT](PurismCore-LICENSE.txt) |
| [realwandering/live2d-autorig-claude](https://github.com/realwandering/live2d-autorig-claude) | 模型生成所需的 Python 代码子集 | henceketh · [MIT](autorig-LICENSE.txt) |
| [Microsoft.Web.WebView2 1.0.3537.50](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.3537.50) | 网页面板所用的 Core、WPF 和 Loader 组件 | Microsoft Corporation · [许可](WebView2-LICENSE.txt) |

本包不分发 Live2D 官方专有运行库、示例角色或第三方备用视频。产品名称、品牌与角色相关权利由各自权利人保留。若需补充或更正署名，欢迎提交 Issue。
