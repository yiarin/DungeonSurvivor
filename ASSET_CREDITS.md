# Asset Credits（第三方素材与授权声明）

本项目（**Dungeon Survivor**）已完全移除原学习工程中使用的《土豆兄弟》（Brotato）美术与音频素材，全部替换为 **CC0（公共领域）** 免费素材与本项目原创程序化生成的像素素材及复古音效。

---

## 一、第三方 CC0 美术素材

### 1. 16x16 DungeonTileset II (v1.7)
- **作者**：0x72（Robert）
- **来源网址**：https://0x72.itch.io/dungeontileset-ii
- **下载文件**：`0x72_DungeonTilesetII_v1.7.zip`
- **授权协议**：CC0（Creative Commons Zero / Public Domain，允许免费商用、修改与分发）
- **本项目用途**：
  - 玩家角色：`knight_m_idle_anim_f0`（见习骑士）、`wizzard_m_idle_anim_f0`（多面冒险者）、`elf_m_idle_anim_f0`（地牢游侠）
  - 敌人与 Boss：`goblin_idle_anim_f0`（地牢哥布林）、`necromancer_anim_f0`（骷髅法师）、`big_demon_idle_anim_f0`（深渊恶魔 Boss）
  - 近战武器：`weapon_knight_sword`（顺时针旋转 90° 朝右，用作骑士铁剑）
  - 场景与地砖：`floor_1`~`floor_4`（拼接为 32×32 地牢石砖瓦片）、`wall_mid` / `wall_top_mid`（地牢墙体）、`wall_banner_red` / `wall_banner_blue`（主菜单背景墙旗）、`skull`（地面装饰与难度徽章底图）
  - 可破坏物与掉落物：`crate`（地牢木箱）、`coin_anim_f0`（小金币）、`flask_big_red`（红药水）、`chest_full_open_anim_f0`（地牢绿宝箱及红色着色版传说宝箱）
- **修改说明**：通过 Python/Pillow 裁剪透明边距、水平旋转剑类朝向以适配自动瞄准脚本、对传说红宝箱做红金色调着色、并拼接组合为地砖瓦片与主菜单地牢场景背景。

### 2. Pixel Art Icons - RPG Essentials (16x16)
- **作者**：Kettoman（@Kettoman）
- **来源网址**：https://kettoman.itch.io/pixel-art-icons-rpg-essentials-16x16
- **下载文件**：`Pixel_RPG_Items_Pack.zip`（含 `icons_sheet.png`）
- **授权协议**：CC0（Free for commercial use）
- **本项目用途**：
  - 全部 16 个商店道具图标（`Assets/Resources/GameArt/Item/*.png`）
  - 全部 16 个升级奖励图标（`Assets/Resources/GameArt/UI/UpReward/*.png`）
  - HUD 图标与高面额掉落物（金币、蓝宝石、钱袋）
- **修改说明**：使用 Python/Pillow 从 128×128（8×8 网格）图集按 16×16 切分并裁剪透明边距。

### 3. Free 16x16 Pixel Art Guns & Weapons Pack
- **作者**：AystarGames
- **来源网址**：https://aystargames.itch.io/16x16-micro-pixel-art-gun-pack
- **下载文件**：`16x16_micro_pixel_art_gun_pack.png`
- **授权协议**：CC0
- **本项目用途**：
  - 手枪（图集第 3 行第 6 列像素手枪）
  - 冲锋枪（图集第 3 行第 3 列像素冲锋枪）
- **修改说明**：使用 Python/Pillow 从 108×108（6×6 网格，每格 18×18）图集切分并裁剪透明边距。

---

## 二、原创程序化像素素材与音频

以下元素由本项目通过 Python 脚本程序化绘制/合成，归属本项目原创（按 CC0 方式随作品集分发）：

- **程序化像素美术**：
  - `Role/Lock_Icon.png`（16×16 像素铜锁）
  - `Enemy/CreateSprite.png`（24×24 红色刷怪魔法阵预警标记）
  - `Weapon/Ranged/Bullet/Bullet_1.png`（12×8 亮金色玩家弹丸）
  - `Enemy/Ranged/Enemy_Bullet1.png`（12×12 亮红核心敌人火球）
  - `UI/GamePanel/Low Health Effect.png`（128×72 低血量红色暗角边框）
  - `UI/DGPanel/One.png` ~ `Five.png`（5 档品质像素地牢难度徽章，融合 0x72 骷髅图标）
  - `UI/BeginPanel/BG.png`（320×180 像素地牢大厅主菜单背景，基于 0x72 地砖/墙体/角色/恶魔合成并叠加暗角）
- **程序化复古音效**（`Assets/Resources/Audio/*.wav`，共 17 个单声道 22050Hz 16-bit PCM WAV）：
  - UI 交互：`ButtonInto`、`ButtonOnclick`、`WeaponButtonClick`
  - 战斗攻击：`FistAttack2`、`FistAttackEdEnemy`、`PistolAttack`、`PistolAttack2`、`MouseDogAttack`
  - 刷怪与状态：`CreateSpriteBegin`、`CreateSpriteEnd`、`PlayerGetHurt`、`PlayerDead`、`TimeDown`
  - 成长与拾取：`GetCoin`、`GetMedicine`、`RecoveryHealth`、`UpLevel`
- **背景音乐（BGM）**：已移除原版 BGM，当前保持留空（`AudioManager.PlayBgm` 在缺失资源时安全跳过，无报错）。
