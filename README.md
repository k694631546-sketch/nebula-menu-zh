# Nebula Menu 汉化

为 [Nebula Menu](https://sotf-mods.com/zh/mods/nebulamods/nebula-menu)（《森林之子 / Sons Of The Forest》的全功能内置菜单）提供简体中文汉化的补丁模组（RedLoader Mod）。

> 本仓库**不包含** Nebula Menu 的原版程序集，仅是一个通过 Harmony 拦截其界面文本并替换为中文的补丁。使用前需要先安装原版 Nebula Menu。

## 功能

- 自动把 Nebula Menu 的菜单界面（建筑、作弊、物品、传送、飞行、载具、存档等 17 个页面）翻译为简体中文；
- 术语对照《森林之子》官方简体中文词表校准（原木 / 半圆木 / 木板、存档 / 载入、物品栏、上帝模式、十字弓弩、Knight V 等）；
- 覆盖设置页的配置项名称、说明与分组标签，以及物品生成页面中来自游戏数据的物品名称（666 条官方物品名，支持中文搜索）；
- 通过 Harmony 拦截 IMGUI 的 `GUI.Label` / `GUI.Button` / `GUI.Box` 文本绘制，无需修改原版 DLL；
- 把界面动态字体 `Segoe UI` 重定向为 `Microsoft YaHei`，保证中文正常显示；
- 内置界面缩放补丁：按游戏渲染分辨率、Windows DPI 缩放和系统文字大小自动放大整个菜单（文字、控件与面板同步），并支持在游戏内模组设置中手动微调；
- 词典内嵌在补丁 DLL 中，安装后即用，无需额外文件。

## 工作原理

Nebula Menu 使用 Unity 的 IMGUI（`OnGUI` + `GUI.*`）绘制界面。本补丁：

1. 用 `[HarmonyPatch]` 拦截 `GUI.Label/Button/Box` 的字符串与 `GUIContent` 重载，在绘制前把文本交给 `Localization.Tr()` 翻译；
2. 拦截 `Font.CreateDynamicFontFromOSFont`，把 `"Segoe UI"` 替换为 `"Microsoft YaHei"`（Windows 自带中文字体）；
3. 采用「整串精确匹配 → 动态文本模板 → 带词边界的片段替换」三阶段策略，避免短单词（On / To / All / Log / Key 等）作为子串污染其他文本；
4. 在 `NebulaMenu.Items.Load` 之后用反射把物品列表的标题替换为官方中文名，并把中文追加到搜索字段中。
5. 用 Harmony Transpiler 替换 `NebulaMenu.Menu.DrawMenu` 中读取 `Settings.Scale.Value` 的指令，把最终缩放倍率改为「原版菜单大小 × 自动适配倍率 × 手动倍率」。`GUI.matrix`、居中计算和控件尺寸共用同一倍率，因此文字和 UI 框会等比例放大且始终居中。

## 界面缩放（自动 + 手动）

汉化补丁同时是 Nebula Menu 的界面缩放增强模组：

- **自动适配**：读取游戏渲染分辨率（`Screen.width/height`）、Windows 系统 DPI 缩放（96/125/150/175/200%）和 Windows「文本大小」辅助功能设置（`TextScaleFactor`），自动计算附加倍率；1080p / 100% / 100% 文本时保持 1.0 倍，高分屏、高 DPI 或放大系统文字时会按强度放大。
- **手动调整**：在游戏内 **模组管理器 → 模组 → Nebula Menu 汉化 → 设置** 中有三项：
  - `自动适配界面缩放`（开关，默认开）
  - `自动缩放强度`（0.50–1.60，默认 1.00）
  - `手动缩放倍率`（0.50–2.00，默认 1.00）
- 原版 Nebula Menu「设置」页里的 `菜单大小 / Menu size` 滑条仍然有效，并作为缩放的基础倍率。
- 最终倍率示例（本机实测）：3200×2136、Windows 200% 缩放、系统文字 100%、原版菜单大小 1.60 时，自动倍率 1.699，最终 2.72×，菜单文字与边框清晰且完整显示在屏幕内。
- 设置会保存到 `UserData/_Redloader.cfg` 的 `[NebulaMenuZh]` 段，下一次启动继续生效。

## 安装

1. 安装 [RedLoader](https://github.com/ToniMacaroni/RedLoader) 与原版 [Nebula Menu](https://sotf-mods.com/zh/mods/nebulamods/nebula-menu)；
2. 下载本仓库的 [Release](https://github.com/k694631546-sketch/nebula-menu-zh/releases) 中的 `nebula-menu-zh-1.2.0.zip`（或单独的 `NebulaMenuZh.dll`）；
3. 解压 zip 到游戏根目录（即包含 `SonsOfTheForest.exe` 的目录），会自动得到 `Mods/NebulaMenuZh.dll` 与 `Mods/NebulaMenuZh/manifest.json`；若手动安装，则把 `NebulaMenuZh.dll` 放入游戏根目录的 `Mods\`，把 `manifest.json` 放入 `Mods\NebulaMenuZh\`。

最终结构：

```
Mods/                              （游戏根目录下）
    ├── NebulaMenu.dll              ← 原版 Nebula Menu
    ├── NebulaMenu/
    │   └── manifest.json           ← 原版 Nebula Menu 清单
    ├── NebulaMenuZh.dll            ← 本汉化补丁
    └── NebulaMenuZh/
        └── manifest.json           ← 本汉化补丁清单
```

安装后，打开游戏的 Mod 管理器（MODS 页面）即可在已安装模组列表中看到「Nebula Menu 汉化」。

## 构建

需要 .NET 6 SDK，以及本机已安装《森林之子》与 RedLoader。

```powershell
.\build.ps1 -GamePath "F:\SteamLibrary\steamapps\common\Sons Of The Forest"
```

或者直接：

```powershell
dotnet build NebulaMenuZh\NebulaMenuZh.csproj -c Release `
  -p:GamePath="F:\SteamLibrary\steamapps\common\Sons Of The Forest" `
  -p:ProjectAlias="_Redloader"
```

构建完成后，`NebulaMenuZh.dll` 与 `manifest.json` 会自动拷贝到游戏根目录的 `Mods\` 目录。

## 词典

翻译词典以「编译期内嵌字典」形式包含在补丁 DLL 中，**不依赖任何运行时 JSON 库**：

- `NebulaMenuZh/zh.json` —— 人类可读的界面翻译源文件（816 条，简体中文）；
- `NebulaMenuZh/ZhDict.Designer.cs` —— 由 `zh.json` 生成的 C# 字典（构建时直接编译进 DLL）；
- `NebulaMenuZh/items.json` —— 物品名对照表（666 条，取自游戏官方简中物品词条）；
- `NebulaMenuZh/ItemZh.Designer.cs` —— 由 `items.json` 生成的物品名字典；
- `NebulaMenuZh/Localization.cs` —— 翻译引擎（整串 / 模板 / 片段三阶段，带词边界保护）；
- `NebulaMenuZh/ItemsPatch.cs` —— 物品列表汉化补丁；
- `NebulaMenuZh/ScaleManager.cs` —— 界面/文字缩放增强：自动适配、手动倍率配置项与 `DrawMenu` Transpiler；

如需增改翻译，编辑 `zh.json` / `items.json` 后重新生成对应 `*.Designer.cs` 并构建即可。术语表参见 [`translation-glossary.md`](translation-glossary.md)。

## 致谢

- 原版 [Nebula Menu](https://sotf-mods.com/zh/mods/nebulamods/nebula-menu) 作者 Rias (NebulaMods)；
- [RedLoader](https://github.com/ToniMacaroni/RedLoader) 团队。

## 许可证

[MIT](LICENSE)
