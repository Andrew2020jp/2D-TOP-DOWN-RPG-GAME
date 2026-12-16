# CINDERPORT · 余烬港
### 美术设定集 / Art Bible　01　｜　第一章 · 灯火与归航

![港城夜景，右下角的旅人与远处灯塔相望](Assets/StreamingAssets/Cinderport/Harbor.png)

**先让人看见一盏灯，再让人想知道谁在等它亮起来。**

第一章的视觉线索是两次闪光。Pip 和母亲隔海互道晚安。风暴中，第二次闪光迟迟不来。画这段故事时，把同一片海留在画面里，让玩家自己发现少了什么。

**阅读约定**　「现有」指仓库中可打开的原图或导入设置。「方向」供下一批制作使用。「候选」表示尚未定稿的外形、颜色或规格。第一章图鉴包含七位主线 Boss、三位隐藏 Boss、三位伙伴试炼 Boss 和三位海上 Boss。后续地区、角色数量与结局留待剧本确定。

**画怪前先看 [敌人总览 PNG](Documentation/Art/Enemy-Reference.png)**　旧版敌人、归档角色、野外怪、海上怪、夜行怪、精英、故事守卫与全部 Boss 放在这一张图里。按卡片编号找造型，地点后的编号表示复用的基础精灵。图中统一了展示尺寸，游戏里的大小、光效和动作以场景为准。

