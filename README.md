# Pouch Reset Key (PouchResetKey) 1.0.0

Press PageDown during a quest or expedition to put the item pouch and the ammo pouch back to what they held when you set out. Extra items go to the item box, and used-up items are refilled from it.

## What it does

- One key puts the item pouch and the ammo pouch (ammo and coatings) back to what they held when you set out on the quest or expedition. It works much like applying your item loadout again, but without a menu and without a confirmation.
- Items that were not in the pouch at the start, and counts above the start count, go to the item box.
- Items you used up are taken back from the item box, up to the start count. If the box holds too few, or there is no free pouch slot, you get only what fits. Items the box has no room for stay in the pouch.
- It never touches the material pouch, supply items, or the items the game always keeps in the pouch (Normal Ammo 1, Close-range Coating, Whetstone, Capture Net, the mantles, the Palico gadgets and similar).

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
- It works only in expedition and quest stages. It does not work in the arenas, the towns, the gathering hubs, your room or the training area.

## Settings

| Setting | Default | Description |
|---|---|---|
| `Name` | `"PouchResetKey"` | Plugin name used by SharpPluginLoader. Do not change. |
| `Version` | `"1"` | SharpPluginLoader's config-format field, not the mod version. Do not change. |
| `Enabled` | `true` | `false` turns the mod off. |
| `Key` | `"PageDown"` | Key that puts the pouches back. `Ctrl` + this key remembers the current contents. Allowed: `PageDown`, `PageUp`, `Delete`, `Insert`, `Home`, `End`, `Pause`, `F1`-`F12`, `NumPad0`-`NumPad9`, `A`-`Z`, `0`-`9`. Any other name turns the mod off. Avoid keys used for typing (see "Known issues"). |
| `Refill` | `true` | Take used-up items back from the item box, up to the start count. |
| `SendExtras` | `true` | Send counts above the start count to the item box. With `false`, items that were in the pouch at the start keep their extra count. Items that were not there at the start always go to the box. |
| `Ammo` | `true` | Also put the ammo pouch (ammo and coatings) back. With `false`, only the item pouch is put back. |
| `SettleSeconds` | `2.0` | Seconds the stage and your hunter must stay the same before the starting contents are remembered or the key works. Values below `0.5` are raised to `0.5`. |
| `Chat` | `true` | `false` hides this mod's chat messages. The texts are the `Message...` settings below and can be written in any language. |
| `MessageDone` | `"[Pouch] Back to the starting contents: {stored} kinds to the box, {taken} kinds from the box."` | Message after a reset. `{stored}` and `{taken}` are replaced with numbers of item kinds. |
| `MessageShort` | `" {short} kinds could not be refilled (box short or no free pouch slot)."` | Added after `MessageDone` when some items could not be refilled. `{short}` is the number of kinds. |
| `MessageKept` | `" {kept} kinds did not fit in the box and stay in the pouch."` | Added after `MessageDone` when the box had no room for some items. `{kept}` is the number of kinds. |
| `MessageSame` | `"[Pouch] The pouch already holds the starting contents."` | Message when nothing had to change. |
| `MessageRemembered` | `"[Pouch] Remembered the current contents. The key now puts the pouch back to these."` | Message after `Ctrl` + key. |
| `MessageNoSnapshot` | `"[Pouch] The starting contents are not remembered yet. Wait a moment and press again."` | Message when the key is pressed before the starting contents are remembered. |
| `MessageNotHere` | `"[Pouch] Does not work here (only in quest and expedition areas)."` | Message when the key is pressed outside `FieldStages`. |
| `FieldStages` | `[101, 102, 103, 104, 105, 106, 107, 108, 109, 203, 403, 405, 406, 409, 411, 412, 413, 415, 416, 417]` | Stage numbers (from HunterPie's stage list) where the mod works: 101-105 the five regions, 106-107 the Great Ravine, 108 Hoarfrost Reach, 109 the Guiding Lands, 203 and 411 the siege areas, 403 Ley Line Corridor, 405 the Confluence, 406 the special Ancient Forest, 409 El Dorado, 412-413 Origin Isle, 415-416 Secluded Valley, 417 Castle Schrade. |
| `WriteLog` | `false` | `true` writes what the mod does to its own log file in `nativePC\plugins\CSharp\PouchResetKey\logs\`. A new file is made at every game start, and old files are not deleted. |

## Multiplayer

- The mod works in multiplayer. It lets you refill your pouch from the item box even in the middle of a fight, which is an advantage the normal game does not give.
- It changes only your own item pouch, ammo pouch and item box. It does not read or change other players' data and sends nothing over the network. There is no setting that limits it to solo play.

## Known issues

- **It changes your save data.** The mod rewrites the item pouch, the ammo pouch and the item box, and the game saves them the next time it saves. Removing the mod does not put moved items back. Back up your save data before using it.
- The key also works while the chat input, a menu or an overlay (Steam, Discord, SharpPluginLoader's menu and similar) is open. For example, pressing `PageDown` to scroll a page in the Steam overlay also resets the pouch. If your game key settings use `PageDown` for something, that action resets the pouch too. In that case set `Key` to another key, and avoid keys used for typing (`Delete`, `Home`, `End`, letters, digits and the `NumPad` keys).
- Do not press the key while the item box, the item pouch screen, the item loadouts or the start menu is open. Such a screen may still show the old contents.

## Works well with

- **Pickup All (PickupAll)**, the author's mod that picks up gathering points and items on the ground automatically. When the pouch is full and it cannot pick something up, Pickup All asks this mod to put the pouch back, but only when a reset would make room. Once there is room, the item it could not pick up is picked up automatically as well. With both installed, they work together with the default settings.
  - The reset is the same as pressing the key. With `Ammo` on (the default), the ammo pouch is put back too, so ammo and coatings you crafted or picked up in the field beyond the start count go to the item box. To avoid this, set `Ammo` to `false`.
  - With Pickup All's default settings, automatic resets happen at most once every 10 seconds and 30 times per stage. They can also happen during an attack or while your weapon is drawn. To stop them, set Pickup All's `AutoPouchReset` to `false`.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\PouchResetKey`.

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
- 素材ポーチ、支給品、ポーチから外せない品（通常弾 Lv1、接撃ビン、砥石、捕獲用ネット、装衣、オトモ道具など）には触りません。

### 使い方

- `PageDown`：ポーチを出発時の中身に戻します。結果はチャットに表示します（自分にだけ見えます）。
- `Ctrl` + `PageDown`：今の中身を戻し先として覚え直します。クエスト中にキャンプのボックスやアイテムマイセットでポーチを変えたときは、覚え直さないと、`PageDown` で出発時の中身に戻ります。覚え直した中身は、次の出発まで使います。
- 出発時の中身は、拠点や自室などからフィールドへ移るロード中に自動で記録します。
- 動くのは探索とクエストのステージだけです。闘技場、拠点、集会エリア、自室、トレーニングエリアでは動きません。

### 主な設定

- `Key`（初期値 `PageDown`）：戻すキーで、`Ctrl` + このキーで覚え直します。使えるキー名は上の英語の Settings の表にあります。ほかの名前を書くと MOD がオフになります。
- `Refill`（初期値 `true`）：`false` にすると、減った品をボックスから補充しなくなります。
- `SendExtras`（初期値 `true`）：`false` にすると、出発時にあった品は増えた分もポーチに残します（出発時になかった品は常にボックスへ送ります）。
- `Ammo`（初期値 `true`）：`false` にすると、弾・ビンのポーチは戻さず、アイテムポーチだけを戻します。
- `Chat`（初期値 `true`）：`false` にすると、この MOD のチャット表示を出しません。文は初期状態では英語で、`MessageDone` などを書き換えれば日本語にできます。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- マルチプレイでも動きます。戦闘中でもボックスから補充できるので、通常のゲームより有利になります。
- 触るのは自分のポーチとボックスだけで、ほかのプレイヤーのデータは読み書きせず、通信で何も送りません。ソロのときだけ動かす設定はありません。

### 注意点

- ポーチとアイテムボックスの中身を書き換え、次のセーブでセーブデータに残ります。MOD を外しても、移した品は元に戻りません。
- チャット入力中、メニュー表示中、オーバーレイ（Steam、Discord、SharpPluginLoader のメニューなど）表示中もキーが効きます。Steam オーバーレイでページ送りに `PageDown` を押しても、ポーチが戻ります。ゲームのキー設定で `PageDown` を何かの操作に使っていると、その操作でもポーチが戻ります。その場合は `Key` を別のキーに変えてください。変えるときは、`Delete`、`Home`、`End`、英数字、`NumPad` キーなど、文字入力に使うキーは避けてください。
- アイテムボックス、ポーチ画面、アイテムマイセット、スタートメニューを開いたまま押さないでください。画面に古い中身が出たままのことがあります。

### おすすめの組み合わせ

- PickupAll（採取ポイントや落とし物を自動で拾う MOD）：ポーチがいっぱいで拾えないとき、戻せば空きができる場合だけ、PickupAll がこの MOD に頼んでポーチを戻します。空きができれば、拾えなかった品もそのまま自動で拾えます。両方入れれば、初期設定のまま連携します。
  - 戻し方はキーを押したときと同じです。`Ammo` が `true`（初期値）のときは弾・ビンのポーチも戻るので、現地で調合したり拾ったりした弾やビンのうち、出発時より多い分はボックスへ送られます。避けたいときは `Ammo` を `false` にしてください。
  - 自動で戻すのは、PickupAll の初期設定で 10 秒に 1 回まで、1 ステージ 30 回までです。攻撃中や抜刀中にも戻ることがあります。やめたいときは、PickupAll の `AutoPouchReset` を `false` にします。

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

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\PouchResetKey` フォルダを削除します。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/PouchResetKey
