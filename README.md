# 光标岛 · Cursor Island

在 Windows 上浏览、试用和切换 [Sweezy Cursors](https://sweezy-cursors.com/top-cursors/?page=2) 的静态和动态鼠标指针。

[下载光标岛 1.3（Windows x64）](dist/光标岛.exe?raw=true) · [使用说明](docs/使用说明.txt)

![光标岛的皮肤图库和指针大小调节面板](docs/preview.png)

## 快速开始

1. 下载并运行 **光标岛.exe**。程序使用 Microsoft Edge WebView2 运行时，当前版本未签名。
2. 在榜单中选择皮肤，也可以搜索英文关键词、粘贴单款链接，或导入本地 CUR、ANI 和单套 ZIP。
3. 点击「下载并试用」，把鼠标移到预览区，检查普通选择和链接选择两种状态。
4. 调整 16–128 px 的大小滑块。点击「仅改大小」保留正在使用的皮肤，点击「应用到系统」同时换肤和调节大小。

皮肤仅替换普通选择和链接选择两种图案。大小是 Windows 全局设置，也会影响其他系统指针。退出应用后设置仍然保留。

## 恢复原设置

点击左下角「还原系统指针」，恢复第一次应用前的设置。应用数据位于 `%LOCALAPPDATA%\CursorIsland`。请先还原指针，再删除数据目录。

## 从源码构建

在装有 .NET Framework 4.8 的 Windows x64 系统中，从仓库根目录用 PowerShell 7 运行以下命令。

```powershell
./src/build.ps1
```

构建结果位于 `outputs/光标岛.exe`。当前的预编译版放在 `dist/`。开发用的 QA 条件编译分支需要本地样本，常规构建无需启用。

| 文件 | 用途 |
| --- | --- |
| `src/App.cs` | 桌面窗口、WebView2 与应用消息处理 |
| `src/Engine.cs` | 读取榜单、下载、导入和预览 |
| `src/SystemSkin.cs` | 应用与还原系统指针 |
| `src/ui.html`、`src/mac.css`、`src/ui.js` | 中文界面与交互 |

## 第三方资源

本项目是独立的个人工具。光标按需从 Sweezy Cursors 获取，仓库不包含第三方光标包。在线功能依赖原站页面结构。项目包含 Microsoft WebView2 SDK 1.0.4402.50 的必要组件，详见 [许可证](src/web/LICENSE.txt) 与 [第三方声明](src/web/NOTICE.txt)。
