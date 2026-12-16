# 白龙娘 Agent 快速接入

**入口与权限**

在桌宠面板的「Agent」标签中，先选择本机可用的 Codex、DSH 或 Claude Code，再选择信任目录，确认后才会调用。点击「停止」不会回滚已执行的操作。Codex 默认只读。其他 Agent 使用本机工具自身的权限和额度，可能执行命令、写文件并保存会话。切换 Agent 会清空面板中的工作历史。

桌宠启动时检测本机命令行工具。支持 Codex 桌面版附带的 CLI 或 PATH 中的 codex.exe、使用 npm 安装并加入 PATH 的 DSH，以及 PATH 或用户目录 .local\bin 下的 claude.exe。请先在终端完成对应工具的登录，再重启桌宠。DSH 使用 headless 配置，Claude Code 使用 [CLI 打印模式](https://code.claude.com/docs/en/cli-reference)。

**外部 Agent 联动**

Codex 的外部会话会被自动识别。其他外部程序需要主动联动，请右键开启「跟随 Agent 敲键盘」开关。

**试试本地联动（不消耗模型额度）**

桌宠运行时，在 Lilac.exe 所在目录打开 PowerShell。

```powershell
.\LilacEvent.ps1 start -Id build1 -Text '开工啦'
.\LilacEvent.ps1 done -Id build1
```

`start` 表示开始、`done` 表示结束。`think`、`error`、`cancel` 也用同一 Id 发送。20 分钟无信号会自动过期。长任务重复执行 `start` 来续期。并发使用不同 Id。`say`、`wave`、`heart` 是独立表情。`say` 需 `-Text`，单行最多 80 字符，其显示受气泡开关影响。

**运行真实任务（消耗模型额度）**

此示例会把已有命令包装起来，并自动发送开始、结束。只有真实的 Agent 任务会消耗模型额度，本机事件不调用模型。请先确认当前目录。

```powershell
.\LilacEvent.ps1 -Run { dsh.cmd --profile headless "概括项目结构" }
```

**本机接口**

其他程序可以连接当前 Windows 用户的本地命名管道 LilacDragon.Events.1。每次连接发送一行 UTF-8 文本，依次为小写事件名、任务 ID、可选气泡文字，字段用两个 Tab 分开，末尾换行，不带 BOM。文字为空也保留第二个 Tab。返回单字节 1 表示接收，0 表示拒绝。仅控制状态、动作和气泡。任务 ID 用 1 到 64 位英文字母、数字或 _.:-，如 dsh:42。最多 64 个并发任务。这个接口不能启动程序或提交模型请求。关闭联动后停止接收。请勿把敏感内容放入气泡。
