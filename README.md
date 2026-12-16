# Cinderport · 余烬港

Open the project in Unity 2022.3.41f1. Choose **Cinderport → Play From Main Menu**, then **New story** or **Continue**. The public browser demo is offline. The archived WebGL build predates the animated loading screens.

用 Unity 2022.3.41f1 打开工程，选择 **Cinderport → Play From Main Menu**，再选 **New story** 或 **Continue**。公开网页版已下架，仓库中保留的旧版 WebGL 构建不含动态加载画面。

[Chapter One · 第一章](Documentation/Chapter-One.md) · [Art Bible · 美术设定集](ART_BIBLE.md) · [Enemy reference · 敌人总览](Documentation/Art/Enemy-Reference.png) · [WebGL build notes · 网页版构建说明](Tools/WebGL/README.md)

## AI agents and contributors — create a Unity scene for every new map

**每次新增地图都必须在 `Assets/Scenes/` 创建独立、可编辑的 `.unity` 场景。** 城镇、野外、室内、营地、迷宫和 Boss 房都适用。只在现有场景里用脚本临时生成地图，或提交空场景占位，均不算完成。

**Every new playable map requires its own editable `Assets/Scenes/<Map Name>.unity` file.** This includes interiors, camps, dungeons and boss arenas. Runtime generation may supplement an authored scene. An empty placeholder or a map built entirely at runtime inside another scene is incomplete.

1. Save the scene and its Unity-generated `.meta` file. Commit both with any new assets and their metadata.
2. Make the layout visible in Scene View before Play. Expose editable spawn points, exits, scenery, collisions and enemy positions where applicable. Use the authored positions during gameplay.
3. Append and enable the scene in `ProjectSettings/EditorBuildSettings.asset`. Preserve existing scene indices. Add an entry under **Cinderport → Open Scene**.
4. Wire up travel, return paths and save recovery. Verify direct Play from the scene and entry through the game. Check that a changed marker affects gameplay and run `Cinderport.CinderportSceneCheck.Run` in a dedicated Unity batch process.
5. Push game changes only to `cinderport`. Leave `main` and the original demo untouched.

### 第一章探索地图 / Chapter One exploration scenes

从 **Cinderport → Open Scene** 进入以下三个子菜单，或直接打开 `Assets/Scenes/` 下的同名文件。选中场景根节点，按 **F** 聚焦地图。共 33 张独立探索场景，构建序号 29–61，保留原有 0–28 的顺序。

| 子菜单 | 场景 |
| --- | --- |
| Interiors | The Brass Mug、Chart Library、Star House、Glass Garden、The Lost Archive、Prism Mine、Driftglass Isle、Moonvault、Bronze Works、Glassworks |
| Reedwater | Reedwater Coast、Copperpine Ridge、Hushwick、The Drowned Choir、Cinder Aqueduct、The Keel Archive、The Star Forge、The Seed Vault |
| Activities | Trail Camp、The Sounding Sea、The Fourth Place、The Bell at Low Tide、Where the Lantern Fell、Lowglass、Lantern Revel、Saltglass Cay、The Riven Gull、Beacon Reef、Amber Shoals、The Sunken Hold、Starlit Breakwater、Lantern Ford、Echo Pines |

每张地图用 `ExplorationStage` 保存布局。直接 Play 会用独立的 `.sceneTest` 存档载入港城提供的相机、角色和界面，再进入选中的场景。正常游玩从原入口叠加载入，退出时卸载。营地和活动暂停外层地图，离开后继续原位置。Reedwater 在南码头 South Pier 选船前往，存档从南码头继续，乘船探索的存档从船厂入口继续。

