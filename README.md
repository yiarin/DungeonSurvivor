# Dungeon Survivor

基于 **Unity 6000.3.27f1**（URP 2D + 新 Input System + 纯代码动态 uGUI）开发的 2D 像素地牢 Roguelite 生存射击游戏 Demo。

> ### Windows 试玩版下载
> **[直接下载 Dungeon Survivor v1.0.0 — Windows Demo (DungeonSurvivor-Windows.zip)](https://github.com/yiarin/DungeonSurvivor/releases/download/v1.0.0/DungeonSurvivor-Windows.zip)**  
> 解压后双击 `DungeonSurvivor.exe` 即可运行（Windows x64，免安装）。更多说明见 [v1.0.0 Release 页面](https://github.com/yiarin/DungeonSurvivor/releases/tag/v1.0.0)。

> **玩法参考说明**：本作核心玩法循环（多武器自动索敌环绕、波次倒计时生存、未拾取金币储蓄袋机制、波次间升级四选一与商店锁定/武器合成）参考自 **《土豆兄弟》（Brotato）**。项目内全部美术与音频资源均已替换为 **CC0 公共领域像素素材** 与 **原创程序化复古音效**，详见 [ASSET_CREDITS.md](ASSET_CREDITS.md)。

---

## 游戏截图

| 主菜单 | 后期多武器战斗 |
| :---: | :---: |
| ![主菜单](docs/screenshots/01_main_menu.png) | ![后期密集战斗](docs/screenshots/03_late_combat_dense.png) |

| 波次商店与属性面板 | 深渊恶魔 Boss 弹幕战 |
| :---: | :---: |
| ![波次商店](docs/screenshots/05_shop_full.png) | ![Boss弹幕战](docs/screenshots/06_boss_barrage_center.png) |

---

## 核心特性

- **纯代码运行时自举架构**：主场景 `SampleScene.unity` 仅保留 `Main Camera`，通过 `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` 在启动时动态装配全部核心管理器、战场与 1920×1080 自适应 UI，消除场景预制体引用耦合。
- **完整单局 Roguelite 循环**：
  - 局外：3 名可解锁角色（见习骑士 / 多面冒险者 / 地牢游侠）、3 种 5 级武器（骑士铁剑 / 手枪 / 冲锋枪）、5 档难度倍率、本地 JSON 持久化存档。
  - 战斗：4 波次渐进节奏（含第 4 波深渊恶魔 Boss 冲刺与 8 向环形弹幕）、可破坏木箱、红药水、绿/红宝箱、储蓄袋机制与低血量红边警示。
  - 成长与经济：16 项有效升级四选一（含元素伤害与工程学机械调校收益，可金币刷新）、宝箱收下/回收、4 格商店（支持锁定跨波保留、全锁防误扣费刷新、同名同级武器手动与满槽自动合成最高 5 级、出售及实时 18 项属性面板）。
- **轻量化 2D 战斗与性能优化**：
  - 绕开 Physics2D 物理管线，基于静态活跃列表与 `Vector3.sqrMagnitude` 圆形判定完成弹道命中、近战范围挥击、接触伤害与磁吸拾取；
  - 通用 `ObjectPool` 复用敌人、弹道、掉落物、木箱与预警标记；`FloatingTextManager` 独立池化伤害飘字；`AudioManager` 维护 12 路 `AudioSource` 并发轮询池；`ArtLibrary` 对加载后的 `Sprite` 与 `AudioClip` 进行字典缓存。

---

## 项目目录结构

```text
Assets/
├── Resources/
│   ├── Audio/              # 17 个原创程序化复古像素 WAV 音效
│   └── GameArt/            # 72 张 CC0 / 原创像素地牢美术资源（Point 过滤、无压缩）
├── Scenes/
│   └── SampleScene.unity   # 主场景（运行时全代码自举）
├── Scripts/
│   ├── Core/               # ArtLibrary, AudioManager, GameEvents, ObjectPool, SaveManager
│   ├── Data/               # GameDatabase, GameEnums, RunState, StatBlock
│   ├── Editor/             # PixelAssetImporter, BuildWindowsRelease
│   ├── Gameplay/           # GameController, WaveDirector, ArenaBuilder, Player/Enemy/Weapon/Projectile/Pickup/Tree
│   └── UI/                 # GameUIManager, PreRunPanels, CombatHudPanel, PostWavePanels, FloatingTextManager, UIStyleFactory
└── Settings/               # URP 2D 渲染管线与输入配置
```

---

## 运行与构建方式

1. 使用 **Unity 6000.3.27f1** 打开项目根目录；
2. 打开 `Assets/Scenes/SampleScene.unity` 点击 Play 即可运行（`WASD` / 方向键移动，武器自动瞄准攻击，`Esc` 暂停与音量设置）；
3. **构建 Windows x86_64 正式版**：
   - 方式一：在 Unity 编辑器中通过 `File -> Build Profiles`（或 `Build Settings`）选择 Windows x86_64 平台直接构建；
   - 方式二：通过命令行批处理调用无界面构建脚本 `DungeonSurvivor.EditorTools.BuildWindowsRelease.Build`（该脚本未注册编辑器菜单项，仅用于 CLI 自动化构建，可选传 `-buildOutputDir <目录>`）：
     ```bash
     Unity.exe -batchmode -nographics -quit -projectPath "<项目路径>" -buildTarget Win64 -executeMethod DungeonSurvivor.EditorTools.BuildWindowsRelease.Build
     ```

---

## 素材授权

本项目使用的全部第三方 CC0 素材作者、来源链接及修改说明均完整记录于 [ASSET_CREDITS.md](ASSET_CREDITS.md)。
