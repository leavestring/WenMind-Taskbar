# WenMind 每日一言 · Windows 11

[English](README.md) · **简体中文**

在主屏的 Windows 11 任务栏空档显示一句中文名言。点击任务栏上的文字或托盘里的 WenMind 图标，可查看全文、作者和出处。

## 使用

1. 从 [最新 Release](https://github.com/leavestring/WenMind-Taskbar/releases/latest) 下载并解压便携包，双击 `WenMind.Daily.exe`。自包含包附带所需的 .NET 运行时。
2. 托盘里的双引号图标可能位于 Windows 的「显示隐藏的图标」菜单中。右键该图标可打开设置、显示或隐藏任务栏文字、切换登录时启动、退出。
3. 在「设置」里选择每天一次，或输入 1 到 1440 分钟的固定间隔。固定间隔从最近一次更新开始计算，手动换句会重新开始计时，重启后也会继续计时。
4. 在详情卡点「换一句」可同时更新卡片和任务栏，也可复制当前名言及出处。

### v0.2.0 句库与设置

<img src="../docs/images/wenmind-library.png" width="46%" alt="我的句库"> <img src="../docs/images/wenmind-settings.png" width="43%" alt="间隔和离线设置">

- 点击「收藏」保存当前名言。在「句库」或托盘里打开「我的收藏」或「最近看过」，按正文、作者或出处搜索。点「设为当前」可同步更新详情卡和任务栏。最近记录按正文去重，只保留最新 50 句。取消收藏不会删除最近记录。
- 点击图钉暂停自动刷新，固定状态跨重启保留。取消固定、手动换句或选用其他名言后恢复刷新。按天更新会保留到本地日期变化，固定间隔会重新计时。
- 默认请求[一言](https://developer.hitokoto.cn/sentence/)的文学和哲学分类。两秒内连续换句、遇到最近 8 句之一或网络失败时使用内置句库。请求失败后 30 秒内直接从本地换句。开启「仅使用本地句库」后停止在线请求，现有名言保留到下次更新。
- 默认复制全文和出处，可在设置中关闭「复制时附带作者与出处」。详情卡支持 `Ctrl+D` 切换收藏、`Ctrl+C` 复制、`→` 换句、`Ctrl+L` 切换句库。句库中按 `Ctrl+F` 搜索，`Esc` 返回详情卡，再按一次关闭。

当前名言、设置、收藏和最近记录分别保存在 `%LocalAppData%\WenMind\Daily` 下的 `daily.json`、`settings.json`、`favorites.json` 和 `history.json`。升级前从托盘退出旧版，再运行新目录下的程序。旧版名言和刷新设置会继续使用。

任务栏文字是程序自己的透明窗口，固定在主屏底部任务栏。关闭 Windows 快速设置时，程序会立即检查任务栏并恢复文字。Windows 仍将任务栏置于上层时，文字可能暂时被盖住。任务栏自动隐藏、全屏或空位不足时，仍可从托盘打开详情。

## 构建

可先执行 `dotnet run --project tests/WenMind.Tests.csproj -c Release` 做离线回归检查。追加 `-- --desktop` 单独测试真实桌面交互，运行前需退出其他 WenMind 实例。追加 `-- --online` 单独检查一言连接。这些检查使用临时数据目录。

从仓库根目录用 .NET 10 SDK 执行：

```powershell
dotnet build windows/WenMind.Daily.csproj
dotnet publish windows/WenMind.Daily.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -o windows/dist/WenMind-Daily-win-x64
```

便携包包含整个 `windows/dist/WenMind-Daily-win-x64` 目录。登录时启动使用当前可执行文件的位置，移动目录后可从托盘重新启用该选项。