- **隐藏房间**　Reedwater Coast、Copperpine Ridge 和 Hushwick 各有一道发光的裂缝。帮助路上的旅人或追上稀有螃蟹后，区域地图会用菱形标出对应入口。调查箱子取得提示，依次点亮两侧的封印。每个箱子只能领取一次，离开房间时回到原来的入口。
- **船厂出海**　首次在 Saltglass Cay、The Riven Gull、Beacon Reef 完成靠岸活动后，再按交互键进入对应的战斗地图。每张图有三组守卫，清理后逐处调查，在北侧召唤 Boss。挑战开始后，南侧登船点和暂停菜单的离场入口会关闭，胜利后恢复。已调查的点和首胜会保存。
- **伙伴寻灯**　在 High Lanterns 选择一位已入队的伙伴，依次穿过 Where the Lantern Fell、Lantern Ford、Echo Pines，找齐九条线索后护送旅人返回。每位伙伴首次成功时会获得一次奖励。

- **室内和野外**　拖动 Arrival、Exit 或交互点父节点。野外路线各有对应的 Arrival。落脚点要避开墙体和出口交互范围。钓点放在左右至少一侧临水的可走岸格，浮漂和涟漪会跟随钓点。运行 `CinderportSceneCheck.Run` 可检查这些位置。敌人位置用图标预览，实际敌人和奖励根据存档生成。改地形时同步检查碰撞、地图和水域。
- **营地和活动**　按 1280 × 720 画布坐标编辑。Scenery 保存静态布景，Sites 保存互动位置，Walk Area 控制移动范围。角色、天气、任务状态与动画由运行时控制。沉船的 Winch 控制打捞条位置。
- **维护**　保留 Sites 和 Approaches 的索引顺序。编辑已有地图请直接保存场景。`ExplorationSceneGenerator.Generate` 仅用于在独立 Unity 批处理进程中创建缺失文件，已有场景不会被覆盖。

### 第一章配装与操作

按 **I** 或打开暂停菜单的 **Armory**，可配置两把武器、三个法术槽和快捷药水。故事模式开局只有剑，法术通过支线学习。按 **H** 或手柄十字键上喝药，指定药水用完时不会自动消耗另一种。配装页会把空瓶标成金色 **Empty**。选 **Automatic** 可优先使用 River Tonic，用完再用 Sunburst Elixir。

| 操作 | PlayStation | Xbox |
| --- | --- | --- |
| 轻攻、完美格挡后反击 | R1 | RB |
| 强攻 | R2 | RT |
| 切换武器 | △ | Y |
| 锁定或解除目标 | R3 | 按下右摇杆 |
| 选下一个已装备法术 | □ | X |
| 施放当前法术 | L1 | LB |
| 喝药 / 使用增益道具 | 十字键 ↑ / ↓ | 十字键 ↑ / ↓ |
| 切换药水 / 切换增益道具 | 十字键 ← / → | 十字键 ← / → |

键盘按 **1 / 2** 直选武器，按 **X** 切换。**Q、E、R** 直接施放对应栏的法术。手柄默认跳过空栏，仅装备一个法术时直接施放即可。要给三个法术各用一个键，可在 **Settings → Controls → 手柄 → Spell controls** 选 **Direct cast**。两种布局都用 **Z** 或按下右摇杆锁定，再按解除，锁定时拨右摇杆切换目标。直放模式按下左摇杆换武器，若左摇杆已设为格挡则用 LT / L2 换武器。十字键左右只切换有库存的物品，不会消耗它们。

存档 v9 将旧五格配装迁移到两个随身槽。保留原武器目录和强化等级。预制体的五份旧武器资源仍用于构建收藏，不能按随身槽数量删除。更多信息见 [战斗和配装](Documentation/Chapter1-Combat.md)。

### The Last Ferry / 末班渡船

At **Old Crossing**, look for a candle in a paper boat southwest of the ferry sign. Interact to challenge the optional **Oathbound Knight**. Only a counter after a perfect guard can hurt him. At 500 of 1,000 HP his eyes turn red as he kneels and clasps his locket. His guard meter disappears. Once he stands, he closes the gap faster and keeps attacking through your counters. Watch the moonlight run along his blade. He sends one crescent up from the water, then aims again and cuts down from overhead. Sidestep each wave or guard on contact and counter from a distance. At 200 HP he speeds up again and chains six moves. The eastern route to Spider Den stays open.

