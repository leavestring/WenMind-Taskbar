<p align="center">
  <img src="docs/images/wenmind-logo.png" width="64" height="64" alt="WenMind 双引号标志">
</p>

<h1 align="center">WenMind</h1>

<p align="center"><a href="README.md" lang="en">English</a> · <strong>简体中文</strong></p>

<p align="center">任务栏名言，随心可见。</p>

<p align="center">
  <a href="https://github.com/leavestring/WenMind-Taskbar/releases/latest">下载 Windows x64 便携版</a> ·
  <a href="#开发与构建">从源码运行 v0.2.0</a> ·
  <a href="windows/README.zh-CN.md">Windows 使用指南</a>
</p>

![Windows 11 任务栏实机截图，WenMind 在系统托盘左侧显示一行中文名言](docs/images/wenmind-taskbar-demo.png)

WenMind 在 Windows 11 主屏任务栏的空白处显示一句中文名言。鼠标悬停就能读到全文和出处，点击短句可以打开详情卡。

## v0.2.0 界面预览

下方截图来自当前源码版。便携包的版本和功能请查看 [发布记录](https://github.com/leavestring/WenMind-Taskbar/releases)。

### 读到喜欢的句子，收藏或固定

<p align="center">
  <img src="docs/images/wenmind-reader.png" width="48%" alt="浅色详情卡展示李白的诗句，下方可收藏、复制或换一句">
  <img src="docs/images/wenmind-reader-dark.png" width="48%" alt="深色详情卡展示已收藏并固定的苏轼词句">
</p>

点爱心收藏，点图钉让这句话留在任务栏上，重启后依然保留。取消固定或点「换一句」即可恢复自动更新。详情卡跟随 Windows 切换浅色和深色主题。

### 找回看过的句子

<p align="center">
  <img src="docs/images/wenmind-library.png" width="48%" alt="我的句库，可搜索收藏与最近看过的名言，或将某句设为当前">
  <img src="docs/images/wenmind-settings.png" width="44%" alt="设置界面，展示 15 分钟刷新间隔、离线模式和复制选项">
</p>

- **句库**。从详情卡或托盘打开「我的收藏」或「最近看过」，按正文、作者或出处搜索。最近记录保留 50 条不重复的名言，点「设为当前」就能把它放回任务栏。
- **刷新频率**。默认每天更新一次，也可设为每隔 1–1440 分钟刷新。手动换句后，固定间隔重新计时。
- **离线阅读**。一言服务不可用时自动切换到内置句库。开启「仅使用本地句库」后，换句无需联网。
- **复制格式**。默认复制全文和出处，关闭「复制时附带作者与出处」即可只复制正文。

## 开始使用

1. 从 [最新发布页](https://github.com/leavestring/WenMind-Taskbar/releases/latest) 下载 Windows x64 ZIP，解压整个文件夹。升级前先从托盘退出旧版。
2. 双击 `WenMind.Daily.exe`。便携包已包含所需的 .NET 运行时。
3. 右键托盘里的双引号图标，可以打开设置、隐藏任务栏文字、切换登录时启动或退出。若找不到图标，点开托盘的 `^` 隐藏图标菜单。

当前名言、偏好设置、收藏和最近记录保存在本机的 `%LocalAppData%\WenMind\Daily` 目录中。快捷键和各数据文件的用途见 [Windows 使用指南](windows/README.zh-CN.md)。

### 显示范围

目前支持 **Windows 11 主屏的底部任务栏**。当任务栏开启自动隐藏、屏幕进入全屏或可用空间不足时，可以从托盘查看名言。Windows 快速设置也可能暂时挡住文字。本机测试中，按 `Esc` 或 `Win+A` 关闭快速设置，比再次点击右下角的托盘按钮更容易立即恢复。

## 名言来源与致谢

WenMind 接入 **一言 Hitokoto 语句 API**。应用请求 `https://v1.hitokoto.cn/` 的文学（`c=d`）与哲学（`c=k`）分类，从返回的 JSON 中读取名言、作者和出处。[一言 API 文档](https://developer.hitokoto.cn/sentence/)

感谢萌创团队运营一言公益服务，也感谢为一言语句库投稿和参与维护的贡献者。[一言 Hitokoto](https://hitokoto.cn/)

## 开发与构建

桌面应用使用 **C#、.NET 10 和 WPF**。安装 .NET 10 SDK 后，在仓库根目录执行以下命令。

```powershell
dotnet run --project windows/WenMind.Daily.csproj
```

构建自包含 Windows x64 便携包。

```powershell
dotnet publish windows/WenMind.Daily.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -o windows/dist/WenMind-Taskbar-win-x64
```

程序源码位于 [windows/](windows/)，使用与构建细节见 [Windows 说明](windows/README.zh-CN.md)。

## 许可证

MIT License © 2026 WenMind Studio
