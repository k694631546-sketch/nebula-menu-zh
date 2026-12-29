# Nebula Menu 汉化

为 [Nebula Menu](https://sotf-mods.com/zh/mods/nebulamods/nebula-menu)（《森林之子 / Sons Of The Forest》的全功能内置菜单）提供简体中文汉化的补丁模组（RedLoader Mod）。

> 本仓库**不包含** Nebula Menu 的原版程序集，仅是一个通过 Harmony 拦截其界面文本并替换为中文的补丁。使用前需要先安装原版 Nebula Menu。

## 功能

- 自动把 Nebula Menu 的菜单界面（建筑、作弊、物品、传送、飞行、载具、存档等 17 个页面）翻译为简体中文；
- 术语对照《森林之子》官方简体中文词表校准（原木 / 半圆木 / 木板、存档 / 载入、物品栏、上帝模式、十字弓弩、Knight V 等）；
- 覆盖设置页的配置项名称、说明与分组标签，以及物品生成页面中来自游戏数据的物品名称（666 条官方物品名，支持中文搜索）；
- 通过 Harmony 拦截 IMGUI 的 `GUI.Label` / `GUI.Button` / `GUI.Box` 文本绘制，无需修改原版 DLL；
- 把界面动态字体 `Segoe UI` 重定向为 `Microsoft YaHei`，保证中文正常显示；
- 词典内嵌在补丁 DLL 中，安装后即用，无需额外文件。

## 工作原理

Nebula Menu 使用 Unity 的 IMGUI（`OnGUI` + `GUI.*`）绘制界面。本补丁：

1. 用 `[HarmonyPatch]` 拦截 `GUI.Label/Button/Box` 的字符串与 `GUIContent` 重载，在绘制前把文本交给 `Localization.Tr()` 翻译；
2. 拦截 `Font.CreateDynamicFontFromOSFont`，把 `"Segoe UI"` 替换为 `"Microsoft YaHei"`（Windows 自带中文字体）；
3. 采用「整串精确匹配 → 动态文本模板 → 带词边界的片段替换」三阶段策略，避免短单词（On / To / All / Log / Key 等）作为子串污染其他文本；
4. 在 `NebulaMenu.Items.Load` 之后用反射把物品列表的标题替换为官方中文名，并把中文追加到搜索字段中。

## 安装

1. 安装 [RedLoader](https://github.com/ToniMacaroni/RedLoader) 与原版 [Nebula Menu](https://sotf-mods.com/zh/mods/nebulamods/nebula-menu)；
2. 下载本仓库的 [Release](https://github.com/k694631546-sketch/nebula-menu-zh/releases) 中的 `nebula-menu-zh-1.1.0.zip`（或单独的 `NebulaMenuZh.dll`）；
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

如需增改翻译，编辑 `zh.json` / `items.json` 后重新生成对应 `*.Designer.cs` 并构建即可。术语表参见 [`translation-glossary.md`](translation-glossary.md)。

## 致谢

- 原版 [Nebula Menu](https://sotf-mods.com/zh/mods/nebulamods/nebula-menu) 作者 Rias (NebulaMods)；
- [RedLoader](https://github.com/ToniMacaroni/RedLoader) 团队。

## 许可证

[MIT](LICENSE)