在 **Old Crossing** 的渡船路牌西南方找到带烛光的纸船，按交互键即可挑战隐藏 Boss **失约骑士**。只有精准格挡后按攻击键反击才能伤到他。骑士有 1,000 HP，降至 500 HP 时双眼转红，跪地握住挂坠。此时架势条消失。起身后他追得更紧，反击仍能扣血，但再也打不断他的连招。月光沿剑身聚到剑尖，他从水面上挑放出第一道剑波，再瞄准一次，从头顶下劈放出第二道。两发都能横移躲开，也都能精准格挡后隔水反击。降至 200 HP 时他会再次提速，连出六招。可以向东直达蜘蛛巢穴，跳过挑战。编辑器入口为 **Cinderport → Open Scene → Inland → The Last Ferry**。

### Chapter One music / 第一章配乐

16 位 Boss 的战斗曲按图鉴顺序登记在 [第一章曲目表](Documentation/Chapter-One.md#boss-战斗曲)。测试时从探索区进入战斗，让战斗曲至少循环一次。击败 Boss 后，战斗曲应直接过渡到一次胜利演奏，随后恢复地图音乐。打开图鉴回看插画时保留当前配乐。

### Boss lighting regression check / Boss 房灯光回归

Use **Build And Run** for camera or lighting changes. Enter Crystal Keep from Lantern Bridge, then reload a pre-fight save and enter with companions. Verify that the arena keeps animating through the first attack, the pause menu stays closed, and `Player.log` contains neither `Light2D.GetTopMostLitLayer` nor `Arena camera lost`.

URP 14 initializes the sorting layers of a runtime `AddComponent<Light2D>()` only in the editor. Use a scene light or instantiate a prefab with **Target Sorting Layers** assigned. An unset layer list can interrupt the standalone renderer while the HUD keeps drawing.

### Companion trials / 伙伴试炼场景

正常游戏中，初识伙伴后先接信。港城故事完成数按存档累计，Kael 需要完成邮船三篇，Luna 需要至少五篇且含星图前两篇，Aria 需要至少七篇且含幼狐前两篇，另需交付两份主线预留外的河草。剧情模式下，Kael 在西炉战后、Luna 在潮汐神殿战后、Aria 在接到内陆委托并收回两件遗物后开放试炼。自由探索只保留原支线和交付条件。再次交谈接受试炼，通过四层迷宫和守关战后才能邀请入队。可从伙伴来信选择 Guide me 追踪试炼和回访路线。直接在编辑器运行试炼场景时使用独立测试存档，跳过前置任务。旧存档中已经招募的伙伴依然可以照常出战和进入试炼。

Open these scenes through **Cinderport → Open Scene** or double-click the files in `Assets/Scenes/`.

| Companion | Four-floor maze | Boss arena |
| --- | --- | --- |
| Kael | [Keelgrave](Assets/Scenes/Keelgrave.unity) | [Drowned Captain](Assets/Scenes/Drowned%20Captain.unity) |
| Luna | [Starfall Vault](Assets/Scenes/Starfall%20Vault.unity) | [Star Eater](Assets/Scenes/Star%20Eater.unity) |
| Aria | [Thornheart](Assets/Scenes/Thornheart.unity) | [Thorn Matron](Assets/Scenes/Thorn%20Matron.unity) |

每座迷宫的四层在 Scene View 里横向排开。选中楼层根节点按 **F** 聚焦。移动 `Arrival` 调整出生点，移动 `Patrols` 下的精灵或 `Guardian` 调整敌人位置。移动交互点时请拖动包含图标和光圈的父节点。楼层根节点的间距只用于编辑器排版。

Direct Play starts on the first floor or in the chosen arena using the isolated `.sceneTest` save. The port supplies the shared camera, lighting, HUD and player. The selected trial loads additively and becomes the active scene. Only the current floor is enabled during play. Keep paths, wall colliders and the chart in sync when changing maze topology.

## Introduction / 紹介

This is a project by **Andrew Wong Wey Chee, Ng Kuan Kiet, Ooi Yun Teng, Adam Chong Zhi Hui** based on the tutorial on [this playlist on YouTube](https://youtube.com/playlist?list=PL6bqhqO0Ba776ksb3F9P_xmUMT9WvmfFT).  
この作品は **Andrew Wong Wey Chee、Ng Kuan Kiet、Ooi Yun Teng、Adam Chong Zhi Hui** によるプロジェクトであり、以下の YouTube チュートリアル動画を参考に制作されました。  

Resources and assets are taken from the tutorial and various resources online.  
使用している素材・アセットは、チュートリアルおよび各種オンライン素材を参考・利用しています。

1. Crystal Knight: https://daxelheart.itch.io/crystal-knight  
2. Dungeon Asset Pack: https://craftpix.net/freebies/free-top-down-ruins-pixel-art/  
3. BGM from Pixabay: https://pixabay.com/music/search/rpg/  
4. Resources (sword, character, etc.): https://youtube.com/playlist?list=PL6bqhqO0Ba776ksb3F9P_xmUMT9WvmfFT  

---

## Notice / 注意事項

All resources included in this project are provided for educational and project purposes only. Reusing, copying, redistributing, modifying, or republishing this project's files, code structure, or compiled assets without explicit permission from the authors is prohibited.  

このプロジェクト内のすべてのリソースは、学習目的およびプロジェクト用途として使用されています。著作者の明確な許可なく、本プロジェクトのファイル・コード構成・コンパイル済みデータ・素材等を再利用、複製、再配布、改変、再公開することを禁止します。

Please face the problems by yourself and create your own solutions instead of copying from this project. Respect the learning process and the effort behind original work.  

この作品をそのまま流用するのではなく、自分自身で課題に向き合い、独自に解決してください。学習過程と制作者の努力を尊重してください。

---

## Controls / 操作方法

- **W, A, S, D** — Move / 移動（上・左・下・右）  
- Move cursor to **Aim** / マウスカーソルで照準  
- Right click to **Attack** / 右クリックで攻撃  
- **1, 2, 3, 4, 5** — Switch Weapons / 武器切替  

---

## Weapons / 武器一覧

- **Sword / 剣** — Low Damage, Low Cooldown / 低ダメージ・低クールダウン  
- **Staff / 杖** — Ranged, can bypass walls and ponds / 遠距離攻撃、壁や池を貫通可能  
- **Bow / 弓** — Ranged, cannot bypass walls and ponds / 遠距離攻撃、壁や池は貫通不可  
- **Broadsword / 大剣** — Very High Damage, Very High Cooldown / 高ダメージ・高クールダウン  
- **Gold Gun / ゴールドガン** — Spend coins to fire shots / コインを消費して射撃  

---

## Enemy Type / 敵一覧  
**WARNING: CONTAINS SPOILERS / ネタバレ注意**

### Normal Enemy / 通常敵

- **Slime / スライム** — Your most common enemy, attacks by approaching / 最も一般的な敵。近づいて攻撃する  
- **Ghost / ゴースト** — Ranged enemy, shoots bullets / 遠距離攻撃タイプ。弾を撃つ  
- **Purple Slime / 紫スライム** — Throws globs from above, can bypass walls / 上空から弾を落とし、壁を貫通可能  

### Bosses / ボス

- **Crystal Knight / クリスタルナイト** — Shoots a curtain of bullets / 弾幕を放つ遠距離ボス  
- **Slime Queen / スライムクイーン** — Shoots globs, defeated after ten attacks / 粘液弾を放つ。10回攻撃後に撃破  
- **Slime King / スライムキング** — Shrinks and spawns behind player / 縮小してプレイヤー背後に出現する近接ボス  
- **Ghosts / デーモン** — Melee bosses, 1v5 battle / 近接型ボス、1対5戦闘  
5
---
## Additional Notice / 追加注意事項

Some resources used in this demo may come from publicly available tutorials and free asset sources.
If any creator requires proper credit, modification, or removal, please contact us and we will respond promptly.

本デモでは、チュートリアルおよび公開フリー素材を一部使用しています。
クレジット表記の追加・修正・削除をご希望の権利者様は、ご連絡いただければ速やかに対応いたします。

## Thank You / ありがとうございました

Thank you for playing and respecting the creators' work.  
プレイしていただきありがとうございます。制作者の努力と作品を尊重していただければ幸いです。
