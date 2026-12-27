# FF14投影台&收藏柜整理助手

这是 **FF14投影台&收藏柜整理助手** 的完整源码仓库，同时也是 Dalamud (Soil) 第三方插件分发仓库。

本仓库包含网页、原始客户端和 Dalamud 插件工程。项目源码已经复制到本仓库独立维护；日常构建、修改和发布不需要检出或下载 FreezeNovo 的仓库。

## 目录

- `web/`：网页前端源码。六个结果区域的默认展开偏好保存在浏览器 `localStorage` 中。
- `client/`：原始投影台数据分析客户端源码。
- `plugin/`：Dalamud API 15 / .NET 10 插件工程，负责注册 `/dresser`、读取游戏数据并提供本地网页。
- `.github/workflows/release.yml`：从本仓库源码构建网页、编译插件并发布 Release。
- `pluginmaster.json`：Dalamud 第三方插件仓库索引。

## 网页默认展开行为

首次打开网页时，六个折叠区域全部收起。右侧「自动刷新数据」下面有「每次打开网页默认展开：」设置，可以分别勾选六个区域。设置会保存在当前网页来源的浏览器本地存储中，并在下一次打开网页时生效；更改勾选不会立即改变当前页面的展开状态。

## 安装与使用

1. 在游戏中输入 `/xlplugins` 打开 Dalamud 插件安装器。
2. 在设置的第三方插件仓库中添加索引：
   `https://raw.githubusercontent.com/TTxxxz/ffxiv-dresser-analyze-repo/main/pluginmaster.json`
3. 刷新插件列表，搜索「FF14投影台&收藏柜整理助手」并安装。
4. 登录角色后，在聊天框输入 `/dresser` 打开本地网页。

网页服务只在输入 `/dresser` 后启动，并绑定本机回环地址。

## 本地构建

### 网页

需要 Node.js 20 或更新版本：

```powershell
cd web
npm ci
npm run build
```

### Dalamud 插件

需要 .NET 10 SDK。NuGet 源配置位于 `plugin/NuGet.config`：

```powershell
dotnet restore plugin/ffxiv-dresser-analyze-plugin.csproj --configfile plugin/NuGet.config
dotnet build plugin/ffxiv-dresser-analyze-plugin.csproj --configuration Release --no-restore
```

先构建网页，再构建插件；插件项目会将 `web/dist/index.html` 嵌入 DLL。

## 发布

向本仓库推送形如 `v1.0.2` 的 tag 后，GitHub Actions 会构建网页和插件，生成名为 `ffxiv-dresser-analyze.zip` 的 Release 附件。插件索引使用 Releases 的 latest 下载地址，因此无需更换玩家已经添加的仓库 URL。

## 来源与许可

项目的原始网页和客户端代码基于 [FreezeNovo/ffxiv-dresser-analyze](https://github.com/FreezeNovo/ffxiv-dresser-analyze) 的 `local/shop-marker-import` 分支复制并在本仓库独立维护。原项目及本修改遵循 MIT License，见 [LICENSE.txt](LICENSE.txt)。原作者署名和项目许可予以保留。
