# Cinderport · シンダーポート · 余烬港

[English](#en) · [日本語](#ja) · [简体中文](#zh) · [Art Bible / 美術設定集 / 美术设定集](ART_BIBLE.md) · [Credits / 制作者 / 作者](#credits)

<a id="en"></a>

## English

Open the project in **Unity 2022.3.41f1**. Choose **Cinderport → Play From Main Menu**, then **New story** or **Continue**. The public browser demo is offline. The archived WebGL build predates the animated loading screens. The current Unity project has 65 enabled scenes.

[Chapter One](Documentation/Chapter-One.md#en) · [Combat and equipment](Documentation/Chapter1-Combat.md#en) · [Art Bible](ART_BIBLE.md#en) · [Enemy reference](Documentation/Art/Enemy-Reference.png) · [WebGL build notes](Tools/WebGL/README.md#en)

### Start a story

In **The Beginning**, Linn teaches movement, a sword strike, a spark, a roll, a block and a full sip of tonic. For each bell, tap guard on gold and land a counter within one second. The first cue waits for you. The second uses live timing. Interact at the south gate to enter Lantern Wood. Continue remembers each lesson. Existing saves and Free roam keep their original starting points.

Once both bells ring in The Beginning, you can practice against the blue slime on the right or head south to peaceful Lantern Wood. Tap guard on gold, then attack. Your first counter that damages an enemy earns 5 extra gold, even if you save it for later.

Pip is waiting for two flashes from the Gull. Bring the crew home and reopen the five postal roads. Return to Mara in Bell Square and choose **Take the watch**. Cast off from the Shipyard, follow the pilot's three clues and steer through rings I and II. On **Last Watch Atoll**, find Nia, release both winches and ring the bell on the north quay. The guardian stays out at sea. Fight from shore with ranged attacks. Nia can lend you a bow. Return to Pip for Lantern Night. The five replies and the flag hunt are optional. See the [route guide](Documentation/Chapter-One.md#en).

Walk through ordinary exits. At a waylight portal, use **F / A / ×** and pick a destination. In a story save, open **Journal → Memories** for unlocked scenes and replies. Choose **Voyage and side stories** for the voyage, 20 stories and six favors. A delivered letter also has a **View scene** button. The [storyboard](Documentation/Chapter-One-Storyboard.md) contains ending spoilers.

### Find a quest

During play, press **Esc / Start → Quests** under the current objective. The gold card shows the main story and its next step. Blue rows list available side quests, locations and progress. Select **Track** to follow one, or **Errands** to see who needs supplies. **Tab** opens the journal. The title screen is for starting or resuming a game.

### Equipment and controls

New story starts with a sword and one spell, **Ember**. Press Q or LB / L1 to hit one target for 1 damage. It costs 4 MP and recharges in 3 seconds. **One last loaf** upgrades it to Fireball in the same slot. Side quests teach the remaining skills. Open **I → Armory** to choose two weapons, three spells and a quick potion. A specific potion shows **Empty** in gold when depleted. **Automatic** uses River Tonic before Sunburst Elixir. Left and right on the D-pad skip depleted items without using them.

[Default bindings](#controls) use **Cycle and cast**. With only one spell, just cast it. For separate buttons, choose **Settings → Controls → Spell controls → Direct cast**. The three slots use Xbox Y / X / LB or PlayStation △ / □ / L1. Swap weapons by pressing the left stick, or use LT / L2 if the stick is bound to guard. With either layout, toggle lock and flick the right stick to change targets.

Save version 9 migrated the five-slot loadout to two active slots. Keep the original five weapon assets on the prefab. They supply the collection and its upgrade history. Version 10 also saves the Oathblade.

### The Last Ferry

Southwest of the ferry sign in Old Crossing, interact with the candle boat to challenge the optional **Oathbound Knight**. The eastern path to Spider Den stays open. Only a counter after a perfect guard can damage him. At 500 of 1,000 HP he kneels, grips his locket and rises with red eyes. He can no longer be staggered by counters. Guard each moon wave separately. Move out of the cracked water, watch for a flanking step and prepare for **Eclipse** at 350 HP. His six-move chains at 200 HP become eight at 100 HP. After victory, return to the shallows and take the sword.

Open **Cinderport → Open Scene → Inland → The Last Ferry** in Unity. See the [duel guide](Documentation/Chapter-One.md#knight-en) and the [offline motion viewer](Documentation/Art/Oathbound-Knight.html).

### Map authoring for contributors and agents

**Every playable map needs its own editable `Assets/Scenes/<Map Name>.unity` file.** This includes towns, outdoor areas, interiors, camps, mazes and boss arenas. Show the actual layout in Scene View. Runtime effects may supplement it. Empty scenes and script-only maps inside another scene are incomplete.

1. Commit the scene, its Unity-generated `.meta` file and any new assets with their metadata.
2. Expose editable spawns, exits, scenery, colliders and enemy positions where applicable. Use those positions in play.
3. Append and enable the scene in `ProjectSettings/EditorBuildSettings.asset`. Preserve existing indices and add it to **Cinderport → Open Scene**.
4. Connect both directions of travel and save recovery. Test direct Play and normal entry. Move a marker and verify its effect in play. Run `Cinderport.CinderportSceneCheck.Run` in a separate Unity batch process.
5. Push game work to `cinderport` and create or update a pull request targeting `main` after each push. Write documentation and PRs in English, Japanese and Simplified Chinese. Merge only when requested. Keep the original demo intact.

### Exploration and trials

Select a root and press **F** to frame it. The [scene index](#scenes) lists 33 exploration scenes at build indices 29–61. Indices 0–28 stay in place. The Last Ferry is 62, The Beginning is 63 and Last Watch Atoll is 64. `ExplorationStage` stores each layout. Direct Play uses an isolated `.sceneTest` save and loads shared port systems. Normal entry adds the selected scene, then unloads it on exit. Camps and activities pause the outer map and restore your previous position. Take the South Pier boat to Reedwater. Continue returns to South Pier after a Reedwater outing or to the shipyard entrance after a sea expedition.

- **Secret rooms.** Reedwater Coast, Copperpine Ridge and Hushwick each hide a glowing fissure. Help a traveler or catch a rare crab to mark the entrance with a diamond. Read the chest clue and light the two seals in order. Claim each chest once and leave through the original entrance.
- **Shipyard.** Complete the landing activity at Saltglass Cay, The Riven Gull or Beacon Reef, then interact again for its battle map. Defeat three guard groups, investigate the sites and summon the boss in the north. Boarding and menu exits lock during combat. Sites and first wins persist.
- **Lantern search.** In High Lanterns, pick a recruited friend. Collect nine clues across Where the Lantern Fell, Lantern Ford and Echo Pines, then escort the traveler home. Each companion earns one first-clear reward.
- **Interiors and wilderness.** Move `Arrival`, `Exit` or interaction parents. Each approach has its own arrival. Keep arrivals outside walls and exit triggers. Place fishing sites on walkable shore tiles with water on at least one horizontal side. Floats and ripples follow. Run the scene check after moving markers. Enemy icons preview placements. Save state determines live enemies and rewards. Keep collisions, water and the map aligned with terrain.
- **Camps and activities.** Use 1280 × 720 canvas coordinates. `Scenery` holds static art, `Sites` interactions and `Walk Area` movement limits. The game supplies characters, weather, quest state and motion. `Winch` positions the wreck’s salvage gauge. Preserve the index order of `Sites` and `Approaches`. Edit existing scenes directly. Run `ExplorationSceneGenerator.Generate` in a separate batch process only to create missing scenes. It skips existing files.
- **Companions.** Meet each friend and read their letter. Kael requires the three mail-boat stories and a victory at West Kiln. Luna needs five stories including the first two star-chart stories and a victory at Tide Shrine. Aria needs seven including the first two fox stories, two spare river herbs, the inland charter and two relics. Free roam keeps the story and delivery requirements and drops the main-route gates. Speak again, clear the four floors and defeat the guardian to invite them. **Guide me** tracks the trial and return visit. Previous recruits remain available on old saves.
- **Editing trials.** The [trial scenes](#trials) lay four floors side by side. Move `Arrival`, sprites under `Patrols`, `Guardian` or the whole icon-and-ring parent. Floor spacing is for editing. Direct Play bypasses prerequisites with `.sceneTest` and starts on floor one or in the chosen arena. The port supplies the camera, light, HUD and player. The trial becomes the active additive scene with one floor enabled. Update paths, walls and the chart together.

### Audio and lighting checks

[Map music](Documentation/Map-Music.md#en) lists one theme for each of the 64 playable maps and the main menu. Try The Beginning → Lantern Wood → Eastwatch, then return to Lantern Wood during the fade. The last map you enter should keep playing.

The [17 battle tracks](Documentation/Chapter-One.md#music-en) follow gallery order. Enter from exploration. Listen through a loop, defeat the boss and check for one victory cue followed by map music. Replaying an illustration keeps the current track.

Use **Build And Run** for camera or light changes. Enter Crystal Keep from Lantern Bridge, then reload a pre-fight save and re-enter with companions. Confirm that animation continues through the first attack, pause stays closed and `Player.log` contains neither `Light2D.GetTopMostLitLayer` nor `Arena camera lost`. In this URP 14 project, a runtime `AddComponent<Light2D>()` may lack sorting layers in a player build. Use a scene light or a prefab with **Target Sorting Layers** assigned. The HUD can keep drawing even when the arena renderer stops.

[Scene and control tables](#controls) · [Original demo, authors and terms](#credits) · [日本語](#ja) · [简体中文](#zh)

<a id="ja"></a>

## 日本語

**Unity 2022.3.41f1** で開き、**Cinderport → Play From Main Menu** から **New story** または **Continue** を選びます。公開ブラウザー版は停止中です。保存されている WebGL 版はロード画面のアニメーション追加前のものです。最新の内容は Unity プロジェクトで遊べます。 現行の Unity プロジェクトでは65シーンが有効です。

[第1章ガイド](Documentation/Chapter-One.md#ja) · [戦闘と装備](Documentation/Chapter1-Combat.md#ja) · [美術設定集](ART_BIBLE.md#ja) · [敵の一覧画像](Documentation/Art/Enemy-Reference.png) · [WebGL ビルド手順](Tools/WebGL/README.md#ja)

### 物語を始める

**The Beginning** では Linn と一緒に移動、剣での攻撃、火の粉、ローリング、ガード、薬を飲み切る練習をします。金色でガードを押し、1秒以内に反撃を当てるたびに鐘が鳴ります。1度目の合図は待ってくれますが、2度目は実戦と同じタイミングです。南門で決定すると Lantern Wood に進みます。Continue で課題の続きから再開できます。旧データと自由探索の開始場所は変わりません。

The Beginning で二つの鐘が鳴ったら、右手の青いスライムで練習するか、南門から魔物のいないランタンの森へ進みます。輪が金色になったらガードを押し、続けて攻撃します。初めて反撃で敵にダメージを与えると、金貨5枚を追加で獲得できます。後の戦闘でも狙えます。

Pip は Gull 号が二度光るのを待っています。船員たちを助け、五つの郵便路を開きましょう。Bell Square の Mara に話しかけて **Take the watch** を選び、Shipyard から出航します。水先人の手掛かりを三つ集め、輪を I、II の順に通ってください。**Last Watch Atoll** で Nia を見つけ、巻き上げ機を2基とも解放して北の岸壁で鈴を鳴らします。守り手は沖にいるので、岸から遠距離攻撃で戦いましょう。弓は Nia から借りられます。港に戻って Pip と灯籠祭を迎えましょう。返事5通と旗集めは任意です。詳しくは[進行ガイド](Documentation/Chapter-One.md#ja)へ。

通常の出口は歩いて通れます。灯りのある転移門では **F / A / ×** で行き先を選びます。ストーリーのセーブでは **Journal → Memories** で本編と受け取った返事の場面を再生できます。航海、20話の物語と6件の頼み事は **Voyage and side stories** にあります。返事をもらった手紙の **View scene** からも開けます。[本編の絵コンテ](Documentation/Chapter-One-Storyboard.md)には結末のネタバレがあります。

### クエストを探す

ゲーム中に **Esc / Start** でポーズし、現在の目標の下にある **Quests** を開きます。金色の欄はメインストーリーの次の目標です。青い行には進められるサイドクエスト、行き先、進行状況が並びます。**Track** で追跡し、**Errands** で住民に届ける品を確認します。**Tab** で日誌を開けます。タイトル画面からはゲームの開始と再開ができます。

### 装備と操作

新しい物語は剣と呪文 **Ember** 一つで始まります。Q または LB / L1 で敵1体に1ダメージを与えます。消費は4 MP、再使用まで3秒です。**One last loaf** を終えると同じ枠で Fireball に成長します。ほかの技はサイドクエストで習得します。**I → Armory** で武器2本、呪文3枠、すぐに飲む薬を設定します。種類を指定した薬が切れると金色で **Empty** と表示されます。**Automatic** は River Tonic を先に使い、なくなると Sunburst Elixir に切り替わります。十字キーの左右は在庫のある物だけを選び、消費しません。

[初期設定](#controls)は **Cycle and cast** です。呪文が1つなら発動ボタンだけで使えます。**Settings → Controls → Spell controls → Direct cast** では3枠を Xbox の Y / X / LB または PS の △ / □ / L1 に割り当てます。武器切替は左スティック押し込みです。ここがガードの場合は LT / L2 で切り替えます。どちらの設定でもロック中に右スティックを弾くと対象が変わります。

セーブ形式 v9 で従来の5枠が携行用の2枠に移行しました。所持品と強化履歴を維持するため、プレハブの武器アセット5つは残してください。v10 は Oathblade の保存にも対応します。

### 最終便の渡し場

Old Crossing の渡船標識から南西にある、ろうそくを載せた紙の舟を調べると、隠しボス **Oathbound Knight（誓いを違えた騎士）** に挑めます。東の Spider Den へ直行することもできます。ダメージを与えられるのはジャストガード後の反撃だけです。1,000 HP が500になると、騎士は膝をついてロケットを握り、赤い目で立ち上がります。以後は反撃しても攻撃が続きます。月光波は1発ずつ防ぎ、水面に亀裂が走ったら移動してください。背後への回り込みと350 HP からの **Eclipse** に注意。200 HP で6連撃、100 HP で8連撃になります。勝利後は浅瀬に残った剣を拾えます。

Unity では **Cinderport → Open Scene → Inland → The Last Ferry** から開けます。[決闘の攻略](Documentation/Chapter-One.md#knight-ja)と[オフラインのモーション資料](Documentation/Art/Oathbound-Knight.html)もあります。

### マップを追加する開発者とエージェントへ

**遊べるマップには必ず、編集可能な専用シーン `Assets/Scenes/<Map Name>.unity` を用意します。** 街、野外、室内、キャンプ、迷宮、ボス部屋が対象です。Scene View で実際の配置を見せ、実行時の処理で演出を補います。空のシーンや、別のシーンの中でスクリプトだけで生成したマップは未完成です。

1. シーンと Unity が生成した `.meta`、新規アセットとそのメタデータを一緒にコミットします。
2. 必要に応じて、出現地点、出口、背景物、当たり判定、敵の位置を編集可能にし、プレイ中もその位置を使います。
3. `ProjectSettings/EditorBuildSettings.asset` の末尾にシーンを追加して有効化します。既存番号を維持し、**Cinderport → Open Scene** にも追加します。
4. 往復移動とロード時の復帰を接続します。直接 Play と通常ルートの両方を試し、マーカー移動が反映されることを確認します。別の Unity バッチプロセスで `Cinderport.CinderportSceneCheck.Run` を実行します。
5. 変更は `cinderport` にプッシュし、その都度 `main` 宛ての PR を作成または更新します。文書と PR は英語、日本語、簡体字中国語で記述します。依頼を受けてからマージし、元のデモを維持します。

### 探索と仲間の試練

ルートを選んで **F** で表示を合わせます。[シーン一覧](#scenes)の探索マップ33件はビルド番号29～61です。既存の0～28を維持し、62が The Last Ferry、63が The Beginning、64が Last Watch Atoll です。配置は `ExplorationStage` に保存します。直接 Play は独立した `.sceneTest` セーブで港の共通機能を読み込みます。通常の入場ではシーンを追加読込し、退出時に解放します。キャンプや活動の間は外のマップを止め、終了時に元の位置に戻します。Reedwater へは South Pier から乗船します。再開地点は Reedwater 探索後が South Pier、海上探索後が造船所の入口です。

- **隠し部屋**　Reedwater Coast、Copperpine Ridge、Hushwick に光る亀裂が1つずつあります。旅人を助けるか珍しいカニを捕まえると入口にひし形が付きます。宝箱の手掛かりを読み、両側の封印を順番に灯します。報酬は各箱1回で、元の入口に戻ります。
- **造船所**　Saltglass Cay、The Riven Gull、Beacon Reef の上陸イベント後に再び調べると戦闘マップに入れます。守衛3組を倒し、各地点を調べて北でボスを呼び出します。戦闘中は乗船とメニューからの退出が封じられます。調査地点と初勝利は保存されます。
- **灯りの捜索**　High Lanterns で加入済みの仲間を1人選びます。Where the Lantern Fell、Lantern Ford、Echo Pines で手掛かりを9つ集め、旅人を送り届けます。初回報酬は仲間ごとに1回です。
- **屋内と野外**　`Arrival`、`Exit`、または調べる場所の親を移動します。各進入路に到着地点があります。壁と出口の判定を避け、釣り場は左右どちらかが水に接する歩行可能な岸に置きます。浮きと波紋も移動します。配置変更後にシーン検査を行います。敵のアイコンは配置の目安で、出現と報酬はセーブに従います。地形、当たり判定、水域、地図を合わせてください。
- **キャンプと活動**　1280 × 720 の座標を使います。`Scenery` は静物、`Sites` は操作地点、`Walk Area` は移動範囲です。キャラクター、天候、クエスト状態、動きは実行時に制御します。沈没船の `Winch` は引き上げゲージの位置です。`Sites` と `Approaches` の順序を守ります。既存シーンは直接編集します。`ExplorationSceneGenerator.Generate` は不足分を作る場合だけ別バッチで実行し、既存ファイルは保持します。
- **仲間**　出会って手紙を読みます。Kael は郵便船の3話と West Kiln の勝利、Luna は星図の最初の2話を含む5話と Tide Shrine の勝利が必要です。Aria は子ギツネの最初の2話を含む7話、余分な川の薬草2つ、内陸の依頼、遺物2つが必要です。自由探索ではサイドストーリーと納品が条件です。再度話し、4階層と守護者を突破して誘います。**Guide me** で試練と再訪を追跡できます。旧セーブで加入した仲間も使えます。
- **試練の編集**　[試練シーン](#trials)は4階層を横に並べています。`Arrival`、`Patrols` 内のスプライト、`Guardian`、アイコンと光輪を含む親を移動します。階層間隔は編集用です。直接 Play は `.sceneTest` を使い、前提条件を省略して1階または選択したボス部屋から開始します。港がカメラ、照明、HUD、主人公を提供し、追加読込した試練がアクティブになります。プレイ中は現在の階だけが有効です。通路、壁、地図を同時に更新します。

### 音楽と照明の確認

[マップの音楽](Documentation/Map-Music.md#ja)に、プレイ可能な64マップとメインメニューの専用曲をまとめました。The Beginning → Lantern Wood → Eastwatch と進み、曲が切り替わる途中に Lantern Wood へ引き返して、最後に入った場所の曲が続くか確かめます。

[戦闘曲17曲](Documentation/Chapter-One.md#music-ja)は図鑑順です。探索から戦闘へ入り、1周以上聴いてから撃破し、勝利曲が1回だけ流れてマップ曲に戻ることを確認します。イラストの再生中は現在の曲を保ちます。

カメラや照明の変更は **Build And Run** で確認します。Lantern Bridge から Crystal Keep に入り、戦闘前のセーブをロードして仲間と再入場します。初撃まで動きが止まらず、ポーズ画面が開かず、`Player.log` に `Light2D.GetTopMostLitLayer` と `Arena camera lost` が出ないことを確認します。この URP 14 環境では実行時の `AddComponent<Light2D>()` でビルド版のレイヤーが未設定になることがあります。シーン内の光源か **Target Sorting Layers** 設定済みのプレハブを使います。描画が止まっても HUD だけが動き続ける場合があります。

[操作・シーン一覧](#controls) · [旧デモ・制作者・利用条件](#credits) · [English](#en) · [简体中文](#zh)

<a id="zh"></a>

## 简体中文

用 Unity 2022.3.41f1 打开工程，选择 **Cinderport → Play From Main Menu**，再选 **New story** 或 **Continue**。当前工程启用了 65 个场景。公开网页版已下架，仓库中保留的旧版 WebGL 构建不含动态加载画面。请在 Unity 中体验最新内容。

[第一章指南](Documentation/Chapter-One.md#zh) · [战斗和配装](Documentation/Chapter1-Combat.md#zh) · [美术设定集](ART_BIBLE.md#zh) · [敌人总览](Documentation/Art/Enemy-Reference.png) · [网页构建说明](Tools/WebGL/README.md#zh)

### 开始旅程

在 **The Beginning**，Linn 会带你练习移动、挥剑、施法、翻滚、格挡和喝完一瓶药。看到金色提示时按格挡，一秒内按攻击，反击打中才会响铃。第一声会等你，第二声按实战节奏来。两声铃响后，在南门互动进入 Lantern Wood。Continue 记住当前的练习步骤，旧档和自由探索仍从原来的位置开始。

The Beginning 的两声铃响后，可以找右侧的蓝史莱姆练手，也可以直接从南门进入没有怪物的提灯林。见金环点按格挡，再按攻击。首次反击对敌人造成伤害会额外获得 5 金币，留到以后再拿也可以。

Pip 一直在等海鸥号闪两下灯。先救回船员，重开五条邮路，再到钟广场找 Mara 选 **Take the watch**。从船厂亲自开船，找齐领航员留下的三条线索，依次穿过 I、II 两道光圈。抵达 **Last Watch Atoll（守望环礁）** 后，找到 Nia，松开两座绞盘，去北岸石堤摇铃。守护者始终留在海里，站在岸上用远程攻击迎战。没带弓也可以向 Nia 借。回港后与 Pip 共度提灯节。五封回信和寻旗任务均可选做。详见[第一章路线](Documentation/Chapter-One.md#zh)。

普通出口直接走过。有航灯的传送口按 **F / A / ×** 再选目的地。剧情存档可从 **Journal → Memories** 回看已解锁的主线和回信插画。选 **Voyage and side stories** 可回看航海、20 条故事和 6 项委托的插画。已收到回信的信件里也有 **View scene** 按钮。[主线分镜表](Documentation/Chapter-One-Storyboard.md)含结局剧透。

### 查看任务

进入游戏后按 **Esc / Start**，在当前目标下方选择 **Quests**。金色卡片显示主线和下一步，蓝色列表显示可做的支线、地点和步骤。选择 **Track** 追踪故事，打开 **Errands** 查看居民要的材料。**Tab** 打开日志。启动画面保留开始和继续游戏等选项。

### 配装与操作

按 **I** 或打开暂停菜单的 **Armory**，可配置两把武器、三个法术槽和快捷药水。新故事开局带一把剑和一个技能 **Ember**。按 Q 或 LB / L1 施放，单体 1 点伤害，消耗 4 MP，冷却 3 秒。完成 **One last loaf** 后原位升级为 Fireball。其余技能通过支线学习。按 **H** 或手柄十字键上喝药，指定药水用完时不会自动消耗另一种。配装页会把空瓶标成金色 **Empty**。选 **Automatic** 可优先使用 River Tonic，用完再用 Sunburst Elixir。

键盘按 **1 / 2** 直选武器，按 **X** 切换。**Q、E、R** 直接施放对应栏的法术。[默认手柄操作](#controls)会跳过空栏，仅装备一个法术时直接施放即可。要给三个法术各用一个键，可在 **Settings → Controls → 手柄 → Spell controls** 选 **Direct cast**。两种布局都用 **Z** 或按下右摇杆锁定，再按解除，锁定时拨右摇杆切换目标。直放模式按下左摇杆换武器，若左摇杆已设为格挡则用 LT / L2 换武器。十字键左右只切换有库存的物品，不会消耗它们。

存档 v9 将旧五格配装迁移到两个随身槽。保留原武器目录和强化等级。预制体的五份旧武器资源仍用于构建收藏，不能按随身槽数量删除。v10 存档也会保留誓约之剑。

### 末班渡船

在 **Old Crossing** 渡船路牌的西南方，调查烛光纸船即可挑战隐藏 Boss **失约骑士**。也可向东直达 Spider Den。只有精准格挡后的主动反击能扣血。骑士有 1,000 HP，降至 500 HP 时跪地握住挂坠，红眼起身后不会被反击打断。两道月光剑波要分别格挡。留意绕背和脚下的裂痕，350 HP 起准备应对 **Eclipse**。200 HP 起变为六连招，最后 100 HP 变为八连招。胜利后回浅水处亲手拔剑。

在编辑器选择 **Cinderport → Open Scene → Inland → The Last Ferry**。另见[决斗指南](Documentation/Chapter-One.md#knight-zh)和[离线动作预览](Documentation/Art/Oathbound-Knight.html)。

### 给开发者和协作助手的地图规范

**每次新增地图都必须在 `Assets/Scenes/` 创建独立、可编辑的 `.unity` 场景。** 城镇、野外、室内、营地、迷宫和 Boss 房都适用。在 Scene View 展示实际布局，运行时可补充演出。空场景或完全依靠脚本在另一张图内临时生成的地图都不算完成。

1. 提交场景、Unity 生成的 `.meta` 文件，以及新资源和对应元数据。
2. 按需要把出生点、出口、布景、碰撞和敌人位置设置成可编辑对象，游戏运行时读取这些实际位置。
3. 把场景追加到 `ProjectSettings/EditorBuildSettings.asset` 末尾并启用，保留旧索引，在 **Cinderport → Open Scene** 增加入口。
4. 接好往返路径和读档恢复。分别测试直接 Play 与游戏内进入，移动标记后确认游戏里也发生变化。另开 Unity 批处理进程运行 `Cinderport.CinderportSceneCheck.Run`。
5. 游戏改动推送到 `cinderport`。每次推送都向 `main` 创建或更新 PR。文档与 PR 提供英文、日文、简体中文。收到合并指示后再合并，保留原版试玩。

### 探索与伙伴试炼

从 **Cinderport → Open Scene** 选择[场景表](#scenes)中的地图，或直接打开 `Assets/Scenes/` 下的同名文件。选中场景根节点后按 **F** 聚焦。原有 0–28 号场景和 29–61 号的 33 张探索地图保留原顺序。62 是 The Last Ferry，63 是 The Beginning，64 是 Last Watch Atoll。

每张地图用 `ExplorationStage` 保存布局。直接 Play 会用独立的 `.sceneTest` 存档载入港城提供的相机、角色和界面，再进入选中的场景。正常游玩从原入口叠加载入，退出时卸载。营地和活动暂停外层地图，离开后继续原位置。Reedwater 在南码头 South Pier 选船前往，存档从南码头继续，乘船探索的存档从船厂入口继续。

- **隐藏房间**　Reedwater Coast、Copperpine Ridge 和 Hushwick 各有一道发光的裂缝。帮助路上的旅人或追上稀有螃蟹后，区域地图会用菱形标出对应入口。调查箱子取得提示，依次点亮两侧的封印。每个箱子只能领取一次，离开房间时回到原来的入口。
- **船厂出海**　首次在 Saltglass Cay、The Riven Gull、Beacon Reef 完成靠岸活动后，再按交互键进入对应的战斗地图。每张图有三组守卫，清理后逐处调查，在北侧召唤 Boss。挑战开始后，南侧登船点和暂停菜单的离场入口会关闭，胜利后恢复。已调查的点和首胜会保存。
- **伙伴寻灯**　在 High Lanterns 选择一位已入队的伙伴，依次穿过 Where the Lantern Fell、Lantern Ford、Echo Pines，找齐九条线索后护送旅人返回。每位伙伴首次成功时会获得一次奖励。

- **室内和野外**　拖动 Arrival、Exit 或交互点父节点。野外路线各有对应的 Arrival。落脚点要避开墙体和出口交互范围。钓点放在左右至少一侧临水的可走岸格，浮漂和涟漪会跟随钓点。运行 `CinderportSceneCheck.Run` 可检查这些位置。敌人位置用图标预览，实际敌人和奖励根据存档生成。改地形时同步检查碰撞、地图和水域。
- **营地和活动**　按 1280 × 720 画布坐标编辑。Scenery 保存静态布景，Sites 保存互动位置，Walk Area 控制移动范围。角色、天气、任务状态与动画由运行时控制。沉船的 Winch 控制打捞条位置。
- **维护**　保留 Sites 和 Approaches 的索引顺序。编辑已有地图请直接保存场景。`ExplorationSceneGenerator.Generate` 仅用于在独立 Unity 批处理进程中创建缺失文件，已有场景不会被覆盖。

正常游戏中，初识伙伴后先接信。港城故事完成数按存档累计，Kael 需要完成邮船三篇，Luna 需要至少五篇且含星图前两篇，Aria 需要至少七篇且含幼狐前两篇，另需交付两份主线预留外的河草。剧情模式下，Kael 在西炉战后、Luna 在潮汐神殿战后、Aria 在接到内陆委托并收回两件遗物后开放试炼。自由探索只保留原支线和交付条件。再次交谈接受试炼，通过四层迷宫和守关战后才能邀请入队。可从伙伴来信选择 Guide me 追踪试炼和回访路线。直接在编辑器运行试炼场景时使用独立测试存档，跳过前置任务。旧存档中已经招募的伙伴依然可以照常出战和进入试炼。

[试炼场景](#trials)可以从 **Cinderport → Open Scene** 或直接从 `Assets/Scenes/` 打开。每座迷宫的四层在 Scene View 里横向排开。选中楼层根节点按 **F** 聚焦。移动 `Arrival` 调整出生点，移动 `Patrols` 下的精灵或 `Guardian` 调整敌人位置。移动交互点时请拖动包含图标和光圈的父节点。楼层根节点的间距只用于编辑器排版。

直接 Play 会用独立的 `.sceneTest` 存档，从第一层或选中的守关战开始。港城提供共用的相机、灯光、HUD 和角色。选中的试炼叠加载入并成为当前场景，运行时只启用所在楼层。改变迷宫结构时，同步修改道路、墙体碰撞和地图。

### 配乐与灯光回归检查

[地图配乐表](Documentation/Map-Music.md#zh) 收录 64 张可游玩地图和主菜单各自的主题曲。试着从 The Beginning 走到提灯林，再去东望，趁音乐还在切换时折返。最后应该只听到提灯林的曲子。

17 位 Boss 的战斗曲按图鉴顺序登记在 [第一章曲目表](Documentation/Chapter-One.md#music-zh)。测试时从探索区进入战斗，让战斗曲至少循环一次。击败 Boss 后，战斗曲应直接过渡到一次胜利演奏，随后恢复地图音乐。打开图鉴回看插画时保留当前配乐。

改动相机或照明后用 **Build And Run** 验证。从 Lantern Bridge 进入 Crystal Keep，再读取战前存档带伙伴重进。确认第一招期间画面持续更新、暂停菜单保持关闭，`Player.log` 里没有 `Light2D.GetTopMostLitLayer` 和 `Arena camera lost`。本项目的 URP 14 环境中，运行时调用 `AddComponent<Light2D>()` 可能使独立构建缺少排序层。使用场景灯光或预先指定 **Target Sorting Layers** 的预制体。即使场地渲染停止，HUD 仍有可能正常更新。

[操作与场景表](#controls) · [原版试玩、作者和使用须知](#credits) · [English](#en) · [日本語](#ja)

<a id="controls"></a>

## Controls · 操作方法 · 默认操作

| English | 日本語 | 简体中文 | Keyboard · キーボード · 键鼠 | Xbox | PS |
| --- | --- | --- | --- | --- | --- |
| Move, aim | 移動・照準 | 移动、瞄准 | WASD, Mouse | LS, RS | LS, RS |
| Interact | 調べる | 互动 | F | A | × |
| Pause, then choose Quests | ポーズして Quests | 暂停后选 Quests | Esc | Start | Options |
| Light attack, counter | 弱攻撃・反撃 | 轻攻、反击 | LMB | RB | R1 |
| Heavy attack | 強攻撃 | 强攻 | Shift + LMB | RT | R2 |
| Guard, roll | ガード・回避 | 格挡、翻滚 | RMB / V, Space | LT, B | L2, ○ |
| Switch weapon | 武器切替 | 切换武器 | X / 1 / 2 / Wheel | Y | △ |
| Lock or release | ロック切替 | 锁定或解除 | Z | RS click | R3 |
| Select next spell | 次の呪文 | 下一个法术 | Q / E / R | X | □ |
| Cast | 発動 | 施法 | Q / E / R | LB | L1 |
| Drink, use buff | 飲薬・強化 | 喝药、使用增益 | H, G | ↑, ↓ | ↑, ↓ |
| Select potion, buff | 薬・強化の選択 | 切换药水、增益 | Armory, T | ←, → | ←, → |

<a id="scenes"></a>

## Exploration scenes · 探索シーン · 探索场景

| Open Scene | Maps · マップ · 地图 |
| --- | --- |
| The Beginning | [Training pier · 練習用の桟橋 · 练习栈桥](Assets/Scenes/The%20Beginning.unity) |
| Interiors | The Brass Mug, Chart Library, Star House, Glass Garden, The Lost Archive, Prism Mine, Driftglass Isle, Moonvault, Bronze Works, Glassworks |
| Reedwater | Reedwater Coast, Copperpine Ridge, Hushwick, The Drowned Choir, Cinder Aqueduct, The Keel Archive, The Star Forge, The Seed Vault |
| Activities | Trail Camp, The Sounding Sea, The Fourth Place, The Bell at Low Tide, Where the Lantern Fell, Lowglass, Lantern Revel, Saltglass Cay, The Riven Gull, Beacon Reef, Amber Shoals, The Sunken Hold, Starlit Breakwater, Lantern Ford, Echo Pines, [Last Watch Atoll](Assets/Scenes/Last%20Watch%20Atoll.unity) |
| Inland | [The Last Ferry](Assets/Scenes/The%20Last%20Ferry.unity) |

<a id="trials"></a>

### Companion trials · 仲間の試練 · 伙伴试炼

| Companion · 仲間 · 伙伴 | Four floors · 4階層 · 四层迷宫 | Arena · ボス部屋 · 守关战 |
| --- | --- | --- |
| Kael | [Keelgrave](Assets/Scenes/Keelgrave.unity) | [Drowned Captain](Assets/Scenes/Drowned%20Captain.unity) |
| Luna | [Starfall Vault](Assets/Scenes/Starfall%20Vault.unity) | [Star Eater](Assets/Scenes/Star%20Eater.unity) |
| Aria | [Thornheart](Assets/Scenes/Thornheart.unity) | [Thorn Matron](Assets/Scenes/Thorn%20Matron.unity) |

<a id="credits"></a>

## Original demo · オリジナルデモ · 原版试玩

**Andrew Wong Wey Chee, Ng Kuan Kiet, Ooi Yun Teng, Adam Chong Zhi Hui**

The original project follows the [YouTube tutorial](https://youtube.com/playlist?list=PL6bqhqO0Ba776ksb3F9P_xmUMT9WvmfFT). The team also used online resources. The controls and spoilers in this section describe the original demo.

元のプロジェクトは上記の YouTube チュートリアルを参考に制作し、オンライン素材も使用しています。ここからは旧デモの操作とネタバレを含みます。

原版工程参考了上方 YouTube 教程，并使用网络素材。下列操作与剧透内容属于原版试玩。

- [Crystal Knight · クリスタルナイト · 水晶骑士](https://daxelheart.itch.io/crystal-knight)
- [Dungeon Asset Pack · 遺跡素材 · 遗迹素材](https://craftpix.net/freebies/free-top-down-ruins-pixel-art/)
- [Pixabay music · 楽曲 · 配乐](https://pixabay.com/music/search/rpg/)
- [Sword, characters and tutorial assets · 剣・キャラクター素材 · 剑与角色等教学素材](https://youtube.com/playlist?list=PL6bqhqO0Ba776ksb3F9P_xmUMT9WvmfFT)

| English | 日本語 | 简体中文 |
| --- | --- | --- |
| WASD moves, mouse aims, right-click attacks, 1–5 switch weapons. | WASD で移動、マウスで照準、右クリックで攻撃、1～5で武器切替。 | WASD 移动，鼠标瞄准，右击攻击，1–5 切换武器。 |
| Sword has low damage and a short cooldown. | 剣は低威力で再使用が速い。 | 单手剑伤害低，冷却短。 |
| Staff shots pass through walls and ponds. | 杖の弾は壁や池を貫通する。 | 法杖可穿过墙和池塘。 |
| Bow shots stop at walls and ponds. | 弓矢は壁や池で止まる。 | 弓箭会被墙和池塘挡住。 |
| Broadsword hits hard with a long cooldown. | 大剣は高威力で再使用が遅い。 | 重剑伤害高，冷却长。 |
| Gold Gun spends coins. | ゴールドガンはコインを消費する。 | 金币枪每次射击消耗金币。 |
| Slimes approach to attack. | スライムは近寄って攻撃する。 | 史莱姆贴身攻击。 |
| Ghosts attack from a distance. | ゴーストは遠くから弾を撃つ。 | 幽灵从远处攻击。 |
| Purple slimes drop globs over walls. | 紫スライムは壁越しに粘液を落とす。 | 紫史莱姆从上方越墙投下黏液。 |
| Crystal Knight fires a barrage. | クリスタルナイトは弾幕を放つ。 | 水晶骑士发射弹幕。 |
| Slime Queen fires globs and falls after ten attacks. | スライムクイーンは粘液弾を放ち、10回の攻撃で倒れる。 | 史莱姆女王发射黏液弹，十次攻击后倒下。 |
| Slime King shrinks and appears behind you. | スライムキングは縮んで背後に現れる。 | 史莱姆王缩小后出现在身后。 |
| Ghosts fight five to one in melee. | ゴースト5体と近接戦を行う。 | 近战时以一敌五，对手是幽灵。 |

### Notice · 注意事項 · 使用须知

All resources included in this project are provided for educational and project purposes only. Reusing, copying, redistributing, modifying, or republishing this project's files, code structure, or compiled assets without explicit permission from the authors is prohibited.

このプロジェクト内のすべてのリソースは、学習目的およびプロジェクト用途として使用されています。著作者の明確な許可なく、本プロジェクトのファイル・コード構成・コンパイル済みデータ・素材等を再利用、複製、再配布、改変、再公開することを禁止します。

本项目的资源仅供学习及项目用途。未经作者明确许可，禁止复用、复制、再分发、修改或重新发布本项目的文件、代码结构及编译后的资源。

Please develop your own solutions and respect the creators’ work. Some resources come from public tutorials and free asset libraries. If you own material here and need attribution, a correction or removal, please contact us. We will respond promptly. Thank you for playing.

自分で課題に取り組み、制作者の努力を尊重してください。公開チュートリアルやフリー素材を一部使用しています。クレジットの追加、修正、削除をご希望の権利者の方はご連絡ください。速やかに対応します。プレイしていただきありがとうございます。

请独立解决问题，尊重创作者的劳动。部分素材来自公开教程和免费素材库。权利人如需补充署名、修改或移除内容，请联系我们，我们会尽快处理。感谢游玩。