[视觉语言](#look) · [四人设定](#cast) · [场景与分镜](#story) · [Boss 战后插画](#aftermath) · [战斗与字幕](#play) · [资产制作](#make) · [出图模板](#brief)

<a id="look"></a>
## 01　视觉语言

| 现有 · 林间来信 | 现有 · 旅人动作表 |
|---|---|
| ![来信](Assets/StreamingAssets/Cinderport/Dispatch.png) | ![动作表](Assets/StreamingAssets/Cinderport/Traveler.png) |
| 读图顺序为红蜡封、交接的手、两张脸。 | 缩小后靠发梢、围巾、背包辨认旅人。 |

**方向**　沿用细密像素插画。近景叶片用整块深色压住边角，中景人物用清晰的轮廓，远景用冷色空气透视。布料用两三块明暗交代褶皱，最亮的像素留给眼神、金属扣和灯芯。人物脸上保持干净，避免碎点看起来像额外的眼睛。

| 画面层级 | 应该一眼看见 | 可以省去 |
|---|---|---|
| 俯视地图 | 谁在动、路通向哪里、哪里有危险 | 衣纹、刺绣、细小首饰 |
| 头像与对话立绘 | 视线、表情、一个身份标志 | 复杂背景、全套装备 |
| 招募画 | 独特剪影、职业动作、入队地点 | 烧进原图的星级、文字和边框 |
| 章节 CG | 一次动作、一处光源、一个故事问题 | 战斗 HUD、多格漫画、解释性文字 |

### 工作色板 · 候选

下列色值用于起稿，彼此的明暗关系优先。夜景用深蓝偏紫的阴影，给亮部留足空间。

| 名称 | 色值 | 用法 |
|---|---|---|
| 深港墨 | `#0C122A` | 字幕底、最深的树影 |
| 海夜蓝 | `#253567` | 远岸、屋顶暗面 |
| 潮水青 | `#459DA3` | 浅水、风暴后的天际线 |
| 航灯金 | `#F6BD64` | 灯火、当前选项、归航信号 |
| 信纸白 | `#FFF0CF` | 正文、纸船、面部反光 |
| 围巾紫 | `#88458C` | 主角身份标志 |
| 蜡封红 | `#BE4941` | 信封、剧情线索，小面积点色 |

<a id="cast"></a>
## 02　第一章的四人队伍

### 旅人 / Traveler　·　现有外形基准

![旅人待机](Assets/Cinderport/Art/Traveler_Rest.png)

- 黑发蓬松，头顶一绺翘发，暗部带紫。紫围巾、棕色背包、金色挂坠贯穿不同镜头。背面靠背包和围巾识别，正面保留挂坠。
- 对照上面的收信画。绿帽与羽毛属于送信人。镜头换向时核对物件归属，别把送信人的帽子画到主角头上。
- 姿势从略微前倾、手扶背带开始。面对风暴时收紧肩膀，归航时放松双手。用动作表现成长。
- [破防动作表](Assets/StreamingAssets/Cinderport/TravelerBreak.png)按四列三行排列，12 张姿势在 1.45 秒内分 19 步播放。盾面开裂后碎成六片，旅人跪地喘气，肩背轻颤，撑起身时踉跄一步。动作期间保持受击时的朝向，脚底与阴影贴地。
- [单手剑反击](Assets/StreamingAssets/Cinderport/TravelerCounter.png)从上到下为侧面、正面和背面，向左时镜像侧面。完美格挡后保持防御，旅人举剑蓄势。按下攻击时立即踏步挥剑，接着压低剑锋，再收剑回防。反击共 0.3 秒，金色弧光沿斩击方向飞出。切图时按剑尖位置留边，部分剑锋越过了等宽分格线。
- 其余十种武器共用[持握动作表](Assets/StreamingAssets/Cinderport/TravelerCounterGrip.png)。[CounterPoseArt](Assets/Cinderport/World/CounterPoseArt.cs) 按每帧的手部坐标叠加武器。检查左右镜像、上下朝向和收招时的握点，尤其要留出眼睛与武器之间的空隙。弓的后撤只移动画面中的姿势，脚下的碰撞体留在原位。
- 大剑挥出宽阔的银色弧光，双刀留下交叉斩痕，长矛沿直线突刺，炉锤落地震出橙色冲击环。弓、金币枪与散弹枪分别以箭羽、金光和五道扇形火花区分。法杖的紫光向四周扩散，冰霜魔典向前放出三枚冰晶，潮汐回旋镖旋转飞回手里。每次反击只对同一目标结算一次伤害。

### 三位好友　·　候选设计，尚无定稿立绘

| | Kael · 凯尔 | Luna · 露娜 | Aria · 艾莉雅 |
|---|---|---|---|
| 初始招募标识 | R · 近战保护 | SR · 远程魔法 | SSR · 治疗支援 |
| 第一眼剪影 | 宽肩、短外套、圆盾 | 高束马尾、斜挎书袋、长杖 | 钟形短斗篷、两束低辫、手铃 |
| 配色 | 栗红 `#A34D35`、苔绿 `#607747` | 靛蓝 `#414579`、冰青 `#8DDCE5` | 象牙白 `#F4E8CC`、鼠尾草绿 `#71A995` |
| 五官与头发 | 铜棕短发、粗眉、笑时露齿 | 深蓝长发、细眉、单侧挑眉 | 蜂蜜色头发、圆眼、笑时眯眼 |
| 小动作 | 等人时踮脚往前看 | 思考时用指尖压住书页 | 紧张时把铃舌握住 |
| 招募画 | 森林渡口，回头伸手拉旅人上船 | 港口阁楼，星图倒映在瞳孔里 | 雨后诊所，俯身为伤员系好绷带 |
| 缩小后必留 | 圆盾外缘 | 马尾与杖尖间的空隙 | 斗篷下摆和小铃 |

**同框规则**　四人先画成同一地面线上的黑色剪影，去掉名字和特效也要能认出。以旅人头部为比例尺。三位好友都保留同等细节，R、SR、SSR 由界面标示。升阶后沿用脸型和主色，优先改变扣饰、衣边或随身物件。

**表情差分**　同一底稿分别画平静、喜悦、担心、生气、吃惊、失落。锁住头部角度、发际线、肩线和光源，只改眉眼、嘴型与轻微脸颊阴影。先验收平静与担心两张，确认小头像看得出区别。

<a id="story"></a>
## 03　地点与分镜

| 01 · Lantern Wood | 02 · 收到邀请 |
|---|---|
| ![林间](Assets/StreamingAssets/Cinderport/Woodland.png) | ![交信](Assets/StreamingAssets/Cinderport/Dispatch.png) |
| 小船、月牙、近岸灯笼。留出水面引导视线走向远方。 | 延续月夜。让信封落在两人之间，背景亮度退一档。 |
| **03 · 风暴** | **04 · 归航** |
| ![风暴](Assets/StreamingAssets/Cinderport/Sundown.png) | ![黎明](Assets/StreamingAssets/Cinderport/Daybreak.png) |
| 熄掉塔灯，压暗屋窗，冷光切开云层。远船仍然能辨认。 | 保留塔与岸线，让暖色铺过海面。人物挨近，给重逢留时间。 |

**下一张推荐画面 · 灯火节前夕**　沿用封面机位。Pip 在右下方踮脚举起小铃，旅人蹲在旁边。近景纸船刚离开码头，画面左侧留下深色海面，远船亮起第一束光。下一镜只改变灯光与人物视线。先让玩家学会两次闪光的含义。

### 切图插画 · 码头候船

![旅人坐在木码头，望着纸船和对岸的灯塔](Assets/StreamingAssets/Cinderport/LoadingHarbor.png)

**现有 · LoadingHarbor**　旅人坐在画面左侧，视线越过纸船，落在右岸的灯塔。下方中央留出暗色水面，地名和三颗闪动的菱形由 Unity 绘制。

| 实际参考图 | 换镜头时保留 |
|---|---|
| [凯尔招募图左侧的旅人](Assets/StreamingAssets/Cinderport/RecruitKael.png) | 大头短身、圆脸、翘发、暖白眼白和带高光的深棕瞳孔 |
| [蜘蛛战后的背侧面](Assets/StreamingAssets/Cinderport/AftermathSpider.png) | 编织紫围巾、米色短袖、棕色方背包、金扣和金边菱形紫晶 |
| [港城夜景](Assets/StreamingAssets/Cinderport/Harbor.png) | 右岸红白灯塔、向左的金色光束、蓝紫夜空与青色海面 |

无字原图 1672 × 941。4∶3、16∶9 和 21∶9 均等比显示整幅画，保留人物双手、纸船和塔顶。

### 切图插画 · 旅途中的动作

沿用「码头候船」的像素密度、旅人脸型和服装。新镜头先定动作、重心和视线，再画环境。沿途连续几张缩成小图后，靠轮廓也能分清旅人在做什么。脸朝镜头时保留两只眼睛，闭眼嬉笑或睡着时用眉毛和嘴角传情。

| 目的地举例与无字原图 | 镜头与动作 | 环境与光线参考 |
|---|---|---|
| [Lantern Wood](Assets/StreamingAssets/Cinderport/LoadingWood.png) | 侧面奔跑，掌心追着萤火虫 | [林间暮色](Assets/StreamingAssets/Cinderport/Woodland.png) |
| [Eastwatch](Assets/StreamingAssets/Cinderport/LoadingCoast.png) | 张开双臂，腾空跨过礁石间的浪花 | [海岸浪花](Assets/StreamingAssets/Cinderport/AftermathSaltback.png) |
| [Sunken Grove](Assets/StreamingAssets/Cinderport/LoadingGrove.png) | 从水面仰看，双手抓藤迎面荡来，靴尖掠水 | [水下拱门](Assets/StreamingAssets/Cinderport/AftermathTide.png) |
| [Briar Hollow](Assets/StreamingAssets/Cinderport/LoadingBriar.png) | 藏在树后探头，和紫色小史莱姆对视 | [葡萄藤间的斜光](Assets/StreamingAssets/Cinderport/AftermathBriar.png) |
| [Bell Ruins](Assets/StreamingAssets/Cinderport/LoadingRuins.png) | 脚踩石阶，后仰拉钟绳，白鸽惊飞 | [礼拜堂夕照](Assets/StreamingAssets/Cinderport/AftermathGhost.png) |
| [Ashen Causeway](Assets/StreamingAssets/Cinderport/LoadingForge.png) | 双手抓稳铜栏，抬膝踩风箱 | [窑火与铜管](Assets/StreamingAssets/Cinderport/AftermathKiln.png) |
| [Starfall Vault](Assets/StreamingAssets/Cinderport/LoadingStars.png) | 踮脚凑近黄铜望远镜，追踪流星 | [月光与星仪](Assets/StreamingAssets/Cinderport/AftermathMoon.png) |
| [The Brass Mug](Assets/StreamingAssets/Cinderport/LoadingInn.png) | 抖锅翻饼，抬头看着饼飞起来 | [雨夜餐桌](Assets/StreamingAssets/Cinderport/SupperShip.png) |
| [Reedwater Coast](Assets/StreamingAssets/Cinderport/LoadingReeds.png) | 趴在岸边举网，银鱼跃出网口，旅人闭眼大笑 | [芦岸晨光](Assets/StreamingAssets/Cinderport/RecruitKael.png) |
| [Trail Camp](Assets/StreamingAssets/Cinderport/LoadingTrail.png) | 枕着背包蜷在吊床里，松鼠睡在身旁 | [篝火与帐篷](Assets/StreamingAssets/Cinderport/Campfire.png) |

同类地点共用插画，按[目的地对照表](Assets/Cinderport/World/HarborPlaces.cs)选择。七处已有进场横幅的战场沿用横幅。底部中央留出暗面，实机核对最长地名和亮色道具之间的距离。

**动态层**　[旅途动效](Assets/Cinderport/UI/HarborLoadingMotion.cs)以整幅画左上角为原点，按 640 × 360 的缩略图标记位置。画面和字幕保持静止，动效放在两者之间。港口灯塔连闪两次，炉火和篝火上方飘余烬，荡藤处的水花从靴尖向外溅开。替换插画后要对照灯芯、水面、窗框和人物位置重新校准。关闭闪光时保留移动，停用星芒和灯光明暗变化。

### 水面和熔岩

池塘用缓慢的短波纹，河道让亮纹沿下游移动，海面保留横向的长反光。喷泉的水柱向下落，水池只泛细波。熔岩用金橙色缓慢翻涌。桥面、岸石和战斗地板保持静止，避免干扰落点预警。

旧图的 `Water` 和 `Water Tiles_*` 水砖自动取用原图集轮廓。新底图按 [HarborCurrent](Assets/Cinderport/World/HarborCurrent.cs) 选择流速和[水面遮罩](Assets/Resources/HarborCurrent.shader)。换底图后固定镜头检查岸边、桥面和暂停前后，确认动态层与地形对齐。

### 九位守护者 · 第一章视觉提案

| 地点 | 远看轮廓 | 场景反应与视觉提示 |
|---|---|---|
| West Kiln | 厚重方肩、炉心 | 炉缝由暗到亮，地面出现断续裂线 |
| Tide Shrine | 弯月形外缘、潮纹 | 水面先回缩，再出现白色浪边 |
| Slime King's Hall | 弹性圆顶、小王冠 | 身体压扁，落点出现收束的圆影 |
| Ghost Court | 中空披风、断开的衣摆 | 烛火同时倾斜，地面浮现空心印记 |
| Crystal Keep | 双弯金角、冰蓝宽肩、双钳晶臂与浮空晶尾（见 [Crystal Knight.png](Assets/Sprites/Crystal%20Knight.png)） | 晶面逐片反光，地面亮起直线 |
| Briar Keep | 成串果实、缠绕藤蔓 | 枝叶向内卷，危险区用锯齿外缘 |
| Spider Den | 低伏躯干、放射状长足 | 蛛丝绷紧，网结依次亮起 |
| Prism Mine | 背负铜钟的晶蟹，石钳和粉色石英 | 长条预告冲撞，圆形预告落点 |
| Moonvault | 银月纹双翼与金色弯月冠 | 避开落点。月落时进入绿色光环 |

现有参考可直接查看 [熔炉](Assets/StreamingAssets/Cinderport/Kiln.png)、[潮汐](Assets/StreamingAssets/Cinderport/Tide.png) 与 [守护者原图](Assets/StreamingAssets/Cinderport/Guardians.png)。上表是演出草案，动作和范围要与实际判定同步。

<a id="aftermath"></a>
### 十六场胜利，十六张战后插画

**画面基调**　最后一击结束后，给玩家一刻安静。让视线从战斗留下的痕迹移向一件小事，比如掌心的火种、杯沿的新芽。内陆五地可以任意顺序挑战，画面只出现这一战的遗物。

**与伙伴 CG 的衔接**　沿用 [Kael 的渡口](Assets/StreamingAssets/Cinderport/RecruitKael.png)、[Luna 的星图](Assets/StreamingAssets/Cinderport/RecruitLuna.png)和 [Aria 的药铺](Assets/StreamingAssets/Cinderport/RecruitAria.png)里的主角造型。侧脸保留清晰的暖白眼白、深棕瞳孔和小高光。用紫黑轮廓和成组的像素色块表现发束、围巾编纹与皮革边缘。让火种、月光或棱镜的反光落到人物身上，远景留出明暗层次。

#### 01 · 西部熔炉 · 掌心的火 / A Flame to Carry

![熔炉守卫垂下双拳，旅人跪在炉前接住一粒火种](Documentation/Art/Kiln-Warden-Aftermath.png)

> “I thought it would burn.”

**样图 01**　镜头降到炉门高度。刚才砸向旅人的两只铁拳静静搁在地上，双烟囱还冒着细烟。画面左侧是敞开的炉门，右侧是旅人合拢的手心。小小的火种把两张脸照亮。让观众自己判断，守卫最后是败了，还是把火交了出来。

**声音与转场**　最后一声铁响退去，留下炉火轻响。先让玩家看清火种，再在石地暗部显示可选短句。回到场景时保留原任务指引。火种将用于灯塔，下一幕仍需前往潮汐神殿。

#### 02 · 潮汐神殿 · 第一次倒影 / The Moon Held Still

![戴冠水母垂下触须，旅人蹲在苔石上望着水面完整的月影](Documentation/Art/Tide-Oracle-Aftermath.png)

> “The moon held still.”

**样图 02（Tide Oracle）**　镜头贴近淹水神殿的石阶水面。左侧戴冠水母垂下发光触须、神情缓和，右侧旅人抱膝蹲在苔石边低头凝望。拱门外的满月第一次完整映在平静的涟漪中央，与西部熔炉的一暖一冷形成对照。

#### 03 · 史莱姆王大厅 · 大了一圈 / It Almost Fits

![巨大的王冠落在石地上，一只小史莱姆从冠底探出眼睛，旅人笑着伸手停在半空](Documentation/Art/Slime-King-Aftermath.png)

> “It almost fits.”

**样图 03（Tide-Crowned Slime King · 遗物：Tidegel Crown）**　低机位近景。长满青苔的巨大王冠斜落在石砖水洼旁，一只蓝色小史莱姆从冠檐下探出红眼睛。右侧旅人蹲下身，笑意舒展，伸出的一只手轻停在半空。窗外暖金色的斜阳穿过古厅，把战后的紧张化作轻松的一幕。

#### 04 · 幽灵庭院 · 换班 / Morning Watch

![庭院大门敞开迎向晨曦，幽灵轻飘散入霞光，门槛上留下一枚金色印章](Documentation/Art/Dread-Magistrate-Aftermath.png)

> “Morning watch. At last.”

**样图 04（Dread Magistrate · 遗物：Warden's Seal）**　从烛火渐熄的庭院内部望向敞开的木门。门外粉金色的晨霞铺过远方废墟，久守此地的幽灵舒展着轻叹一声、化作微光飘向黎明；门槛石板上静静横着金色印章并投下长影，左侧旅人跪坐目送。

#### 05 · 水晶要塞 · 红点 / It Followed Me Home

![旅人举起心形棱镜，一道细小红光映上鼻尖，双金角浮空水晶骑士静映在右侧晶壁中](Documentation/Art/Crystal-Warden-Aftermath.png)

> “It followed me home.”

**样图 05（Crystal Warden · 遗物：Prism Heart）**　近景聚焦左侧旅人双手捧起的多面棱镜之心，一束细小的红光折射到旅人鼻尖，呼应回港后 Mara 书桌上滑过的那道红点。右侧高耸的蓝晶壁中按游戏原版精灵造型静静映着双弯金角、冰蓝肩甲与无腿浮空晶尾的水晶骑士，洞顶裂口透出晴朗的天光。

#### 06 · 荆棘要塞 · 第一滴雨 / One Drop

![藤蔓间的紫金荆棘杯接住一滴清雨并抽出新芽，戴礼帽的葡萄巨兽在一旁安睡](Documentation/Art/Briar-Sovereign-Aftermath.png)

> “One drop. Then another.”

**样图 06（Briar Sovereign · 遗物：Thorn Chalice）**　阳光穿过藤架与古石拱门照进庭院。中央紫金荆棘杯接住叶尖落下的第一滴清雨，溅起细小水花，杯沿抽出一根嫩绿新芽；左侧戴红带高礼帽的紫色葡萄 Boss 靠着石柱安然沉睡，右侧旅人俯身静观。

#### 07 · 蜘蛛巢穴 · 通往早市的路 / Wheels on the Road

![洞口蛛网垂落，旅人右手提着小星盘望向山谷与早市货车，绿影蜘蛛退入阴影](Documentation/Art/Brood-Weaver-Aftermath.png)

> “Wheels on the road again.”

**样图 07（Brood Weaver · 遗物：Silk Astrolabe）**　从幽暗洞穴内部向外望去。断开的蛛网垂挂在洞口两侧。左侧旅人屈起右肘，手背朝向镜头，在胸前提住吊环。金色小星盘与紫晶坠饰垂在膝前，旅人望向阳光下的山谷小道和赶早市的货车。右侧半透明绿影蜘蛛悄然退回洞壁阴影中。

#### 08 · 棱镜矿洞 · 地底的钟 / The Bell Below

![矿洞里的旅人望着铜心蟹放下的金色发条](Documentation/Art/Copper-Heart-Aftermath.png)

> “The last tick sounded like a knock.”

**The Copper Heart**　晶蟹的时针和分针重叠，眼睛合拢。旅人双手放在膝上，俯身聆听发条落地的声音。远处矿车的铁轨弯向橙色灯火。

#### 09 · 满月遗迹 · 天际的一缕丝 / A Thread of Sky

![旅人与噬月蛾隔水相望，月丝在两者之间发亮](Documentation/Art/Moon-Eater-Aftermath.png)

> “For one minute, every star went still.”

**Moon-Eater**　银线自右侧双翼的月纹飘向旅人。石面倒映星光，左侧浑天仪和远处满月呼应。金色轮廓光下保留旅人的紫围巾与背包吊坠。

#### 10 · 沉船墓场 · 全员登船 / All aboard

![Kael 与旅人坐在渡船边，旧铜潜水盔映着天际归航的帆船](Documentation/Art/Drowned-Captain-Aftermath.png)

> Kael counts the passengers twice. This time the captain makes it home.

#### 11 · 坠星穹顶 · 苍穹重开 / An open sky

![Luna 与旅人趴在草地上，仰望由星光织成的巨鳐游过破损的穹顶](Documentation/Art/Star-Eater-Aftermath.png)

> Luna closes her atlas. The last star finds its own way back.

#### 12 · 荆棘之心 · 初花 / The first bloom

![Aria 与旅人轻抚白鹿，卸下的荆棘项圈间开出了白花](Documentation/Art/Thorn-Matron-Aftermath.png)

> Aria leaves the collar in the moss. The grove can breathe again.

#### 13 · 琥珀浅滩 · 正北 / True north

![阳光下的海湾与背负琥珀的巨龟](Documentation/Art/Saltback-Aftermath.png)

> All three needles turn together. The old shell slips beneath the foam.

#### 14 · 沉船底舱 · 最后一封信 / Last delivery

![信鸥飞过沉船](Documentation/Art/The-Letter-Gull-Aftermath.png)

> One dry letter. The gull knows the way.

#### 15 · 星辉防波堤 · 第二片天空 / A second sky

![灯塔下游过的星鳐](Documentation/Art/Astral-Ray-Aftermath.png)

> The lamps go out one by one. The stars keep swimming.

#### 16 · 末班渡船 · 轮到你了 / Your turn now

![月下渡口，左侧旅人举剑挑战，右侧骑士从棕色兜帽下望向他。烛光纸船漂在渡船前](Documentation/Art/Oathbound-Knight-Aftermath.png)

> His sister's note is folded into the boat. "I'm home, big brother. Your turn."

**骑士造型**　[敌人总览](Documentation/Art/Enemy-Reference.png) 的 L05 和 B16 是同一位骑士。对峙时看[待机图](Assets/Sprites/HoodedKnight/hooded%20knight%20idle.png)左起第一帧（100 × 100，水平翻转），横扫时看[攻击图](Assets/Sprites/HoodedKnight/hooded%20knight%20attack.png)第七帧。深棕兜帽包住头顶和两颊，小金冠压在布面上。帽口只露一块灰铁方形面甲，三条竖缝中间稍长。肩头露出一片圆甲，胸前三道暗扣。黑裤从腰间一直露到灰靴，髋侧只挂一小弯细链。破披风从身后垂向后脚，腰前留空。避免画成整顶桶盔或金边长袍。

**构图**　右侧骑士前膝微屈、后脚撑地，双手收在腰前，银剑斜指左上，剑尖略高于冠顶。左侧旅人背向镜头露出侧脸，站稳举剑挑战。脸、头身比、紫围巾和背包看[凯尔的渡口](Assets/StreamingAssets/Cinderport/RecruitKael.png)，握点及剑长看[单手剑反击动作表](Assets/StreamingAssets/Cinderport/TravelerCounter.png)，灯光和水色看[码头候船](Assets/StreamingAssets/Cinderport/LoadingHarbor.png)。插画尺寸为 1672 × 941，下方留出水纹给字幕。

[战斗场地](Assets/Cinderport/Art/Exploration/LastFerry.png) 用旧渡口的木桩、系船绳与垂柳框住浅水石板。半血时四盏灯依次熄灭，水中倒影提前 0.34 秒挥剑。蓝色直道标记突进，橙圈标记横扫或上挑，紫色双圈标记跳劈。倒影只提示方向与时机。金色计时环提示精准格挡，普通攻击被弹开时只闪一圈蓝光。只有成功反击才显示伤害。

**动作**　[失约骑士动作表](Assets/Cinderport/Combat/KnightMotion.cs) 从同一张攻击图的第七帧取正面甲胄，第九帧取背影、披风和银剑。保留原图的 16 PPU、180 × 100 切片和可读设置。突进时先屈膝把剑收到腰侧，横扫前剑尖绕到肩后，上挑前剑尖贴近水面。佯攻沿用 B16 的举剑下劈动作，剑身压到肩前再收回。金色提示和格挡音只在真正下劈时出现。跳劈时双脚离地，影子留在石板上。近身时可以越过旅人，在空中转身。收招的侧步、后撤和扑空后的回追都在下一次预警出现前完成。

**月光双斩**　生命降至 500 / 1,000 时，骑士双眼转红，跪下握住挂坠。银蓝色的光从手心移向面甲，在眼前化作一道短促的红光。起身后他撤步站定，剑尖压向水面。细束月光从渡口上方落下，银白剑光从护手延伸到剑尖。第一剑由下往上挑，新月上端先行，亮点沿弧面上行。剑停在头顶，双手顺势后引，再从高处劈下。第二道新月下端先行，亮点从上往下扫。两次都在剑身挥平时离剑，衔接处保持举剑姿势。

**光与时机**　白色弧面朝前，冰蓝拖尾和水面倒影留在后面。两道细碎水纹标出每一发的飞行范围，金色只留给格挡时机。上挑聚光 0.90 秒，下劈聚光 0.72 秒。降至 200 HP 后分别缩短到 0.79 和 0.70 秒。

**动作比例**　待机、出招、腾空和跪地共用 16 PPU，骑士本体在场景中的缩放固定为 0.54。用浏览器在本地打开[十二段动作预览](Documentation/Art/Oathbound-Knight.html)，可用左右方向键逐帧查看。所有招式共用同一倍率。以头盔和肩甲核对大小，剑尖伸得更远或跳得更高时只调整取景位置。

**实战细节**　前半场面甲缝隙透出蓝光。半血后双眼持续亮红，转身背向镜头时藏在兜帽下。剑波与水中倒影保持银蓝色，精准格挡提示保持金色。一阶段破防后裂纹亮起，骑士单膝跪地露出金色挂坠。半血立誓时收起六格架势条。起身后反击只显示命中火花和伤害数字，骑士照常连招。反击提示与出招提示交替显示在血条下方，给手部动作留出空间。

**末班渡船 · 退场**　[退场动作](Assets/Cinderport/Combat/KnightFarewell.cs)沿用 B16 的面甲、披风和银剑。最后一击后留约 3 秒。骑士踉跄后退，剑尖没入浅水，后膝落地，红眼随之熄灭。他低头看向胸前的挂坠，松开握剑的手。靴子、披风、面甲依次化作银蓝色光点，水中倒影随本体消散。银剑与剑的倒影独立保留，沿用最后一帧的角度和像素位置。挂坠的金光最后熄灭，四盏渡灯重新亮起，涟漪淡入首胜插画。战后旅人可以从浅水中拔出这把剑。

**播放约定**　十六幅无字插画在 [Documentation/Art](Documentation/Art/) 与 [StreamingAssets](Assets/StreamingAssets/Cinderport/) 配对保存。图鉴按四行四列排列。前九格沿用原通关记录，第十至十二格记录伙伴试炼，第十三至十五格记录海上探索，末格记录失约骑士。首胜先保存战绩再播放 CG。所有插画均可从暂停菜单 Stories → Bosses 或日志的 Victory gallery 回看，回看不发奖。

<a id="play"></a>
## 04　游玩中的可读性

**头顶字幕**　好友直接在角色上方亮字，无配音、不暂停、不抢输入。沿用游戏英文。深港墨半透明底、信纸白文字，短尾指向说话者。字幕跟随角色，靠屏幕边缘时移动框体并保留指向。镜头外的闲聊直接略过。

| 候选时序 | 角色 | 进入幽灵庭院 |
|---|---|---|
| 0.0–2.0 秒 | Kael | “Did that statue move?” |
| 2.2–4.2 秒 | Luna | “Only when you blink.” |
| 4.4–6.6 秒 | Aria | “Luna, please.” |

- 闲聊一次只显示一人，最多两行。进入战斗取消剩余闲聊。治疗提示优先，常规攻击不逐次冒字。
- 四人挤在门口时先避开脸、交互提示和危险区。仍无空间时隐藏闲聊。底部沿用单排装备栏，伙伴信息靠侧边收纳。
- 招募标识同时用文字与图形。R 配绿色单菱，SR 配紫色双菱，SSR 配金色三菱。玩家跳过演出后仍能在队伍页查看完整立绘。
- 友方治疗用上升光点，护盾用闭合弧线，敌方范围用向内收束的边线。灰度下也要能区分。

<a id="make"></a>
## 05　资产制作与验收

| 类型 | 基准或候选规格 | 交付检查 |
|---|---|---|
| 章节插画 | 现有 Woodland 为 1671 × 941，其余四张为 1672 × 941，约 16∶9 | 无字原图。实看 4∶3、16∶9、21∶9，关键人物、手、信物都可见 |
| 旅人待机 | 现有 202 × 282，224 PPU，Point，关闭 Mip Maps | [导入配置](Assets/Cinderport/Art/Traveler_Rest.png.meta) 的 Pivot 约为 (0.5495, 0.3708)，仅作该图参考 |
| 伙伴精灵 | 候选透明 PNG，先做正、侧、背待机 | 按场景内身高和脚底对齐。逐帧检查脚滑、白边、遮脸和左右手 |
| 半身像与头像 | 候选 1024² 母图，256² 头像 | 同一底稿裁切，另在 48 × 48 实看眼神和身份标志 |
| 招募立绘 | 候选 1536 × 2048 透明人物，背景独立 | 保留完整发梢、手脚、道具，姓名与稀有度交给 Unity 排版 |

**目录约定**　现有 CG 与原始图集在 [StreamingAssets](Assets/StreamingAssets/Cinderport/)，现有场景精灵在 [Art](Assets/Cinderport/Art/)。新概念稿建议先存到仓库外的制作目录，定稿后只导入运行所需文件。替换已有资源保留对应的 Unity 元数据与 GUID，检查图集切片和运行时加载路径。

**第一批通过顺序**

1. 四人同框身高表，正、侧、背视图。先确认轮廓、衣物归属与色板。
2. 各一张小头像和待机精灵。在 Lantern Wood 的树影、南码头灯下、风暴夜景各看一次。
3. 通过后扩展差分、移动与战斗动作。录一段四人过桥、进门、治疗、闲聊的实际画面。
4. 最后画招募画和多人 CG。若小图辨认失败，先改剪影，暂缓批量制作。

<a id="brief"></a>
## 06　多人协作出图模板

**敌人制作约定**　每次设计、重画或新增怪物和 Boss，先打开[敌人总览 PNG](Documentation/Art/Enemy-Reference.png)。选出最接近的卡片编号，核对脸、头身比、轮廓、配色和像素粗细。出图时附上这张总览和所选角色的原图，说明服装、材质和环境光分别参考哪张。新增或更换造型后，更新 [EnemyReference.cs](Assets/Cinderport/World/EnemyReference.cs)，保留已有编号，在 Unity 里点 `Cinderport → Export Enemy Reference` 覆盖同一张 PNG，检查并随改动一起提交。

每次交接附上实际参考图，标明哪张管脸、哪张管服装、哪张管光线。每轮只改变一个变量。将已确认设定回填本页，避免下一位创作者把候选稿当成定稿。

> **示例 · Kael 第一轮概念稿**
> 为原创俯视角像素 RPG《余烬港》画一张角色设定表。附图 Traveler_Rest 只参考头身比和轮廓粗细，Dispatch 只参考像素质感。凯尔是热心、偶尔胆怯的儿时好友。铜棕短发、粗眉、苔绿色短外套、栗红皮革圆盾。画正面、左侧、背面三视图，脚底在同一水平线上，侧面保留盾与下巴之间的空隙。中性浅灰背景，均匀光照，色块边缘清晰。完整保留头发和鞋底。避免紫围巾、主角背包、文字、水印、光效与界面。此轮只确认剪影和配色。

| 每张图的交接记录 | 填写内容 |
|---|---|
| 身份 | 角色、章节、场景、资产名、版本、候选或定稿 |
| 参考 | 附图路径、必须保留的细节、允许改变的部分 |
| 构图 | 镜头、姿势、视线、光源、留白、裁切范围 |
| 交付 | 文件尺寸、透明度、导入设置、实际游戏截图 |
| 复核 | 角色连续性、地图可读性、剧情是否提前泄露、修改意见 |
