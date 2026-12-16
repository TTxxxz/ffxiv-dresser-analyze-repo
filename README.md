# FF14投影台&收藏柜整理助手 — Dalamud 第三方插件仓库

本仓库是 `FF14投影台&收藏柜整理助手` 的 Dalamud 第三方插件仓库（API 15 / .NET 10 / x64）。
仓库根目录的 `pluginmaster.json` 是第三方插件仓库索引，实际 DLL 压缩包放在 GitHub Releases。

## 通过第三方仓库安装

1. 在游戏聊天框输入 `/xlplugins` 打开 Dalamud 插件安装器，点击右上角设置（齿轮）。
2. 进入 **Experimental / 实验性功能**，找到 **Custom Plugin Repositories / 自定义插件仓库 / 第三方插件仓库**，点击 `+`。
3. 粘贴本仓库的插件索引直链，启用并保存。链接格式为：

   `https://raw.githubusercontent.com/<GitHub用户名>/<仓库名>/main/pluginmaster.json`

   必须指向 raw 的 `pluginmaster.json`，不是 GitHub 仓库主页。
4. 刷新插件列表，搜索 **FF14投影台&收藏柜整理助手**，安装 **v1.0.1.0** 并启用。

> 如果此前用开发者模式安装过同名插件（InternalName：`ffxiv-dresser-analyze`），请先在 `/xlplugins` 中卸载开发插件，
> 再到 `/xlsettings` 的 Dev Plugin Locations 中移除旧目录并重启游戏，避免同一 InternalName 冲突。
> 通过本仓库安装后由 Dalamud 正常加载，不需要开发者模式，也不需要添加开发插件目录。

## 使用

- 插件加载时只注册 `/dresser` 聊天命令，不会启动网页服务、读取游戏内存或打开浏览器。
- 在游戏聊天框输入 `/dresser` 后，才懒初始化并打开本地网页：`http://127.0.0.1:8014/`；
  8014 被占用时依次尝试 8015–8034，并在聊天框输出实际地址。
- 请先登录角色，并至少在游戏内打开过一次“投影台”或“收藏柜”。
- 网页只绑定本机回环地址，数据只在本机读取和展示。

## 版本

- v1.0.1.0（2026-12-17）：首个通过第三方插件仓库发布的版本；修复装备图标不显示，保留仅聊天命令触发网页的行为。
- 适用 Dalamud API 15（已在 Dalamud 15.0.4.3 / .NET 10 x64 上构建）。

## 许可与声明

- 本插件基于原项目 Asvel/ffxiv-dresser-analyze 修改，MIT License，许可证见仓库根目录 `LICENSE.txt`。
- 本插件是社区工具，非 SQUARE ENIX 官方产品。
- FINAL FANTASY 是 Square Enix Holdings Co., Ltd. 的注册商标。
