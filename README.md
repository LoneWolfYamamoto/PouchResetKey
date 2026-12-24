# Pouch Reset Key (PouchResetKey) 1.3.2

Press PageDown during a quest or expedition to put the item pouch and the ammo pouch back to what they held when you set out. Extra items go to the item box, and used-up items are refilled from it.

## What it does

- One key puts the item pouch and the ammo pouch (ammo and coatings) back to what they held when you set out on the quest or expedition. It works much like applying your item loadout again, but without a menu and without a confirmation.
- Items that were not in the pouch at the start, and counts above the start count, go to the item box.
- Items you used up are taken back from the item box, up to the start count. If the box holds too few, or there is no free pouch slot, you get only what fits. Items the box has no room for stay in the pouch.
- The key never touches the material pouch, supply items, or the items the game always keeps in the pouch (Normal Ammo 1, Close-range Coating, Whetstone, Capture Net, the mantles, the Palico gadgets and similar).
- When the material pouch has 6 free slots or fewer (`SendMaterialsAtFreeSlots`), or a material is near its carry limit (from 80 of 99), all the materials in it that may go are sent to the material section of the item box. This works without Pickup All. With **Pickup All (PickupAll)** 1.1.0 or later, they are also sent when a material cannot be picked up because the material pouch has no free slot or that material is at its carry limit. When Pickup All asks, they are sent in arena quests that use your own equipment too. The game does this itself at the end of a quest or expedition; this only does it earlier. See "Works well with".
- Optional (`AutoRestore`, off by default): the same reset runs by itself when you are back in town from a quest, an expedition or the Guiding Lands. If it cannot be done safely, a chat line says why.
- Optional (`MakeRoomForPickups`, off by default): before the item pouch is full, items you picked up by hand go to the item box, so the next pickup has room. What you set out with, crafted or took from the box stays. Nothing is refilled.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\PouchResetKey\PouchResetKey.dll` exists.
3. The config file `nativePC\plugins\CSharp\PouchResetKey\PouchResetKey.json` is created on the first start. Edit it while the game is closed.

## Usage

- `PageDown`: puts the pouches back to the starting contents. A chat message shows the result (only you see it).
- `Ctrl` + `PageDown`: remembers the current contents as the ones to go back to. If you change the pouch during a quest at the camp's item box or with an item loadout, `PageDown` still goes back to the departure contents unless you press this first. The remembered contents are used until you next set out.
- The starting contents are remembered automatically during the loading screen when you go from a town, your room or similar into a field stage.
- It works only in expedition and quest stages and in arena quests that use your own equipment (`ArenaKeyStages`, `ArenaKeyBlockedQuests`). In the arena only the key works, not `Ctrl` + key, and only once the quest has started (about 3 seconds after the arena has loaded). It does not work in quests with fixed equipment such as arena quests and challenge quests, the towns, the gathering hubs, your room or the training area.
- In quests that hand out a fixed pouch, and while the game is saving, the key does nothing (`MessageNotNow`).
- `F5` opens the settings menu: switch the mod, the reset in town and the room for pickups on or off during play. While the mod is off, sending materials to the item box stops too, and turning it back on forgets the remembered starting contents: press `Ctrl` + `PageDown` or wait for your next departure.
- The reset in town does nothing after quests with fixed equipment (`ArenaKeyBlockedQuests`) or a fixed pouch. If you turn it on during an outing, it starts with the next one. If you open a menu in town first, it waits until you close it.

## Settings

| Setting | Default | Description |
|---|---|---|
| `Name` | `"PouchResetKey"` | Plugin name used by SharpPluginLoader. Do not change. |
| `Version` | `"1"` | SharpPluginLoader's config-format field, not the mod version. Do not change. |
| `Enabled` | `true` | `false` turns the mod off. |
| `Key` | `"PageDown"` | Key that puts the pouches back. `Ctrl` + this key remembers the current contents. Allowed: `PageDown`, `PageUp`, `Delete`, `Insert`, `Home`, `End`, `Pause`, `F1`-`F12`, `NumPad0`-`NumPad9`, `A`-`Z`, `0`-`9`. Any other name turns off the key and the automatic reset for Pickup All (sending materials still works). Avoid keys used for typing (see "Known issues"). |
| `Refill` | `true` | Take used-up items back from the item box, up to the start count. |
| `SendExtras` | `true` | Send counts above the start count to the item box. With `false`, items that were in the pouch at the start keep their extra count. Items that were not there at the start always go to the box. |
| `Ammo` | `true` | Also put the ammo pouch (ammo and coatings) back. With `false`, only the item pouch is put back. |
| `SettleSeconds` | `2.0` | Seconds the stage and your hunter must stay the same before the starting contents are remembered or the key works. Values below `0.5` are raised to `0.5`. |
| `Chat` | `true` | `false` hides the chat messages after a key press or Pickup All's reset. The other lines have settings of their own: `SendMaterialsChat`, `AutoRestoreChat` and `MakeRoomChat`. The texts are the `Message...` settings below and can be written in any language. |
| `MessageDone` | `"[Pouch] Back to the starting contents: {stored} kinds to the box, {taken} kinds from the box."` | Message after a reset. `{stored}` and `{taken}` are replaced with numbers of item kinds. |
| `MessageShort` | `" {short} kinds could not be refilled (box short or no free pouch slot)."` | Added after `MessageDone` when some items could not be refilled. `{short}` is the number of kinds. |
| `MessageKept` | `" {kept} kinds did not fit in the box and stay in the pouch."` | Added after `MessageDone` when the box had no room for some items. `{kept}` is the number of kinds. |
| `MessageSame` | `"[Pouch] The pouch already holds the starting contents."` | Message when nothing had to change. |
| `MessageRemembered` | `"[Pouch] Remembered the current contents. The key now puts the pouch back to these."` | Message after `Ctrl` + key. |
| `MessageNoSnapshot` | `"[Pouch] The starting contents are not remembered yet. Wait a moment and press again."` | Message when the key is pressed before the starting contents are remembered. |
| `MessageNotHere` | `"[Pouch] Does not work here (only in quest and expedition areas)."` | Message when the key is pressed outside `FieldStages` and `ArenaKeyStages`. |
| `MessageNotNow` | `"[Pouch] Does not work now ({why})."` | Message when the key is pressed in a quest that hands out a fixed pouch, or in an arena quest that is in `ArenaKeyBlockedQuests`. `{why}` is a short reason in English. |
| `FieldStages` | `[101, 102, 103, 104, 105, 106, 107, 108, 109, 203, 403, 405, 406, 409, 411, 412, 413, 415, 416, 417]` | Stage numbers (from HunterPie's stage list) where the mod works: 101-105 the five regions, 106-107 the Great Ravine, 108 Hoarfrost Reach, 109 the Guiding Lands, 203 and 411 the siege areas, 403 Ley Line Corridor, 405 the Confluence, 406 the special Ancient Forest, 409 El Dorado, 412-413 Origin Isle, 415-416 Secluded Valley, 417 Castle Schrade. |
| `ArenaKeyStages` | `[201, 202]` | Arena stage numbers where the key also works, in every quest that is not in `ArenaKeyBlockedQuests`. When PickupAll asks, materials are sent there too, with the same quest check. Stages that are also in `FieldStages` count as field stages. `[]` turns the key off in the arenas. |
| `ArenaKeyBlockedQuests` | `["3000-3999", "63000-63999"]` | Quests in which the key never works in `ArenaKeyStages`, as quest numbers (`"3001"`) or ranges (`"3000-3999"`). The default holds the quests with fixed equipment: arena quests (3000 to 3999) and challenge quests and other fixed-equipment event quests (63000 to 63999). Their pouch may be handed out in town before departure, so keep them in the list. If an entry cannot be read, the key and the materials do nothing in the arenas. |
| `SendMaterials` | `true` | Send all the materials in the material pouch that may go to the item box, with the game's own item function: when the material pouch is nearly full (`SendMaterialsAtFreeSlots`), and when Pickup All 1.1.0 or later asks (one of its pickups was refused because the material pouch has no free slot or the material is at its carry limit). Items appraised at the end of the quest, supply items, items the game keeps in the pouch and the items in `MaterialKeepIds` stay. Only in `FieldStages` (in `ArenaKeyStages` too when PickupAll asks, for a quest not in `ArenaKeyBlockedQuests`); not once the results of a quest have begun or the quest has failed, was abandoned or was left (until you next set out; for staying in the same area see "Multiplayer"), not in quests that hand out a fixed pouch, and not while the game is saving. `false`: the material pouch is never touched. |
| `SendMaterialsAtFreeSlots` | `6` | Send the materials as soon as the material pouch (24 slots) has this many free slots or fewer, or a material that may go is near its carry limit (from 80 of 99), without Pickup All asking (0 to 24). Checked every 0.25 s. It waits while a menu locks the input, while the game's window to give up or replace an item is open or about to open, and for 2 s after a pickup by the game (by hand). When nothing could go, it waits 60 s unless another kind comes into the pouch. `0`: only when Pickup All asks. |
| `SendMaterialsLogOnly` | `false` | `true` only works out what would be sent and writes it to the log (with `WriteLog` on); nothing in the game changes. |
| `MaterialKeepIds` | `[494]` | Item numbers (the game's internal item ids) that always stay in the material pouch. 494 (Bazelgeuse Talon) is the only material used for crafting in the field. |
| `SendMaterialsChat` | `true` | One chat line after materials were sent (by this mod itself or when Pickup All asks), unless Pickup All asks quietly. |
| `MessageMaterials` | `"[Pouch] Materials to the box: {kinds} kinds."` | Message after materials were sent. `{kinds}` is the number of item kinds. |
| `AutoRestore` | `false` | Put the pouches back by itself when you come home to a town, as the key does (`Refill`, `SendExtras` and `Ammo` apply). |
| `AutoRestoreLogOnly` | `false` | `true` only works out what the reset in town would do and writes it to the log (with `WriteLog` on); nothing changes. |
| `AutoRestoreFrom` | `[101, 102, 103, 104, 105, 106, 107, 108, 109, 201, 202, 203, 403, 405, 406, 409, 412, 413, 415, 416, 417]` | Stage numbers to come home from. |
| `AutoRestoreAfterExpeditions` | `true` | `false`: only after quests, not after expeditions or the Guiding Lands. |
| `TownStages` | `[301, 302, 303, 305, 306]` | Stage numbers taken as home: Astera, its Gathering Hub, the Research Base, Seliana, its Gathering Hub. |
| `AutoRestoreDelaySeconds` | `1.0` | Seconds to wait once the town is ready (0 to 30). |
| `AutoRestoreChat` | `"Changes"` | Chat after the reset in town: `"Changes"` when something moved or it was not done, `"Short"` only for problems, `"Off"` never. |
| `MessageAuto` | `"[Pouch] Back home, pouch put back: {stored} kinds to the box, {taken} kinds from the box."` | Message after the reset in town. |
| `MessageAutoNotDone` | `"[Pouch] Back home, the pouch was NOT put back ({why}). Apply an item loadout if you need to."` | Message when it was not done. `{why}` is a short reason in English. |
| `MessageAutoNotDoneOut` | `"[Pouch] The pouch was NOT put back after the last outing ({why}); this outing starts from it. After applying an item loadout, press Ctrl+{key} to remember it."` | The same when you are already out again; `{key}` is the `Key` setting. |
| `MakeRoomForPickups` | `false` | Send items you picked up in this outing to the item box before the item pouch is full. Only in `FieldStages`, with the same waits as `SendMaterials`. |
| `MakeRoomAtFreeSlots` | `3` | Send picked-up kinds that were not in the starting contents at this many free item slots or fewer (0 to 24). A kind near its carry limit goes too, down to the start count. |
| `MakeRoomChat` | `true` | One chat line when something was sent. |
| `MessageMadeRoom` | `"[Pouch] Room for more: {kinds} kinds of picked-up items to the box."` | That line. |
| `WriteLog` | `false` | `true` writes what the mod does to its own log file in `nativePC\plugins\CSharp\PouchResetKey\logs\`. A new file is made at every game start, and old files are not deleted. |

## Settings menu (F5)

- Press `F5` in the game to open the settings menu. It is built into this mod, so there is nothing else to download.
- The menu lists all SharpPluginLoader mods you have installed. Most mods by LoneWolfYamamoto can be switched on and off and set up there while you play.
- With several of these mods installed, there is still only one menu.
- The menu starts in English and can be switched to Japanese. The language also applies to the settings screens of the mods. Its key (`MenuKey`), its language and the values you change are kept in `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json`. Mods with a settings screen of their own keep their settings in their own json file.
- A value you changed in the menu is used again at the next start, even if you edit the mod's config file. To change it, use the menu again, or delete `ModMenuSettings.json` while the game is closed.

## Multiplayer

- The mod works in multiplayer. It lets you refill your pouch from the item box even in the middle of a fight, which is an advantage the normal game does not give.
- It changes only your own item pouch, ammo pouch, material pouch and item box. It does not read or change other players' data and sends nothing over the network. Everything works the same alone and in multiplayer, including sending materials when the material pouch is nearly full.
- After the quest goal is reached, `SendMaterials` and `MakeRoomForPickups` go on until the countdown is over. When the quest fails, they stop at once. The key still works then. If you stay in the same area after a completed quest, they start again about 2 seconds after the area has loaded.

## Known issues

- **It changes your save data.** The mod rewrites the item pouch, the ammo pouch and the item box (and, through the game's own function, the material pouch), and the game saves them the next time it saves. Removing the mod does not put moved items back. Back up your save data before using it.
- If you abandon a quest after materials or items were sent to the box, the box goes back to how it was when you set out, so what was sent during that quest is lost.
- The key also works while the chat input, a menu or an overlay (Steam, Discord, SharpPluginLoader's menu and similar) is open. For example, pressing `PageDown` to scroll a page in the Steam overlay also resets the pouch. If your game key settings use `PageDown` for something, that action resets the pouch too. In that case set `Key` to another key, and avoid keys used for typing (`Delete`, `Home`, `End`, letters, digits and the `NumPad` keys).
- Do not press the key while the item box, the item pouch screen, the item loadouts or the start menu is open. Such a screen may still show the old contents.
- `MakeRoomForPickups` never touches what you set out with. If your loadout fills every slot, or an item is already at its carry limit when you set out (such as Honey 10 of 10), the game still refuses the pickup or opens its own window.

## Works well with

- **Pickup All (PickupAll)**, the author's mod that picks up gathering points and items on the ground automatically. When the pouch is full and it cannot pick something up, Pickup All asks this mod to make room, and the item is then picked up automatically as well.
  - When the item pouch is full, the pouch is put back to its starting contents, but only when a reset would make room.
  - When a material cannot be picked up because the material pouch has no free slot or that material is at its carry limit, all the materials in the material pouch that may go are sent to the item box as well (`SendMaterials`). Items appraised at the end of the quest, supply items, items the game always keeps in the pouch and the items in `MaterialKeepIds` stay in the pouch. With both installed, they work together with the default settings.
  - The reset is the same as pressing the key. With `Ammo` on (the default), the ammo pouch is put back too, so ammo and coatings you crafted or picked up in the field beyond the start count go to the item box. To avoid this, set `Ammo` to `false`.
  - With Pickup All's default settings, automatic resets happen at most once every 10 seconds and 30 times per stage. They can also happen during an attack or while your weapon is drawn. To stop them, set Pickup All's `AutoPouchReset` to `false`. To stop sending materials altogether, set `SendMaterials` here to `false`; Pickup All's `AutoSendMaterials` set to `false` stops only the requests from Pickup All.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\PouchResetKey`. When you have removed all mods by LoneWolfYamamoto, you can delete the folder `ModMenuSettings` too.

