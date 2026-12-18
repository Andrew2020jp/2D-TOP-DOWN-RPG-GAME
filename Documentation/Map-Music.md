# Map music · マップの音楽 · 地图配乐

[HarborMusic.cs](../Assets/Cinderport/Core/HarborMusic.cs) · [HarborScore.cs](../Assets/Cinderport/Core/HarborScore.cs) · [Music](../Assets/StreamingAssets/Cinderport/Music)

<a id="en"></a>
## English

The main menu and all 64 playable scenes have distinct themes. Try **The Beginning → Lantern Wood → Eastwatch**. Guitar gives way to flute, then pan flute and violin. A second route starts at **The Sounding Sea**. Sail to **Last Watch Atoll** and listen for the horn and oboe before calling Bellmaw. The table follows Build Settings. Each title links to a complete loop. The last three columns name two prominent sounds in each of the 56 new arrangements. Nine returning pieces keep their original titles.

The score follows the active scene even when the port stays loaded. Normal transitions crossfade over about 0.9 seconds. In Cinderport the storm brings *Waiting in the Rain* and the rescued ship brings *All Home*. The fog chime and the ghost ship's bell lower the music briefly. Each [boss](Chapter-One.md#music-en) takes over at the start of battle. The victory cue (*An Unbroken Voice* for Bellmaw, *Raise the Beacon* for other bosses) plays once before the local theme returns. Leaving a scene ends its special cue, including *The Sailing Song*. Gallery replays keep the current music.

To add a map, register its exact scene name, a distinct looping song and its title in `HarborMusic`. Match the Ogg filename to the song identifier, including case. Run `Cinderport.CinderportSceneCheck.Run` to detect missing or shared themes and duplicate recordings. Check a round trip in play, including a fast return before the fade finishes.

<a id="ja"></a>
## 日本語

メインメニューとプレイ可能な64シーンには、それぞれ専用の曲があります。**The Beginning → Lantern Wood → Eastwatch** と進むと、ギターからフルートへ、続いてパンフルートとヴァイオリンへと音色が変わります。**The Sounding Sea** から **Last Watch Atoll** へ船で渡ると、Bellmaw を呼ぶ前にホルンとオーボエが聞こえます。表はビルド設定の順です。曲名のリンクから1周分の音源を開けます。末尾の3列には新曲56曲の主な音色を2つずつ記載し、従来の9曲は元の曲名を残しました。

