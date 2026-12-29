# AI Usage Taskbar

**在 Windows 11 任务栏左侧查看 Codex 和 Gemini 的剩余额度与重置时间。**  
See your remaining Codex and Gemini quotas in the unused space to the left of the Windows 11 Start button.

```text
        5h  72%  04/08 16:30           5h  8%  04/08 17:15
Codex                           Gemini
        周  48%  04/12 09:00           周 64%  04/13 10:00
```

以上为模拟数据。百分比表示剩余量，时间按本机时区显示。Gemini 数据来自 Antigravity 桌面端。

- 低于 10% 时用红色标记。右键可立即刷新或退出。
- 任务栏图标增多时自动缩窄，空间不足时隐藏。布局约每 4 秒重新检测一次，期间可能短暂重叠。
- 仅显示主屏幕任务栏。建议使用居中排列的 Windows 11 任务栏，开始按钮靠左时可能没有空间。
- 本项目为非官方工具，依赖 Windows 任务栏内部结构及各服务的本地接口，系统或客户端更新可能影响兼容性。

## 从源码运行 / Build and run

需要 Windows 11 x64、.NET Framework 4.8 和 PowerShell。下载源码并解压，在项目根目录运行以下命令。

```powershell
.\build.ps1
.\AIUsageWidget.exe
```

使用已登录的 Codex 桌面端或 CLI，并打开已登录的 Antigravity。可运行 `.\build.ps1 -Test` 编译并执行测试。程序没有独立主窗口，如需登录后启动，可将可执行文件的快捷方式放进 `shell:startup`。运行前请退出其他占用同一位置的额度工具。

On Windows 11 x64 with .NET Framework 4.8, extract the source and run the commands above in PowerShell. Sign in to Codex and keep Antigravity running. Use centered taskbar icons. Right-click the strip to refresh or quit. The interface uses Chinese labels. **周** means weekly. Times are local. Example values above are synthetic.

## 数据与隐私 / Data and privacy

- Codex 通过本机登录信息和 Codex app-server 获取额度。Antigravity 通过本机进程和守护进程信息定位服务，按进程、端口及回环地址检查后读取额度。部分版本仅提供本机 HTTP 接口。
- 上游代码包含其他平台的支持，任务栏版默认仅启用 Codex 和 Antigravity。工具仅显示 Gemini 对应的额度行。服务返回的其他额度组、账号名称和套餐可能包含在本地缓存中。
- 缓存目录为 `%LOCALAPPDATA%\AIUsageTaskbar`。请勿公开缓存、登录文件或真实账号截图。程序没有内置自动更新。
- Uses local sign-in state, the Codex app-server and Antigravity’s local service. Cached provider responses may include account names, plans and other quota groups. Keep the cache private. No built-in auto-updater.

## 致谢与许可 / Attribution

Based on [AI Usage Widget by MashaSupremacist](https://github.com/MashaSupremacist/ai-usage-widget/tree/5012c71d1a85c0ec29c1a6dc6ad8ffeaba4505b5). Original copyright © 2026 MashaSupremacist. Distributed under the [MIT License](LICENSE).

This adaptation adds an embedded taskbar strip, automatic sizing, local reset times, Chinese UI labels, and compatibility updates for Codex desktop and Antigravity. It is independent of the upstream project and is not affiliated with OpenAI, Google or Microsoft.