## Disclaimer

- This is an unofficial mod. It is not affiliated with Capcom or Nexus Mods. Monster Hunter is a trademark of Capcom Co., Ltd.
- The mod reads and writes values in the game's memory while the game runs. Back up your save data and use it at your own risk.
- The software is provided "as is", without warranty of any kind (see `LICENSE`). The author is not responsible for any damage resulting from its use.

## Credits

- SharpPluginLoader by Fexty (MIT License): https://github.com/Fexty12573/SharpPluginLoader
- HunterPie (https://github.com/HunterPie/HunterPie): the list of stage numbers.
- AutoItemRestore (Nexus Mods 8825, https://www.nexusmods.com/monsterhunterworld/mods/8825): used to check the item box layout. No code or data of it is included.

## Building from source

1. Install the .NET 8 SDK.
2. Copy `SharpPluginLoader.Core.dll` from `<game>\nativePC\plugins\CSharp\Loader\` into a folder named `ref` next to `PouchResetKey.csproj` (or pass the folder with `-p:SplRefDir=<folder>/`).
3. Run `dotnet build -c Release`. The plugin is written to `bin\Release\net8.0\PouchResetKey.dll`.

## License

MIT License, Copyright (c) 2026 LoneWolfYamamoto. See `LICENSE` (`LICENSE.txt` in the zip).

Source: https://github.com/LoneWolfYamamoto/PouchResetKey

## 日本語

**キー 1 つでポーチを出発時の中身に戻す**

クエストや探索中に PageDown を押すと、アイテムポーチと弾・ビンのポーチを出発時の中身に戻します。増えた分はアイテムボックスへ送り、使った分はボックスから補充します。

### 概要

- キー 1 つで、アイテムポーチと弾・ビンのポーチを出発時の中身に戻します。メニューや確認なしでアイテムマイセットを使い直すような動きです。
- 出発時になかった品と、出発時より増えた分はアイテムボックスへ送ります。
- 使って減った品は、出発時の数までボックスから補充します。ボックスの在庫やポーチの空きが足りない分は補充できず、ボックスに入りきらない品はポーチに残します。
- キーで戻すときは、素材ポーチ、支給品、ポーチから外せない品（通常弾 Lv1、接撃ビン、砥石、捕獲用ネット、装衣、オトモ道具など）には触りません。
- 素材ポーチの空き枠が 6 つ以下になるか、素材が所持数の上限に近づくと（99 個までの素材なら 80 個から）、素材ポーチの送れる素材をまとめてアイテムボックスへ送ります。PickupAll がなくても動きます。PickupAll（1.1.0 以降）と一緒に使うと、素材ポーチに空き枠がないときや、拾う素材が所持数の上限で拾えないときにも送ります。PickupAll に頼まれたときは、闘技場のクエスト（自分の装備で行くもの）でも送ります。クエストや探索の終わりにゲームがすることを、先にするだけです。
- 拠点に戻ったときの自動の戻し（`AutoRestore`、初期状態はオフ）：クエスト、探索、導きの地から拠点に戻ると、キーと同じように自動でポーチを戻します。安全に戻せないときは戻さず、理由をチャットに出します。
- 手で拾う物の空きを作る（`MakeRoomForPickups`、初期状態はオフ）：アイテムポーチがいっぱいになる前に、拾ったアイテムをアイテムボックスへ送り、次に拾う分の空きを作ります。持って出た物、調合した物、ボックスから出した物は残ります。補充はしません。

### 使い方

- `PageDown`：ポーチを出発時の中身に戻します。結果はチャットに表示します（自分にだけ見えます）。
- `Ctrl` + `PageDown`：今の中身を戻し先として覚え直します。クエスト中にキャンプのボックスやアイテムマイセットでポーチを変えたときは、覚え直さないと、`PageDown` で出発時の中身に戻ります。覚え直した中身は、次の出発まで使います。
- 出発時の中身は、拠点や自室などからフィールドへ移るロード中に自動で記録します。
- 動くのは探索とクエストのステージと、闘技場のクエスト（自分の装備で行くもの）だけです。闘技場では `PageDown` だけが効き、`Ctrl` + `PageDown` は効きません。闘技大会やチャレンジクエストなど装備の決まったクエスト（`ArenaKeyBlockedQuests`）、拠点、集会エリア、自室、トレーニングエリアでは動きません。決まったポーチを渡すクエストでも、キーは効きません。
- `F5` の設定メニュー：MOD のオン/オフ、拠点での自動の戻し、手で拾う物の空き作りを、ゲームの途中で切り替えられます。MOD がオフの間は、素材をアイテムボックスへ送る働きも止まります。オンに戻すと、覚えていた出発時の中身は消えます。`Ctrl` + `PageDown` で覚え直すか、次の出発を待ちます。
- 拠点での自動の戻しは、装備やポーチの決まったクエストのあとは働きません。出かけている途中でオンにしたときは、次の外出から働きます。拠点で先にメニューを開いたときは、閉じるまで待ちます。

### 主な設定

- `Key`（初期値 `PageDown`）：戻すキーで、`Ctrl` + このキーで覚え直します。使えるキー名は上の英語の Settings の表にあります。ほかの名前を書くと、キーと、PickupAll に頼まれて戻す働きが止まります（素材を送る働きと、拠点での自動の戻しは動きます）。
- `AutoRestore`、`MakeRoomForPickups`（初期値はどちらも `false`）：拠点での自動の戻しと、手で拾う物の空き作りです。`F5` のメニューでも切り替えられます。
- `Refill`（初期値 `true`）：`false` にすると、減った品をボックスから補充しなくなります。
- `SendExtras`（初期値 `true`）：`false` にすると、出発時にあった品は増えた分もポーチに残します（出発時になかった品は常にボックスへ送ります）。
- `Ammo`（初期値 `true`）：`false` にすると、弾・ビンのポーチは戻さず、アイテムポーチだけを戻します。
- `Chat`（初期値 `true`）：`false` にすると、キーで戻したときのチャット表示を出しません。ほかの表示は、素材を送ったときが `SendMaterialsChat`、拠点での自動の戻しが `AutoRestoreChat`、空き作りが `MakeRoomChat` で決めます。文は初期状態では英語で、`MessageDone` などを書き換えれば日本語にできます。
- `SendMaterials`、`SendMaterialsAtFreeSlots`（初期値 `true`、`6`）：素材ポーチ（24 枠）の空き枠が `SendMaterialsAtFreeSlots` 以下になったときと、PickupAll（1.1.0 以降）に頼まれたときに、素材ポーチの素材をアイテムボックスへ送ります。`SendMaterialsAtFreeSlots` は 0〜24 で決め、`0` にすると PickupAll に頼まれたときだけ送ります。メニューを開いている間、アイテムの入れ替え画面が出ている間、手で拾った直後は待ってから送ります。クエストの結果が始まったあとや、失敗・リタイア・帰還のあと（次の出発まで。同じ場所の探索に残ったときは「マルチプレイ」の節）と、決まったポーチを渡すクエストでは送りません。`SendMaterials` を `false` にすると、素材ポーチには触りません。
- `MaterialKeepIds`（初期値 `[494]`）：素材ポーチに残すアイテムの番号です。初期値の 494 は、現地での調合に使う唯一の素材です。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- マルチプレイでも動きます。戦闘中でもボックスから補充できるので、通常のゲームより有利になります。
- 触るのは自分のポーチとボックスだけで、ほかのプレイヤーのデータは読み書きせず、通信で何も送りません。素材ポーチの空き枠が少なくなったときに素材を送る働きも含めて、ソロでもマルチプレイでも同じように動きます。
- クエストの目標を達成したあとも、`SendMaterials` と `MakeRoomForPickups` は、カウントダウンが終わるまで送ります。クエストに失敗したときは、すぐに止まります。キーはそのあとも効きます。達成したあと同じ場所の探索に残ったときは、読み込みが終わって約 2 秒で、また送り始めます。

### 注意点

- ポーチとアイテムボックスの中身を書き換え、次のセーブでセーブデータに残ります。MOD を外しても、移した品は元に戻りません。
- 素材やアイテムをボックスへ送ったあとにクエストをリタイアすると、ボックスは出発時に戻るため、そのクエストで送った物はなくなります。
- チャット入力中、メニュー表示中、オーバーレイ（Steam、Discord、SharpPluginLoader のメニューなど）表示中もキーが効きます。Steam オーバーレイでページ送りに `PageDown` を押しても、ポーチが戻ります。ゲームのキー設定で `PageDown` を何かの操作に使っていると、その操作でもポーチが戻ります。その場合は `Key` を別のキーに変えてください。変えるときは、`Delete`、`Home`、`End`、英数字、`NumPad` キーなど、文字入力に使うキーは避けてください。
- アイテムボックス、ポーチ画面、アイテムマイセット、スタートメニューを開いたまま押さないでください。画面に古い中身が出たままのことがあります。
- `MakeRoomForPickups` は、持って出た物には触りません。出発時に空き枠がないときや、出発時から上限まで持っている物（ハチミツ 10 個など）は、これまでどおり拾えないか、入れ替えの画面が出ます。

### おすすめの組み合わせ

- ShinyDropsGalore（モンスターの光る落とし物を一度にたくさん落とす MOD）：PickupAll と 3 つ一緒に使うと、落ちた山を PickupAll が拾い、素材が所持数の上限になるとこの MOD がアイテムボックスへ送るので、そのまま拾い続けます。
- PickupAll（採取ポイントや落とし物を自動で拾う MOD）：ポーチがいっぱいで拾えないとき、PickupAll がこの MOD に頼み、空きを作ってから拾います。両方入れれば、初期設定のまま連携します。
  - アイテムポーチがいっぱいのときは、戻せば空きができる場合だけ、ポーチを出発時の中身に戻します。
  - 素材ポーチに空き枠がないときや、拾う素材が所持数の上限のときも、素材ポーチの送れる素材をまとめてアイテムボックスへ送ります。クエストの終わりに鑑定するアイテム、支給品、ポーチから外せない品、`MaterialKeepIds` のアイテムは送りません。
  - 戻し方はキーを押したときと同じです。`Ammo` が `true`（初期値）のときは弾・ビンのポーチも戻るので、現地で調合したり拾ったりした弾やビンのうち、出発時より多い分はボックスへ送られます。避けたいときは `Ammo` を `false` にしてください。
  - 自動で戻すのは、PickupAll の初期設定で 10 秒に 1 回まで、1 ステージ 30 回までです。攻撃中や抜刀中にも戻ることがあります。やめたいときは、PickupAll の `AutoPouchReset` を `false` にします。素材を送るのを全部やめたいときは、この MOD の `SendMaterials` を `false` にします。PickupAll の `AutoSendMaterials` を `false` にすると、PickupAll から頼む分だけが止まります。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader
- HunterPie（https://github.com/HunterPie/HunterPie）：ステージ番号の一覧
- AutoItemRestore（Nexus Mods 8825）：アイテムボックスの並びの確認に使いました。コードやデータは含んでいません。

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\PouchResetKey\PouchResetKey.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\PouchResetKey\PouchResetKey.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 設定メニュー（F5）

- ゲーム中に `F5` を押すと、設定メニューが開きます。この MOD に入っているので、ほかに導入するものはありません。
- メニューには、導入している SharpPluginLoader の MOD がすべて並びます。LoneWolfYamamoto の MOD は、ほとんどがゲーム中にオン/オフと設定を変えられます。
- この作者の MOD を複数入れていても、メニューは 1 つだけです。
- 初めは英語で、画面の上で日本語に切り替えられます。各 MOD の設定画面も同じ言語になります。メニューのキー（`MenuKey`）、言語、変えた値は `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json` に残ります。自分の設定画面を持つ MOD の設定は、その MOD の json に残ります。
- メニューで変えた値は、MOD の設定ファイルを書き換えても、次の起動でまた使われます。変えるときはメニューで変え直すか、ゲームを閉じて `ModMenuSettings.json` を削除してください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\PouchResetKey` フォルダを削除します。
- この作者の MOD をすべて削除したら、`ModMenuSettings` フォルダも削除できます。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/PouchResetKey