港が読み込まれたままでも、曲は現在のシーンに合わせて約0.9秒で切り替わります。Cinderport では嵐の後に『Waiting in the Rain』、船の救出後に『All Home』が流れます。霧の合図や幽霊船の鐘が聞こえる間は、曲の音量が下がります。戦闘開始時に[ボスごとの曲](Chapter-One.md#music-ja)へ移り、勝利曲（Bellmaw は『An Unbroken Voice』、ほかは『Raise the Beacon』）が1回流れると現地の曲に戻ります。『The Sailing Song』などの特別な曲は移動先には持ち越しません。図鑑で絵を見返しても曲は変わりません。

マップを追加するときは、正確なシーン名、専用のループ曲と曲名を `HarborMusic` に登録します。Ogg のファイル名は大文字と小文字まで曲の識別子に合わせます。`Cinderport.CinderportSceneCheck.Run` で曲の登録漏れ、使い回し、同一音源の重複を調べます。実際に往復して、切り替えの途中に引き返した場合も確かめてください。

<a id="zh"></a>
## 简体中文

主菜单和 64 张可游玩地图各有一首专属曲。沿着 **The Beginning → Lantern Wood → Eastwatch** 走，先听到吉他，接着是长笛，再换成排箫和小提琴。另一条试听路线从 **The Sounding Sea** 开船去 **Last Watch Atoll**，召唤鲸王之前能听到圆号与双簧管。下表按构建设置排序，点击曲名可打开完整的一轮音乐。末三列列出 56 首新曲各自的两种主要音色，沿用的 9 首保留原曲名。

即使港城仍在后台，配乐也会跟随当前所在场景，通常用约 0.9 秒交叉淡入淡出。港城遇上风暴时改播《Waiting in the Rain》，救回船后改播《All Home》。雾中提示音和幽灵船钟声响起时，音乐会暂时放轻。开战时切到对应的 [Boss 战曲](Chapter-One.md#music-zh)，胜利曲（鲸王为《An Unbroken Voice》，其他 Boss 为《Raise the Beacon》）播放一次后恢复当地配乐。《The Sailing Song》等特殊曲目不会带到下一张地图。图鉴回看保留当前音乐。

增加地图时，在 `HarborMusic` 登记准确的场景名、专用循环曲和曲名。Ogg 文件名需与曲目标识符的大小写一致。运行 `Cinderport.CinderportSceneCheck.Run` 检查漏配、共用曲目和重复音频。实机往返一次，再试试音乐还没淡出就折返。

## Track list · 楽曲一覧 · 曲目表

| Scene · シーン · 场景 | Title · タイトル · 曲名 | m:ss | English | 日本語 | 简体中文 |
| --- | --- | ---: | --- | --- | --- |
| Main Menu | [One Light Offshore](../Assets/StreamingAssets/Cinderport/Music/Beacon.ogg) | 0:53 | Returning theme | 既存曲 | 原有曲目 |
| Lantern Wood | [Letters in the Leaves](../Assets/StreamingAssets/Cinderport/Music/Leafpost.ogg) | 0:56 | Flute and clarinet | フルートとクラリネット | 长笛与单簧管 |
| Eastwatch | [A Kite over Eastwatch](../Assets/StreamingAssets/Cinderport/Music/Eastwind.ogg) | 1:10 | Pan flute and violin | パンフルートとヴァイオリン | 排箫与小提琴 |
| Old Crossing | [Two Tugs in the Fog](../Assets/StreamingAssets/Cinderport/Music/Ropeline.ogg) | 0:55 | Oboe and cello | オーボエとチェロ | 双簧管与大提琴 |
| Spider Den | [A Thread of Light](../Assets/StreamingAssets/Cinderport/Music/Weft.ogg) | 1:19 | Koto and flute | 箏とフルート | 日本筝与长笛 |
| Bell Ruins | [Where the Bell Was](../Assets/StreamingAssets/Cinderport/Music/Vespers.ogg) | 1:25 | Oboe and horn | オーボエとホルン | 双簧管与圆号 |
| Ivy Maze | [The Hedge Turns Left](../Assets/StreamingAssets/Cinderport/Music/Wallflower.ogg) | 0:48 | Clarinet and marimba | クラリネットとマリンバ | 单簧管与马林巴 |
| Thorn Maze | [Seven Thorns](../Assets/StreamingAssets/Cinderport/Music/Caltrop.ogg) | 0:59 | Bassoon and violin | ファゴットとヴァイオリン | 大管与小提琴 |
| Lantern Bridge | [Lanterns on the Wind](../Assets/StreamingAssets/Cinderport/Music/PaperSky.ogg) | 1:04 | Violin and flute | ヴァイオリンとフルート | 小提琴与长笛 |
| Crystal Keep | [Light through the Keep](../Assets/StreamingAssets/Cinderport/Music/Facet.ogg) | 1:20 | Vibraphone and horn | ヴィブラフォンとホルン | 颤音琴与圆号 |
| Slime King's Hall | [The Crown Slips](../Assets/StreamingAssets/Cinderport/Music/Parasol.ogg) | 1:01 | Bassoon and piccolo | ファゴットとピッコロ | 大管与短笛 |
| Chapel Yard | [The Doves Return](../Assets/StreamingAssets/Cinderport/Music/Dovecote.ogg) | 0:58 | Flute and oboe | フルートとオーボエ | 长笛与双簧管 |
| Clock House | [Dust on the Pendulum](../Assets/StreamingAssets/Cinderport/Music/Clockwork.ogg) | 1:24 | Music box and clarinet | オルゴールとクラリネット | 八音盒与单簧管 |
| Sunken Grove | [Roots in Blue Water](../Assets/StreamingAssets/Cinderport/Music/Floodroot.ogg) | 1:22 | English horn and vibraphone | イングリッシュホルンとヴィブラフォン | 英国管与颤音琴 |
| Briar Hollow | [Inkberry Waltz](../Assets/StreamingAssets/Cinderport/Music/Wildfruit.ogg) | 0:53 | Violin and clarinet | ヴァイオリンとクラリネット | 小提琴与单簧管 |
| Briar Keep | [The Vines Let Go](../Assets/StreamingAssets/Cinderport/Music/Greenhouse.ogg) | 0:55 | English horn and violin | イングリッシュホルンとヴァイオリン | 英国管与小提琴 |
| Waystone Hall | [Find True North](../Assets/StreamingAssets/Cinderport/Music/CompassRose.ogg) | 1:00 | Glockenspiel and flute | グロッケンとフルート | 钟琴与长笛 |
| Ghost Court | [No One at Court](../Assets/StreamingAssets/Cinderport/Music/Lace.ogg) | 1:09 | Glass synth and English horn | ガラス風のシンセとイングリッシュホルン | 玻璃音色合成器与英国管 |
| Cinderport | [Lanterns on the Quay](../Assets/StreamingAssets/Cinderport/Music/Lamplight.ogg) | 0:59 | Returning theme | 既存曲 | 原有曲目 |
| West Kiln | [After the Hammer](../Assets/StreamingAssets/Cinderport/Music/Emberfall.ogg) | 1:10 | Horn and marimba | ホルンとマリンバ | 圆号与马林巴 |
| Tide Shrine | [Steps beneath the Water](../Assets/StreamingAssets/Cinderport/Music/Tidepool.ogg) | 1:04 | Glass synth and flute | ガラス風のシンセとフルート | 玻璃音色合成器与长笛 |
| Ashen Causeway | [Ash and Iron](../Assets/StreamingAssets/Cinderport/Music/Cinder.ogg) | 0:54 | Returning theme | 既存曲 | 原有曲目 |
| Saltwind Reach | [The Saltglass Road](../Assets/StreamingAssets/Cinderport/Music/Saltglass.ogg) | 0:57 | Returning theme | 既存曲 | 原有曲目 |
| Keelgrave | [Oars at Dawn](../Assets/StreamingAssets/Cinderport/Music/Oars.ogg) | 1:12 | Returning theme | 既存曲 | 原有曲目 |
| Drowned Captain | [A Boat without an Oar](../Assets/StreamingAssets/Cinderport/Music/OldOath.ogg) | 1:02 | English horn and horn | イングリッシュホルンとホルン | 英国管与圆号 |
| Starfall Vault | [Where Stars Fell](../Assets/StreamingAssets/Cinderport/Music/Starfall.ogg) | 1:09 | Returning theme | 既存曲 | 原有曲目 |
| Star Eater | [The Last Star in Orbit](../Assets/StreamingAssets/Cinderport/Music/Perihelion.ogg) | 1:05 | Vibraphone and oboe | ヴィブラフォンとオーボエ | 颤音琴与双簧管 |
| Thornheart | [Silverleaf](../Assets/StreamingAssets/Cinderport/Music/Silverleaf.ogg) | 1:18 | Returning theme | 既存曲 | 原有曲目 |
| Thorn Matron | [Under the Fallen Blossoms](../Assets/StreamingAssets/Cinderport/Music/Camellia.ogg) | 1:09 | Violin and oboe | ヴァイオリンとオーボエ | 小提琴与双簧管 |
| The Brass Mug | [A Seat by the Fire](../Assets/StreamingAssets/Cinderport/Music/Hearth.ogg) | 0:48 | Returning theme | 既存曲 | 原有曲目 |
| Chart Library | [Sparrows in the Margins](../Assets/StreamingAssets/Cinderport/Music/Marginalia.ogg) | 1:04 | Clarinet and music box | クラリネットとオルゴール | 单簧管与八音盒 |
| Star House | [A Window Left Open](../Assets/StreamingAssets/Cinderport/Music/Skyroom.ogg) | 1:20 | Music box and flute | オルゴールとフルート | 八音盒与长笛 |
| Glass Garden | [Dew on the Glass](../Assets/StreamingAssets/Cinderport/Music/Dewdrop.ogg) | 1:02 | Piccolo and vibraphone | ピッコロとヴィブラフォン | 短笛与颤音琴 |
| The Lost Archive | [Beneath the Erasures](../Assets/StreamingAssets/Cinderport/Music/Palimpsest.ogg) | 1:23 | Bassoon and glass synth | ファゴットとガラス風のシンセ | 大管与玻璃音色合成器 |
| Prism Mine | [A Seam of Copper](../Assets/StreamingAssets/Cinderport/Music/CutStone.ogg) | 1:02 | Dulcimer and bassoon | ダルシマーとファゴット | 扬琴与大管 |
| Driftglass Isle | [Paper Sails](../Assets/StreamingAssets/Cinderport/Music/Drifter.ogg) | 1:00 | Ocarina and nylon guitar | オカリナとガットギター | 陶笛与尼龙弦吉他 |
| Moonvault | [The Moon Below](../Assets/StreamingAssets/Cinderport/Music/Moonvault.ogg) | 1:07 | Returning theme | 既存曲 | 原有曲目 |
| Bronze Works | [All Hands to the Bellows](../Assets/StreamingAssets/Cinderport/Music/Foundry.ogg) | 1:13 | Marimba and horn | マリンバとホルン | 马林巴与圆号 |
| Glassworks | [Blue Flame, Clear Glass](../Assets/StreamingAssets/Cinderport/Music/Anneal.ogg) | 1:06 | Glass synth and nylon guitar | ガラス風のシンセとガットギター | 玻璃音色合成器与尼龙弦吉他 |
| Reedwater Coast | [Herons on the Sand](../Assets/StreamingAssets/Cinderport/Music/ReedBeds.ogg) | 1:05 | Pan flute and English horn | パンフルートとイングリッシュホルン | 排箫与英国管 |
| Copperpine Ridge | [High above the Sawmill](../Assets/StreamingAssets/Cinderport/Music/Ridgeline.ogg) | 1:06 | Horn and piccolo | ホルンとピッコロ | 圆号与短笛 |
| Hushwick | [Behind Closed Shutters](../Assets/StreamingAssets/Cinderport/Music/Curtains.ogg) | 0:57 | Oboe and clarinet | オーボエとクラリネット | 双簧管与单簧管 |
| The Drowned Choir | [The Choir Below](../Assets/StreamingAssets/Cinderport/Music/Unison.ogg) | 1:29 | English horn and cello | イングリッシュホルンとチェロ | 英国管与大提琴 |
| Cinder Aqueduct | [Water on Hot Stone](../Assets/StreamingAssets/Cinderport/Music/Spillway.ogg) | 1:02 | Koto and English horn | 箏とイングリッシュホルン | 日本筝与英国管 |
| Trail Camp | [Tea for Four](../Assets/StreamingAssets/Cinderport/Music/Bedroll.ogg) | 1:12 | Nylon guitar and clarinet | ガットギターとクラリネット | 尼龙弦吉他与单簧管 |
| The Sounding Sea | [Beyond the Buoys](../Assets/StreamingAssets/Cinderport/Music/Headway.ogg) | 1:03 | Violin and pan flute | ヴァイオリンとパンフルート | 小提琴与排箫 |
| The Fourth Place | [A Place Still Set](../Assets/StreamingAssets/Cinderport/Music/Supper.ogg) | 1:10 | Music box and cello | オルゴールとチェロ | 八音盒与大提琴 |
| The Bell at Low Tide | [One More on the Quay](../Assets/StreamingAssets/Cinderport/Music/RollCall.ogg) | 1:04 | Oboe and horn | オーボエとホルン | 双簧管与圆号 |
| Where the Lantern Fell | [The Unlit Path](../Assets/StreamingAssets/Cinderport/Music/NoReply.ogg) | 1:22 | Flute and English horn | フルートとイングリッシュホルン | 长笛与英国管 |
| Lowglass | [Five Lamps underground](../Assets/StreamingAssets/Cinderport/Music/BlueRoots.ogg) | 1:09 | Glass synth and ocarina | ガラス風のシンセとオカリナ | 玻璃音色合成器与陶笛 |
| Lantern Revel | [Two Bells Together](../Assets/StreamingAssets/Cinderport/Music/Sparklers.ogg) | 0:57 | Piccolo and violin | ピッコロとヴァイオリン | 短笛与小提琴 |
| Saltglass Cay | [Follow the Crab](../Assets/StreamingAssets/Cinderport/Music/Sanddollar.ogg) | 1:09 | Steelpan and clarinet | スティールパンとクラリネット | 钢鼓与单簧管 |
| The Riven Gull | [A Frayed Rope](../Assets/StreamingAssets/Cinderport/Music/Ravel.ogg) | 1:02 | Bassoon and oboe | ファゴットとオーボエ | 大管与双簧管 |
| Beacon Reef | [Three Golden Arcs](../Assets/StreamingAssets/Cinderport/Music/Signal.ogg) | 0:57 | Horn and flute | ホルンとフルート | 圆号与长笛 |
| Amber Shoals | [Tangerine Shallows](../Assets/StreamingAssets/Cinderport/Music/Sunfleck.ogg) | 1:09 | Marimba and pan flute | マリンバとパンフルート | 马林巴与排箫 |
| The Sunken Hold | [Down to the Keel](../Assets/StreamingAssets/Cinderport/Music/Ballast.ogg) | 1:15 | Cello and clarinet | チェロとクラリネット | 大提琴与单簧管 |
| Starlit Breakwater | [Constellations in the Surf](../Assets/StreamingAssets/Cinderport/Music/Starboard.ogg) | 1:15 | Electric piano and flute | エレクトリックピアノとフルート | 电钢琴与长笛 |
| Lantern Ford | [The Water Carries Footsteps](../Assets/StreamingAssets/Cinderport/Music/Ford.ogg) | 1:03 | Clarinet and English horn | クラリネットとイングリッシュホルン | 单簧管与英国管 |
| Echo Pines | [An Answer in the Pines](../Assets/StreamingAssets/Cinderport/Music/FarVoices.ogg) | 1:19 | Flute and violin | フルートとヴァイオリン | 长笛与小提琴 |
| The Keel Archive | [Names in the Timber](../Assets/StreamingAssets/Cinderport/Music/Shiplist.ogg) | 0:57 | Horn and clarinet | ホルンとクラリネット | 圆号与单簧管 |
| The Star Forge | [A Hammer Full of Stars](../Assets/StreamingAssets/Cinderport/Music/StarAnvil.ogg) | 1:13 | Vibraphone and flute | ヴィブラフォンとフルート | 颤音琴与长笛 |
| The Seed Vault | [Sleep until Spring](../Assets/StreamingAssets/Cinderport/Music/Germinate.ogg) | 0:53 | Ocarina and music box | オカリナとオルゴール | 陶笛与八音盒 |
| The Last Ferry | [The Empty Landing](../Assets/StreamingAssets/Cinderport/Music/Oathlight.ogg) | 1:27 | Cello and horn | チェロとホルン | 大提琴与圆号 |
| The Beginning | [Before the First Bell](../Assets/StreamingAssets/Cinderport/Music/FirstStep.ogg) | 1:10 | Nylon guitar and flute | ガットギターとフルート | 尼龙弦吉他与长笛 |
| Last Watch Atoll | [The Bell across the Water](../Assets/StreamingAssets/Cinderport/Music/NorthPool.ogg) | 1:07 | Horn and oboe | ホルンとオーボエ | 圆号与双簧管 |
