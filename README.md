# Dungeon Survivor

使用 Unity 6 和 C# 开发的 2D 像素风 Roguelite 生存射击游戏，玩法参考《土豆兄弟》（Brotato）。

玩家需要在不断涌现的敌人中生存，通过收集金币、购买道具、合成武器和选择属性升级，构建自己的战斗流派，最终迎战地牢深处的 Boss。

[下载 Windows 试玩版](https://github.com/yiarin/DungeonSurvivor/releases/latest/download/DungeonSurvivor-Windows.zip) · [观看实机演示视频](https://yiarin.github.io/DungeonSurvivor/) · [查看 Releases](https://github.com/yiarin/DungeonSurvivor/releases)

## 游戏截图

| 主菜单 | 多武器战斗 |
| :---: | :---: |
| ![主菜单](docs/screenshots/01_main_menu.png) | ![多武器战斗](docs/screenshots/03_late_combat_dense.png) |

| 波次商店 | Boss 战 |
| :---: | :---: |
| ![波次商店](docs/screenshots/05_shop_full.png) | ![Boss 战](docs/screenshots/06_boss_barrage_center.png) |

## 游戏内容

- 3 名具有不同属性特性的角色，5 档游戏难度。
- 最多同时装备 6 把武器，支持近战、远程及武器合成。
- 16 种道具与 16 种属性升级，支持不同的成长路线。
- 波次战斗、宝箱奖励、商店交易及 Boss 战。
- 本地存档与角色解锁。

## 技术实现

| 模块 | 实现方式 |
| :--- | :--- |
| 战斗系统 | 基于活跃目标列表进行自动索敌，实现独立武器攻击计时、旋转插值与范围伤害判定 |
| 对象管理 | 使用对象池管理敌人、投射物、掉落物、可破坏物与生成预警，独立复用伤害飘字 |
| 数值系统 | 分离基础配置与局内运行数据，统一计算角色属性、装备加成及武器成长 |
| 波次管理 | 通过协程控制敌人生成节奏、生成预警与波次切换 |
| 界面交互 | 使用 UGUI 构建游戏界面，通过 C# 事件同步战斗数据与界面状态 |
| 数据持久化 | 使用 JSON 保存游戏统计、角色解锁进度及音量设置 |

## 操作方式

| 操作 | 说明 |
| :--- | :--- |
| `WASD` / 方向键 | 移动角色 |
| 自动索敌攻击 | 角色周围的武器在射程内自动瞄准并攻击目标 |
| 鼠标点击 | 选择角色、武器、难度、升级选项与商店操作 |
| `Esc` / 暂停按钮 | 暂停游戏并调整音量设置 |

## 开发环境

- Unity 6000.3.27f1
- C#
- URP 2D
- UGUI
- Input System

## 项目结构

```text
Assets/
├── Resources/
│   ├── Audio/              # 游戏音效（WAV）
│   └── GameArt/            # 像素地牢美术资源（PNG）
├── Scenes/
│   └── SampleScene.unity   # 主场景
├── Scripts/
│   ├── Core/               # 资源加载缓存、音频管理、事件通信、对象池、本地存档
│   ├── Data/               # 静态数值配置、枚举定义、局内运行状态与属性计算
│   ├── Editor/             # 像素资源导入设置与命令行构建脚本
│   ├── Gameplay/           # 流程控制、波次导演、战场生成、角色/敌人/武器/投射物/掉落物逻辑
│   └── UI/                 # 局外流程界面、战斗 HUD、升级/宝箱/商店/结算弹窗与飘字管理
└── Settings/               # URP 2D 渲染管线与输入配置
```

主要源码目录：[Core](Assets/Scripts/Core) · [Data](Assets/Scripts/Data) · [Gameplay](Assets/Scripts/Gameplay) · [UI](Assets/Scripts/UI) · [Editor](Assets/Scripts/Editor)

## 运行与构建

1. 使用 Unity `6000.3.27f1` 打开项目根目录。
2. 打开 [Assets/Scenes/SampleScene.unity](Assets/Scenes/SampleScene.unity) 并点击 Play 运行。
3. 构建 Windows x86_64 版本可通过 Unity 编辑器 `File -> Build Profiles`（或 `Build Settings`），或通过命令行调用构建脚本：
   ```bash
   Unity.exe -batchmode -nographics -quit -projectPath "<项目路径>" -buildTarget Win64 -executeMethod DungeonSurvivor.EditorTools.BuildWindowsRelease.Build
   ```

## 素材与致谢

游戏玩法参考 [Brotato](https://store.steampowered.com/app/1942280/Brotato/)。

美术素材来自 0x72、Kettoman 和 AystarGames，部分图像及音效采用程序化生成。详细来源及授权信息见 [ASSET_CREDITS.md](ASSET_CREDITS.md)。
