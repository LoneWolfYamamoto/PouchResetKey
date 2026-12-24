// Pouch Reset Key (PouchResetKey) 1.3.2
// SharpPluginLoader 2.0.0 plugin for Monster Hunter: World Iceborne 15.23 (build 421810).
//
// One key (PageDown by default) puts the item pouch and the ammo pouch back to what they held when the hunter went
// out to the field (quest or expedition), like applying the item loadout again, with no menu and no confirmation:
//   - Items that were not there at the start, and (SendExtras) counts above the start count, go to the item box.
//   - Items that were used up are taken back from the item box (Refill, on by default), up to the start count.
//   - The material pouch is not touched by the key (only "materials to the box" below sends materials to the box).
//   - Supply items, and the items the game always keeps in the pouch (Normal Ammo 1, Close-range Coating, the tools,
//     mantles, boosters and Palico gadgets), are left as they are.
//   - The box section follows from the pouch, as the game itself sorts them: items of the item pouch go to (and come
//     from) the item section of the item box, ammo and coatings of the ammo pouch the ammo section.
// Counts are per item id over the whole pouch, so an item that moved to another slot is not moved again.
// Ctrl + the key remembers the pouch as it is now instead, as the contents to go back to.
// The key, Ctrl + the key and the Pickup All reset entry points do nothing while the game is writing the save data, and
// in a quest that hands out a fixed pouch (the game keeps a copy of the own pouches and gives it back at the end of the
// quest): the quests 50910, 66851 and 66852 (SharpPluginLoader's current quest or the quest entered in this outing),
// while the byte at cUserData +0x2691A0 is non-zero (the game holds that copy; a byte that cannot be read counts as
// set), and for the rest of an outing in which that byte was seen non-zero. A reset there would store handed-out items
// in the box (doubled) and refill own items that the game then overwrites with its copy (lost). The key says
// MessageNotNow then.
//
// The arenas (ArenaKeyStages, 201 and 202): the key (not Ctrl + the key, not the Pickup All reset entry points) also
// works in a stage of ArenaKeyStages that is not in FieldStages, only when a quest was entered in this outing and it is
// not in ArenaKeyBlockedQuests (by default the quests with fixed equipment: the arena quests 3000-3999 and the challenge
// quests and other fixed-equipment event quests 63000-63999; their pouch may be handed out in town before departure,
// where the plugin cannot tell it from the hunter's own), SharpPluginLoader's current quest is that one too (or none),
// and only with start contents remembered on the way into this outing. The quest is known about 3 s after the arena
// has loaded; before that the key says MessageNotNow. The materials go to the box there too when Pickup All asks
// (1.2.0), with the same quest checks.
// When the plugin is turned off and on again (the settings menu), the start contents are dropped: the key needs Ctrl + the key or
// the next outing.
//
// The automatic put-back (AutoRestore, off by default; 1.3.0): the same put-back runs by itself when the hunter comes
// home, that is when the stage number goes from a stage in AutoRestoreFrom (the field stages and the arenas) to one in
// TownStages. So it runs after quests, expeditions and the Guiding Lands, but not on a camp change inside a map nor on
// a walk between towns.
//   - It goes back to the same contents as the key: those remembered on the way out (in the arenas too), or the ones
//     remembered with Ctrl + the key during that outing.
//   - It waits until the town has finished loading: no stage change, jump or area rebuild pending in sMhArea, every
//     area of the stage initialized, the town flag set, the player object the same for SettleSeconds and the game
//     not writing the save data; then AutoRestoreDelaySeconds more, and until a menu opened meanwhile is closed. It
//     gives up after 90 s (plus those two settings; not counted while a menu is open). If the hunter moves on to
//     another town first, it waits for that one; if an outing starts first, it is not done.
//   - It does nothing after an outing in which the pouch was changed by something other than the hunter's own use,
//     as far as these checks see it (supply items and the items the game keeps in the pouch are never compared):
//       a. on the way out: the start contents differ from the pouch in town just before leaving (that copy is kept
//          from OnQuestDepart on, or from the last frame before the stage change on an expedition);
//       b. in the arenas (stages in AutoRestoreFrom but not in FieldStages): 4 or more item kinds changed in one frame;
//       c. on the way home: the pouch in town differs from the pouch at the last frame before OnQuestLeave (when the
//          stage change comes within 3 s of it), else at the last frame before the stage change. So a pouch given back
//          by the game or by another mod when the quest is left, or during the trip home, counts as a change.
//   - It does nothing after a quest with a fixed pouch or fixed equipment (the same quests, byte and
//     ArenaKeyBlockedQuests as for the key), when the start contents of this outing were not remembered, when it was
//     turned on in the middle of the outing (unless Ctrl + the key was used in it), and, with
//     AutoRestoreAfterExpeditions off, after an outing in which no quest was entered.
//   - A put-back that is not done says so in one chat line (MessageAutoNotDone, or MessageAutoNotDoneOut when the
//     hunter is already out again), except for the reasons chosen in the config and when the pouch already holds the
//     start contents. AutoRestoreChat "Off" hides it.
//   - AutoRestoreLogOnly: it only works out what it would do, on a copy of the pouches and the box; nothing in the
//     game changes.
//
// Room for pickups (MakeRoomForPickups, off by default; 1.3.0): before a full item pouch refuses a pickup or opens the
// game's window to give up an item, what was picked up in this outing goes to the item box.
//   - Only what was picked up: counts that grew in the field while no menu locked the input, with nothing else in the
//     pouch used up at the same time (crafting) and without the item box losing them (taken out at a camp). Crafted
//     items, items taken from the box and everything of the start contents stay. Nothing is refilled.
//   - When the item pouch has MakeRoomAtFreeSlots free slots or fewer: the picked-up kinds that were not in the
//     starting contents (each frees a slot). When a kind is near its carry limit (a fifth of the limit or less is
//     left): what was picked up of that kind, down to the start count (not with SendExtras off).
//     Never more than the item box has room for (1.3.1).
//   - Checked every 0.25 s in FieldStages, with the waits and checks of the materials below. The count of the item in
//     the pouch and in the box together must be the same before and after; if not, it stops until the game is restarted.
//
// Materials to the box (SendMaterials, on by default):
//   - The materials of the material pouch go to the material section of the item box (a) on their own, as soon as
//     the material pouch has SendMaterialsAtFreeSlots free slots or fewer (6 by default; 0 = never on its own) or a
//     material that may go is near its carry limit (a fifth of the limit or less is left; 1.3.0), and
//     (b) when Pickup All asks (ApiSendMaterials, after one of its pickups was refused because the material pouch has
//     no free slot or the material is at its carry limit). The game does exactly this itself at the end of a quest or
//     an expedition, so this only does it earlier. Abandoning the quest takes the box back to how it was at departure,
//     so materials moved during that quest are lost then, as gathered ones are.
//   - (a) is checked every 0.25 s and also waits while the game's window to give up or replace an item is open or
//     about to open (it must be seen closed at two checks in a row), while a menu locks the input, and for 2 s after
//     the game's own pickup. Glowing drops (their item is not known before the pickup), the hunter's own gathering and
//     carves fill the pouch without a refused pickup of Pickup All, which is why (a) exists. When nothing could go,
//     (a) waits 60 s unless another kind comes into the pouch.
//   - They are moved with the game's own item function (GiveItem: first into the box, then out of the pouch by the
//     count the box took), never by writing the slots, so the game keeps the pouch packed and updates the screen.
//   - Only items whose pouch kind (the game's own function) is the material pouch and whose item type is material.
//     Kept in the pouch: account items, the items appraised at the end of the quest (feystones and streamstones),
//     supply items, items the game keeps in the pouch and other special items (item data flags 0x1, 0x2, 0x20,
//     0x2000), the ids in MaterialKeepIds (494 Bazelgeuse Talon by default), an id that is in more than one slot, and
//     items whose data cannot be read.
//   - (a) only in FieldStages. (b) also in the arenas of ArenaKeyStages for a quest that is not in
//     ArenaKeyBlockedQuests. Both work the same alone and in multiplayer (1.2.1): after the hunter has settled, with
//     no stage change pending, not while the game is writing the save data, when the save data checks pass, not in
//     the quests that hand out a fixed pouch (50910, 66851, 66852) and not while the game holds a copy of the pouches
//     to give back at the end of the quest.
//   - After the goal of a quest is reached they go on until the results begin, alone and online; a failure, giving up,
//     returning and leaving stop them for the rest of the outing. When the hunter stays in the same stage after a quest
//     that reached its goal, they go on there once the stage has been loaded again (1.3.1, see FollowQuest).
//   - Before the first use the plugin checks the exe build, that the GiveItem byte pattern has exactly one hit at its
//     known place, the start bytes of the pouch-kind function, and that the flags of the game's item data match the
//     SupplyIds (flag 0x2) and FixedIds (flag 0x20) lists exactly; any mismatch turns the feature off for this game
//     start, with one line in the SharpPluginLoader log.
//   - Every move is checked: the box count must have grown by what the box says it took before anything leaves the
//     pouch, and the pouch and the box are read again after every move. An answer of the game that does not fit
//     stops the send at once and turns the feature off until the game is restarted (one line in the SharpPluginLoader
//     log). With SendMaterialsLogOnly it only works out what it would send, on a copy, and nothing in the game changes.
//   - One chat line after a send (SendMaterialsChat, MessageMaterials). With WriteLog on, every call writes what it
//     sent (or would send), what it kept and why to the own log.
//
// Optional entry points for the author's Pickup All mod (PickupAll). When both mods are installed, Pickup All finds
// these static methods by reflection and calls them on the game thread when one of its pickups is refused because
// the pouch is full:
//   ApiVersion() -> 1 (Pickup All checks it);
//   ApiStartCount(int id) -> the count of id in the departure item pouch, -1 when a reset would not lower it (no
//   start contents, SendExtras off, or an item the reset never moves);
//   ApiFreesSlot() -> true when a reset would leave at least one item-pouch slot empty (counted as ResetPouch works);
//   ApiResetNow(bool quiet, string by) -> does exactly what the key does (Refill, SendExtras and Ammo as in the
//   config, chat only when quiet is false) and returns a short result, or null when it did nothing.
//   ApiSendMaterials(bool quiet, string by) -> sends the materials to the box as described above (chat only when quiet
//   is false); returns "sent N kinds (M items) to the box; kept [...]", "log only: would send ..." with
//   SendMaterialsLogOnly, or null when it did nothing (off, not here or not now, nothing that may go, or the box took
//   nothing). Pickup All finds it by name, so an older PouchResetKey without it simply has none; ApiVersion stays 1.
//   They use primitive types only (each plugin has its own load context) and do nothing when the plugin is off, on
//   another game build, outside FieldStages, before the start contents are remembered, or when the key name is unknown
//   (ApiSendMaterials needs neither the start contents nor the key, and since 1.2.0 also works in the arena quests the
//   key may work in).
//
// The start contents are remembered SettleSeconds after the stage number (sMhArea+0xD328) changed from a stage
// outside FieldStages, ArenaKeyStages and AutoRestoreFrom to one inside them. The game writes that number at the start of the stage change, so this is about 2 s into the
// loading screen, not after the hunter appears; the pouch does not change during the load, so the contents are the
// departure pouch either way.
// It works only in the stages listed in FieldStages (the regions, the Guiding Lands and the special quest maps; not the
// arenas 201/202, where challenge quests hand out a fixed pouch, nor the towns, rooms or the training area) and in the
// arena quests of ArenaKeyStages that are not in ArenaKeyBlockedQuests (see above), only after
// the stage number and the player object have been the same for SettleSeconds, and only when the save data checks
// pass. The key can therefore work in the later part of a loading screen; nothing changes the pouch then.
//
// The key is read with the Windows function GetAsyncKeyState whenever the game window is in front, also while the chat
// input or a menu is open. That is why the default key is one that is not used for typing.
//
// Save data layout (offsets from the cUserData object of the current save slot, build 421810): item pouch +0x38080
// (24 slots), ammo pouch +0x38200 (16 slots), item box sections: item +0x38A08 (200), ammo +0x39688 (200), material
// +0x3A308 (1250), misc +0x3F128 (500), material pouch +0x38380 (24). Every slot is 16 bytes (vtable, id, count). The
// reset (the key, the automatic put-back and ApiResetNow) uses only the item and ammo sections of the box.
// Safety: the save data pointer is checked (save slot 0-2, cUserData size from the game's type information, non-zero
// base) and every section that is used is read with ReadProcessMemory and checked before anything is touched. Writes
// happen only on the key press, in the automatic put-back and in the room for pickups (all in this plugin's OnUpdate) or
// when Pickup All calls ApiResetNow (from its own update), so always on the game thread; only for Id and Count (never the vtable), and only if the exe is build 421810 (PE
// timestamp 0x66D13CB6). A box slot that is not in a normal state is never written.
// The material pouch and the material section of the box are never written directly: only the game's GiveItem
// changes them, called from this plugin's OnUpdate (a) or from ApiSendMaterials (Pickup All's update), so always on
// the game thread.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Configuration;
using SharpPluginLoader.Core.Entities;
using SharpPluginLoader.Core.SaveData;

namespace PouchResetKey
{
    public class Config : IConfig
    {
        public string Name { get; set; } = "PouchResetKey";
        // SharpPluginLoader's config-format field (not the mod version).
        public string Version { get; set; } = "1";
        // On/off. (The optional menu mod ModMenu switches this field by reflection; keep the name.)
        public bool Enabled { get; set; } = true;
        // Key that puts the pouch back: PageDown, PageUp, Delete, Insert, Home, End, Pause, F1-F12, NumPad0-NumPad9,
        // A-Z, 0-9. Ctrl + this key remembers the current pouch as the one to go back to. The key is also read while
        // the chat input is open, so a key used for typing (Delete, Home, End, letters, digits) can reset the pouch.
        public string Key { get; set; } = "PageDown";
        // Take used-up items back from the item box (like applying an item loadout).
        public bool Refill { get; set; } = true;
        // Also send counts above the start count of items that were in the pouch at the start.
        public bool SendExtras { get; set; } = true;
        // Also put the ammo pouch (ammo and coatings, 16 slots) back.
        public bool Ammo { get; set; } = true;
        // Seconds the player must have been there (same player object, same stage) before the pouch is remembered
        // or the key works.
        public float SettleSeconds { get; set; } = 2.0f;
        // Show a chat message after a key press.
        public bool Chat { get; set; } = true;
        // Chat texts. {stored}, {taken}, {short} and {kept} are replaced with numbers of item kinds. MessageShort and
        // MessageKept are added after MessageDone when they apply.
        public string MessageDone { get; set; } = "[Pouch] Back to the starting contents: {stored} kinds to the box, {taken} kinds from the box.";
        public string MessageShort { get; set; } = " {short} kinds could not be refilled (box short or no free pouch slot).";
        public string MessageKept { get; set; } = " {kept} kinds did not fit in the box and stay in the pouch.";
        public string MessageSame { get; set; } = "[Pouch] The pouch already holds the starting contents.";
        public string MessageRemembered { get; set; } = "[Pouch] Remembered the current contents. The key now puts the pouch back to these.";
        public string MessageNoSnapshot { get; set; } = "[Pouch] The starting contents are not remembered yet. Wait a moment and press again.";
        public string MessageNotHere { get; set; } = "[Pouch] Does not work here (only in quest and expedition areas).";
        // When the key is pressed in a quest with a fixed pouch, or in an arena quest in ArenaKeyBlockedQuests; {why} is a
        // short reason in English.
        public string MessageNotNow { get; set; } = "[Pouch] Does not work now ({why}).";
        // Stage numbers where the plugin works (from HunterPie's stage list): 101-105 the five regions, 106-107 the Great
        // Ravine, 108 Hoarfrost Reach, 109 the Guiding Lands, 203/411 the Siege areas, 403 Ley Line Corridor, 405 the
        // Confluence, 406 the special Ancient Forest, 409 El Dorado, 412-413 Origin Isle, 415-416 Secluded Valley,
        // 417 Castle Schrade. Not 201/202 (arenas), 0 (title), 301-306 (towns), 501-506 (rooms, training area).
        public List<int> FieldStages { get; set; } = new() { 101, 102, 103, 104, 105, 106, 107, 108, 109, 203, 403, 405, 406, 409, 411, 412, 413, 415, 416, 417 };
        // The arenas where the key also works (only stages not in FieldStages count). Empty = the key never works in the
        // arenas.
        public List<int> ArenaKeyStages { get; set; } = new() { 201, 202 };
        // The quests in which the key never works in those arenas, as quest numbers ("3001") or ranges ("3000-3999"). By
        // default the quests with fixed equipment: the arena quests (3000-3999) and the challenge quests and the other
        // fixed-equipment event quests (63000-63999). Their pouch may be handed out in town before departure, so keep
        // them here. An entry that cannot be read turns the key and the materials off in the arenas.
        public List<string> ArenaKeyBlockedQuests { get; set; } = new() { "3000-3999", "63000-63999" };
        // ---- the automatic put-back when coming home (1.3.0) ----
        // Put the pouches back by themselves when the hunter comes home to a town from a quest, an expedition or the
        // Guiding Lands, as the key does (Refill, SendExtras and Ammo apply here too). false = only the key.
        public bool AutoRestore { get; set; } = false;
        // Only work out what the automatic put-back would do and write it to the own log (WriteLog); the pouch and the box
        // are not changed.
        public bool AutoRestoreLogOnly { get; set; } = false;
        // Stage numbers to come home from: the FieldStages without 411 (stage lists disagree about what it is), and the
        // arenas 201 and 202.
        public List<int> AutoRestoreFrom { get; set; } = new() { 101, 102, 103, 104, 105, 106, 107, 108, 109, 201, 202, 203, 403, 405, 406, 409, 412, 413, 415, 416, 417 };
        // Also after expeditions and the Guiding Lands (outings in which the game started no quest).
        public bool AutoRestoreAfterExpeditions { get; set; } = true;
        // Stage numbers taken as home: 301 Astera, 302 Astera Gathering Hub, 303 Research Base, 305 Seliana,
        // 306 Seliana Gathering Hub.
        public List<int> TownStages { get; set; } = new() { 301, 302, 303, 305, 306 };
        // Seconds to wait once the town is ready (loaded, the hunter there for SettleSeconds) before the put-back (0 to 30).
        public float AutoRestoreDelaySeconds { get; set; } = 1.0f;
        // Chat after the automatic put-back: "Changes" = when something moved, could not be refilled or was not done,
        // "Short" = only when something could not be refilled, did not fit in the box or was not done, "Off" = never.
        // (Chat is for the key only.)
        public string AutoRestoreChat { get; set; } = "Changes";
        // Chat text of the automatic put-back; {stored} and {taken} as in MessageDone.
        public string MessageAuto { get; set; } = "[Pouch] Back home, pouch put back: {stored} kinds to the box, {taken} kinds from the box.";
        // Chat text when the automatic put-back of an outing is not done; {why} is a short reason in English.
        public string MessageAutoNotDone { get; set; } = "[Pouch] Back home, the pouch was NOT put back ({why}). Apply an item loadout if you need to.";
        // The same when the hunter is already out again (the new outing started from the pouch that was not put back);
        // {key} is the Key setting.
        public string MessageAutoNotDoneOut { get; set; } = "[Pouch] The pouch was NOT put back after the last outing ({why}); this outing starts from it. After applying an item loadout, press Ctrl+{key} to remember it.";

        // ---- room for pickups (1.3.0) ----
        // Send items picked up in this outing from the item pouch to the item box before the pouch is full, so that a
        // pickup by hand finds room. false = the game's own behavior (or Pickup All asking for a reset).
        public bool MakeRoomForPickups { get; set; } = false;
        // Send the picked-up kinds that were not in the starting contents as soon as the item pouch (24 slots) has this
        // many free slots or fewer (0 to 24; one pickup can fill 2 slots when the game crafts from it).
        public int MakeRoomAtFreeSlots { get; set; } = 3;
        // One chat line when something was sent, and its text; {kinds} is replaced with the number of item kinds.
        public bool MakeRoomChat { get; set; } = true;
        public string MessageMadeRoom { get; set; } = "[Pouch] Room for more: {kinds} kinds of picked-up items to the box.";

        // Write what the plugin does to its own log file (nativePC\plugins\CSharp\PouchResetKey\logs\, a new file at every
        // game start). false = no log file and no logs folder; only the "loaded" line, warnings and errors go to the
        // SharpPluginLoader log.
        public bool WriteLog { get; set; } = false;

        // ---- materials to the box ----
        // Send the materials of the material pouch to the material section of the item box, on its own when the material
        // pouch is nearly full (SendMaterialsAtFreeSlots) and when Pickup All asks for it (one of its pickups was refused
        // because the material pouch has no free slot or the material is at its carry limit). The game does the same
        // itself at the end of the quest or expedition. false = the material pouch is never touched.
        public bool SendMaterials { get; set; } = true;
        // Send on its own as soon as the material pouch (24 slots) has this many free slots or fewer, or a material that may
        // go is near its carry limit (checked every 0.25 s in FieldStages, never while the game's window to give up or replace an item is
        // open, while a menu locks the input, or within 2 s of the game's own pickup). 6 leaves room for two gathers of
        // 3 kinds between two checks. 0 = only when Pickup All asks. From 0 to 24.
        public int SendMaterialsAtFreeSlots { get; set; } = 6;
        // Only work out what would be sent, on a copy, and write it to the own log (WriteLog); nothing in the game
        // changes.
        public bool SendMaterialsLogOnly { get; set; } = false;
        // Item ids that always stay in the material pouch. 494 Bazelgeuse Talon is the only material used in crafting
        // in the field (Powertalon+ and Armortalon+).
        public List<int> MaterialKeepIds { get; set; } = new() { 494 };
        // One chat line when materials were sent, on its own or when Pickup All asks (unless it asks quietly). With
        // SendMaterialsLogOnly, the "would send" line is shown only when Pickup All asks; on its own, log only writes to
        // the own log (WriteLog) and nothing else.
        public bool SendMaterialsChat { get; set; } = true;
        // Chat text after materials were sent; {kinds} is replaced with the number of item kinds.
        public string MessageMaterials { get; set; } = "[Pouch] Materials to the box: {kinds} kinds.";
    }

    public class Plugin : IPlugin
    {
        public string Name => "PouchResetKey";
        public string Author => "LoneWolfYamamoto";
        private const string Ver = "1.3.2";

        // (The optional menu mod ModMenu reads _config by reflection; keep the name.)
        private Config _config;
        private HashSet<int> _field = new();
        // The arenas where the key works (ArenaKeyStages without FieldStages) and the stages where the start contents are
        // remembered (FieldStages, those arenas and AutoRestoreFrom).
        private HashSet<int> _arenaKey = new(), _out = new();
        // Stages to come home from and home stages, for the automatic put-back. (_out holds AutoRestoreFrom too.)
        private HashSet<int> _from = new(), _town = new();
        internal enum AutoChat { Changes, Short, Off }
        private AutoChat _autoChat = AutoChat.Changes;
        // ArenaKeyBlockedQuests read (lo, hi), and the entries that could not be read (_arenaListBad: some, or no list)
        private bool _arenaListBad;
        private List<(int lo, int hi)> _arenaBlocked = new();
        private List<string> _arenaBlockedBad = new();
        private int _vk;
        private bool _memOk;

        // ---------- save data layout (offsets from the cUserData instance) ----------
        private const long ItemPouchOff = 0x38080, AmmoPouchOff = 0x38200;
        private const int ItemPouchSlots = 24, AmmoPouchSlots = 16; // the game shows 24 items and 16 ammo/coatings
        // The two pouches lie one after the other: 40 slots of 16 bytes from the item pouch on.
        private const int PouchBytes = (ItemPouchSlots + AmmoPouchSlots) * 16;

        private enum Cat { Item, Ammo, Material, Misc }
        // Item box sections: offset and number of slots.
        private static (long off, int n) BoxOf(Cat c) => c switch
        {
            Cat.Item => (0x38A08, 200),
            Cat.Ammo => (0x39688, 200),
            Cat.Material => (0x3A308, 1250),
            _ => (0x3F128, 500),
        };
        private const int BoxMax = 9999;
        // From the item pouch to the end of the ammo section of the box, for the log-only put-back on a copy.
        private static readonly int RegionBytes = (int)(BoxOf(Cat.Ammo).off + BoxOf(Cat.Ammo).n * 16L - ItemPouchOff);

        // Supply items (flag 0x2 in the game's item data): First-aid Med, the EZ items, the knives, Ballista and
        // Cannon Ammo, One-shot Binder, EZ Dust of Life, Dragonrazer Fuel Cell, Snowball, Green/Red/Mixed Herb.
        // The game takes them away at the end of the quest.
        private static readonly HashSet<int> SupplyIds = new()
        {
            181, 182, 183, 184, 185, 186, 187, 188, 189, 190, 191, 192, 193, 194, 195, 196, 197, 198, 199, 200, 201, 202,
            203, 204, 1454, 1781, 2677, 2683, 2684, 2685,
        };
        // Flag 0x20 in the game's item data: the game never lets these leave the pouch. Normal Ammo 1, Close-range
        // Coating, Whetstone, Capture Net, the mantles and boosters, the Palico gadgets, Surveyor Set, ...
        private static readonly HashSet<int> FixedIds = new()
        {
            114, 115, 116, 117, 118, 119, 120, 121, 122, 123, 124, 125, 126, 127, 128, 129, 130, 131, 132, 133, 134, 135,
            136, 137, 173, 843, 844, 845, 846, 847, 848, 849, 850, 851, 852, 853, 854, 855, 856, 857, 858, 956, 957, 999,
            1004, 1005, 1021, 1022, 1023, 1024, 1025, 1026, 1027, 1782, 1964,
        };
        // Never moved, refilled or counted.
        private static bool Untouchable(int id) => SupplyIds.Contains(id) || FixedIds.Contains(id);
        private static string UntouchableWhy(int id) => SupplyIds.Contains(id) ? "supply item" : "item the game keeps in the pouch";

        private static unsafe Item* BoxSlot(long ud, Cat c, int i) => (Item*)(ud + BoxOf(c).off + (long)i * 16);

        private static unsafe int BoxFind(long ud, Cat c, int id)
        {
            int n = BoxOf(c).n;
            for (int i = 0; i < n; i++) if (BoxSlot(ud, c, i)->Id == id) return i;
            return -1;
        }

        private static unsafe int BoxCount(long ud, Cat c, int id)
        {
            int i = BoxFind(ud, c, id);
            return i < 0 ? 0 : Math.Max(0, BoxSlot(ud, c, i)->Count);
        }

        // A box slot that is not in a normal state is never written (a negative count would otherwise create items).
        private static unsafe bool SlotSane(Item* s) => s->Count >= 0 && s->Count <= BoxMax && (s->Id != 0 || s->Count == 0) && s->Id >= 0;

        // How many more of id the item section takes (the slot is chosen as in BoxAdd); box = all its slots.
        private static int BoxRoom(ReadOnlySpan<Item> box, int id)
        {
            if (id <= 0 || Untouchable(id)) return 0;
            int at = -1;
            for (int i = 0; i < box.Length; i++)
            {
                if (box[i].Id == id) { at = i; break; }
                if (at < 0 && box[i].Id == 0) at = i;
            }
            if (at < 0 || (box[at].Id == 0 && box[at].Count != 0)) return 0;
            return Math.Max(0, BoxMax - box[at].Count);
        }

        // Puts up to count of id into box section c. Returns how many went in.
        private static unsafe int BoxAdd(long ud, Cat c, int id, int count)
        {
            if (id <= 0 || count <= 0 || Untouchable(id)) return 0;
            int i = BoxFind(ud, c, id);
            if (i < 0) i = BoxFind(ud, c, 0);
            if (i < 0) return 0;
            var s = BoxSlot(ud, c, i);
            if (!SlotSane(s)) return 0;
            int have = s->Id == 0 ? 0 : s->Count;
            int now = Math.Min(BoxMax, have + count);
            int moved = now - have;
            if (moved <= 0) return 0;
            if (s->Id == 0) s->Id = id;
            s->Count = now;
            return moved;
        }

        // Takes up to count of id out of box section c. Returns how many came out.
        private static unsafe int BoxTake(long ud, Cat c, int id, int count)
        {
            if (id <= 0 || count <= 0 || Untouchable(id)) return 0;
            int i = BoxFind(ud, c, id);
            if (i < 0) return 0;
            var s = BoxSlot(ud, c, i);
            if (!SlotSane(s)) return 0;
            int have = s->Count;
            int moved = Math.Min(have, count);
            if (moved <= 0) return 0;
            s->Count = have - moved;
            if (s->Count == 0) s->Id = 0;
            return moved;
        }

        // ---------- safe reads ----------
        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, IntPtr nSize, out IntPtr lpNumberOfBytesRead);
        private static readonly IntPtr Self = GetCurrentProcess();
        private static bool TryRead(long addr, byte[] buf)
        {
            if (addr < 0x10000 || addr > 0x7FFFFFFEFFFF) return false;
            try { return ReadProcessMemory(Self, (IntPtr)addr, buf, (IntPtr)buf.Length, out var n) && (long)n == buf.Length; }
            catch { return false; }
        }
        private static bool ReadInt(long addr, out int v) { v = 0; var b = new byte[4]; if (!TryRead(addr, b)) return false; v = BitConverter.ToInt32(b, 0); return true; }
        private static long ReadPtr(long addr) { var b = new byte[8]; return TryRead(addr, b) ? BitConverter.ToInt64(b, 0) : 0; }
        private static bool ReadLong(long addr, out long v) { v = 0; var b = new byte[8]; if (!TryRead(addr, b)) return false; v = BitConverter.ToInt64(b, 0); return true; }
        private static bool ReadByte(long addr, out byte v) { v = 0; var b = new byte[1]; if (!TryRead(addr, b)) return false; v = b[0]; return true; }

        // The current cUserData: save slot 0-2, cUserData size from the game's type information, non-zero base.
        // 0 when there is none (title screen, loading) or a check fails.
        private static long UserDataPtr()
        {
            try
            {
                var ud = SingletonManager.GetSingleton("sUserData");
                if (ud == null || ud.Instance == 0) return 0;
                var dti = MtDti.Find("cUserData");
                long size = dti?.Size ?? 0;
                if (size <= 0x40000) return 0;
                if (!ReadInt(ud.Instance + 0xA0, out var slot) || slot < 0 || slot > 2) return 0;
                long b = ReadPtr(ud.Instance + 0xA8);
                return b == 0 ? 0 : b + slot * size;
            }
            catch { return 0; }
        }

        // True while the game is writing the save data (sUserData +0x1F8D0 is 2 then, 0 otherwise), or when that cannot
        // be read. (Used by the key, Ctrl + the key, the Pickup All reset and the materials to the box.)
        private static bool SaveBusy()
        {
            try
            {
                var ud = SingletonManager.GetSingleton("sUserData");
                if (ud == null || ud.Instance == 0) return true;
                return !ReadInt(ud.Instance + 0x1F8D0, out var st) || st != 0;
            }
            catch { return true; }
        }

        // Every section that is read or written must be readable, and the pouches must look like item slots
        // (non-zero vtable, the same in every slot, ids and counts in range).
        private static bool LayoutOk(long ud, out string why)
        {
            why = "";
            if (ud == 0) { why = "no save data"; return false; }
            foreach (Cat c in new[] { Cat.Item, Cat.Ammo })
            {
                var (off, n) = BoxOf(c);
                var buf = new byte[n * 16];
                if (!TryRead(ud + off, buf)) { why = $"box {c} not readable"; return false; }
                for (int i = 0; i < n; i++)
                {
                    int id = BitConverter.ToInt32(buf, i * 16 + 8), cnt = BitConverter.ToInt32(buf, i * 16 + 12);
                    if (id < 0 || id > 10000 || cnt < 0 || cnt > BoxMax) { why = $"box {c}[{i}] id {id} count {cnt}"; return false; }
                }
            }
            long vt = 0;
            foreach (var (off, n) in new[] { (ItemPouchOff, ItemPouchSlots), (AmmoPouchOff, AmmoPouchSlots) })
            {
                var buf = new byte[n * 16];
                if (!TryRead(ud + off, buf)) { why = $"pouch at +0x{off:X} not readable"; return false; }
                for (int i = 0; i < n; i++)
                {
                    long v = BitConverter.ToInt64(buf, i * 16);
                    int id = BitConverter.ToInt32(buf, i * 16 + 8), cnt = BitConverter.ToInt32(buf, i * 16 + 12);
                    if (v == 0 || (vt != 0 && v != vt)) { why = $"pouch +0x{off:X}[{i}] vtable 0x{v:X}"; return false; }
                    vt = v;
                    if (id < 0 || id > 10000 || cnt < 0 || cnt > 9999) { why = $"pouch +0x{off:X}[{i}] id {id} count {cnt}"; return false; }
                }
            }
            return true;
        }

        private static unsafe Span<Item> PouchSpan(long ud, long off, int n) => new Span<Item>((void*)(ud + off), n);
        private static Span<Item> ItemBox(long ud) => PouchSpan(ud, BoxOf(Cat.Item).off, BoxOf(Cat.Item).n);
        private static Item[] Slots(byte[] buf, int firstSlot, int n) => MemoryMarshal.Cast<byte, Item>(buf.AsSpan(firstSlot * 16, n * 16)).ToArray();

        // ---------- keys ----------
        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        private const int VkControl = 0x11;

        private static bool GameInFront()
        {
            var w = GetForegroundWindow();
            if (w == IntPtr.Zero) return false;
            GetWindowThreadProcessId(w, out var pid);
            return pid == (uint)Environment.ProcessId;
        }

        // Windows virtual-key code of a key name; 0 when the name is not known. Letters and digits: ASCII only.
        private static bool AsciiDigit(char c) => c >= '0' && c <= '9';
        private static int ParseKey(string s)
        {
            s = (s ?? "").Trim();
            var named = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["Delete"] = 0x2E, ["Del"] = 0x2E, ["Insert"] = 0x2D, ["Ins"] = 0x2D, ["Home"] = 0x24, ["End"] = 0x23,
                ["PageUp"] = 0x21, ["PageDown"] = 0x22, ["Pause"] = 0x13,
            };
            if (named.TryGetValue(s, out var v)) return v;
            if (s.Length >= 2 && s.Length <= 3 && (s[0] == 'F' || s[0] == 'f') && s.Skip(1).All(AsciiDigit) && int.TryParse(s.Substring(1), out var f) && f >= 1 && f <= 12) return 0x6F + f;
            if (s.StartsWith("NumPad", StringComparison.OrdinalIgnoreCase) && s.Length == 7 && AsciiDigit(s[6])) return 0x60 + (s[6] - '0');
            if (s.Length == 1 && ((s[0] >= 'A' && s[0] <= 'Z') || (s[0] >= 'a' && s[0] <= 'z') || AsciiDigit(s[0]))) return char.ToUpperInvariant(s[0]);
            return 0;
        }

        // "Changes", "Short" or "Off" (any case); null when the name is not known.
        private static AutoChat? ParseAutoChat(string s)
        {
            s = (s ?? "").Trim();
            if (s.Equals("Changes", StringComparison.OrdinalIgnoreCase)) return AutoChat.Changes;
            if (s.Equals("Short", StringComparison.OrdinalIgnoreCase)) return AutoChat.Short;
            if (s.Equals("Off", StringComparison.OrdinalIgnoreCase)) return AutoChat.Off;
            return null;
        }

        // ---------- own log (only when WriteLog is on) ----------
        private StreamWriter _w;
        private string _logPath;
        private void OpenLog()
        {
            try
            {
                var exe = Process.GetCurrentProcess().MainModule?.FileName;
                var root = exe != null ? Path.GetDirectoryName(exe) : Environment.CurrentDirectory;
                var dir = Path.Combine(root, "nativePC", "plugins", "CSharp", "PouchResetKey", "logs");
                Directory.CreateDirectory(dir);
                _logPath = Path.Combine(dir, $"PouchResetKey_{DateTime.Now:yyyy-MM-dd_HHmmss}.log");
                var fs = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                _w = new StreamWriter(fs, new UTF8Encoding(false)) { AutoFlush = true };
            }
            catch (Exception e) { _w = null; Log.Warn($"[PouchResetKey] could not open its own log file: {e.Message}"); }
        }
        private void Write(string s) { try { _w?.WriteLine($"{DateTime.Now:HH:mm:ss.fff} {s}"); } catch { } }

        // Unexpected errors: the first few go to the SharpPluginLoader log (and to the own log when it is on), then
        // they are only counted, so a repeating error never writes every frame.
        private int _errors;
        private void Error(string where, Exception e)
        {
            _errors++;
            if (_errors <= 20) Write($"{where} error: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
            try
            {
                if (_errors <= 3) Log.Error($"[PouchResetKey] {where} error: {e.GetType().Name}: {e.Message}");
                else if (_errors == 4) Log.Error("[PouchResetKey] more errors; they are not logged until the game is restarted");
            }
            catch { }
        }

        public PluginData Initialize() => new PluginData();

        public void OnImGuiFreeRender() => EmbeddedModMenu.EmbeddedMenu.Draw();

        public void OnLoad()
        {
            EmbeddedModMenu.EmbeddedMenu.Attach(this);
            try
            {
                bool readOk = true;
                try
                {
                    _config = ConfigManager.GetConfig<Config>(this) ?? new Config();
                }
                catch (Exception e)
                {
                    readOk = false;
                    _config = new Config();
                    _saveBroken = true;
                    Log.Warn($"[PouchResetKey] could not read the config, using defaults and NOT overwriting the file: {e.Message}");
                }
                if (readOk)
                {
                    // writes the file with every field (a file without some of them gets them with their defaults)
                    try { ConfigManager.SaveConfig<Config>(this); }
                    catch (Exception e)
                    {
                        _saveBroken = true;
                        Log.Warn($"[PouchResetKey] could not write PouchResetKey.json (read-only or locked?), the values read are used: {e.Message}");
                    }
                }
                _cfgGuard = new ConfigGuard(BeforeConfigUnload);
                if (_config.WriteLog) OpenLog();
                SetStages();
                if (_arenaListBad && (_config.ArenaKeyStages?.Count ?? 0) > 0)
                    Log.Warn($"[PouchResetKey] ArenaKeyBlockedQuests {(_config.ArenaKeyBlockedQuests == null ? "is null" : "has entries that cannot be read: " + string.Join(",", _arenaBlockedBad))}; the key, the materials and the automatic put-back do nothing in the arenas");
                _vk = ParseKey(_config.Key);
                if (_config.SettleSeconds < 0.5f) _config.SettleSeconds = 0.5f;
                if (!(_config.AutoRestoreDelaySeconds >= 0f)) _config.AutoRestoreDelaySeconds = 0f;
                if (_config.AutoRestoreDelaySeconds > 30f) _config.AutoRestoreDelaySeconds = 30f;
                var chat = ParseAutoChat(_config.AutoRestoreChat);
                _autoChat = chat ?? AutoChat.Changes;
                // materials to the box: ids above 0 only; no list in the file = the default list
                _matKeep = new HashSet<int>((_config.MaterialKeepIds ?? new List<int> { 494 }).Where(i => i > 0));

                long exe = 0;
                try { exe = Process.GetCurrentProcess().MainModule?.BaseAddress.ToInt64() ?? 0; } catch { }
                uint stamp = 0;
                if (exe != 0 && ReadInt(exe + 0x3C, out var lfanew) && lfanew > 0 && lfanew < 0x1000 && ReadInt(exe + lfanew + 8, out var ts)) stamp = (uint)ts;
                _memOk = stamp == 0x66D13CB6;
                _exe = exe;

                var msg = $"loaded {Ver}: enabled={_config.Enabled}, key={_config.Key} (vk 0x{_vk:X2}), refill={_config.Refill}, extras={_config.SendExtras}, " +
                          $"ammo={_config.Ammo}, settle={_config.SettleSeconds:0.0}s, fields={string.Join(",", _field)}, " +
                          $"arena key={(_arenaKey.Count == 0 ? "off" : string.Join(",", _arenaKey) + (_arenaBlocked.Count == 0 ? " (every quest)" : $" (not in {string.Join(",", _arenaBlocked.Select(t => t.lo == t.hi ? $"{t.lo}" : $"{t.lo}-{t.hi}"))})"))}" +
                          $"{(_arenaBlockedBad.Count == 0 ? "" : $", ArenaKeyBlockedQuests entries skipped: {string.Join(",", _arenaBlockedBad)}")}, " +
                          $"auto={_config.AutoRestore}{(_config.AutoRestoreLogOnly ? " (log only)" : "")}, auto from={string.Join(",", _from)}, " +
                          $"towns={string.Join(",", _town)}, expeditions={_config.AutoRestoreAfterExpeditions}, auto delay={_config.AutoRestoreDelaySeconds:0.0}s, auto chat={_autoChat}, " +
                          $"room for pickups={_config.MakeRoomForPickups} (at {_config.MakeRoomAtFreeSlots} free slot(s) or fewer), " +
                          $"materials={(_config.SendMaterials ? (_config.SendMaterialsLogOnly ? "on (log only)" : "on") : "off")}, " +
                          $"material keep=[{string.Join(",", _matKeep.OrderBy(i => i))}], material chat={_config.SendMaterialsChat}, " +
                          $"materials on its own at {_config.SendMaterialsAtFreeSlots} free slot(s) or fewer{(_config.SendMaterialsAtFreeSlots <= 0 ? " (off)" : "")}, " +
                          $"timestamp=0x{stamp:X8} ({(_memOk ? "421810, on" : "NOT 421810, OFF")}), log={(_w != null ? "on" : "off")}";
                Log.Info("[PouchResetKey] " + msg);
                Write(msg);
                if (_vk == 0)
                {
                    Log.Warn($"[PouchResetKey] the key '{_config.Key}' is not known: the key and the Pickup All reset entry points do nothing (the rest still works)");
                    Write($"the key '{_config.Key}' is not known: the key and the Pickup All reset entry points do nothing (the rest still works)");
                }
                if (chat == null)
                {
                    Log.Warn($"[PouchResetKey] AutoRestoreChat '{_config.AutoRestoreChat}' is not known (Changes, Short or Off), using Changes");
                    Write($"AutoRestoreChat '{_config.AutoRestoreChat}' is not known, using Changes");
                }
                if (_config.AutoRestore && _town.Count == 0)
                {
                    Log.Warn("[PouchResetKey] TownStages is empty, the automatic put-back never runs");
                    Write("TownStages is empty, the automatic put-back never runs");
                }
                _live = this;   // for the Pickup All entry points
            }
            catch (Exception e)
            {
                _memOk = false;
                try { Log.Error($"[PouchResetKey] load failed, the plugin does nothing: {e.GetType().Name}: {e.Message}"); } catch { }
            }
        }

        private void SetStages()
        {
            _field = new HashSet<int>(_config.FieldStages ?? new());
            _arenaKey = new HashSet<int>(_config.ArenaKeyStages ?? new());
            _arenaKey.ExceptWith(_field);
            _arenaBlocked = ParseQuestRanges(_config.ArenaKeyBlockedQuests, out _arenaBlockedBad);
            // fail closed: a list that is null or has an entry that cannot be read turns the arenas off (a quest with
            // a fixed pouch must never be let through by a typo)
            _arenaListBad = _config.ArenaKeyBlockedQuests == null || _arenaBlockedBad.Count > 0;
            if (_arenaListBad) _arenaKey.Clear();
            _from = new HashSet<int>(_config.AutoRestoreFrom ?? new());
            _out = new HashSet<int>(_field);
            _out.UnionWith(_arenaKey);
            _out.UnionWith(_from);
            _town = new HashSet<int>(_config.TownStages ?? new());
            _town.ExceptWith(_out);   // a stage is either out or home
        }

        // SharpPluginLoader saves the cached config typed as IConfig when it unloads the plugin (Name and Version only).
        // It disposes the plugin's IDisposable fields first, so this guard saves the full file and takes it out of the cache.
        private sealed class ConfigGuard : IDisposable
        {
            private Action _a;
            public ConfigGuard(Action a) { _a = a; }
            public void Dispose() { var a = _a; _a = null; try { a?.Invoke(); } catch { } }
        }

        private ConfigGuard _cfgGuard;
        private bool _saveBroken;
        private volatile bool _unloading;

        private void BeforeConfigUnload()
        {
            if (_unloading) return;
            _unloading = true;
            try { if (!_saveBroken) ConfigManager.SaveConfig<Config>(this); }
            catch (Exception e) { Write($"last save of PouchResetKey.json failed: {e.Message}"); }
            try
            {
                var f = typeof(ConfigManager).GetField("Configs", BindingFlags.NonPublic | BindingFlags.Static);
                if (f?.GetValue(null) is IDictionary d)
                {
                    var key = Author + ":" + Name;
                    if (d.Contains(key)) d.Remove(key);
                }
            }
            catch { }
        }

        public void OnUnload()
        {
            EmbeddedModMenu.EmbeddedMenu.Detach();
            try { _cfgGuard?.Dispose(); } catch { }
            if (_live == this) _live = null;   // for the Pickup All entry points
            try { Write("unload"); _w?.Dispose(); } catch { }
            _w = null;
        }

        // ---------- snapshot ----------
        private Item[] _itemSnap, _ammoSnap;
        private string _snapWhy;
        // The outing the start contents belong to (-1 = none).
        private int _snapOuting = -1;

        private static string Describe(ReadOnlySpan<Item> items)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < items.Length; i++) if (items[i].Id != 0) sb.Append($" [{i}]{items[i].Id}x{items[i].Count}");
            return sb.Length == 0 ? " (empty)" : sb.ToString();
        }

        private bool TakeSnapshot(string why)
        {
            long u = UserDataPtr();
            if (!LayoutOk(u, out var bad)) { Write($"snapshot ({why}) not taken: {bad}"); return false; }
            _itemSnap = PouchSpan(u, ItemPouchOff, ItemPouchSlots).ToArray();
            _ammoSnap = PouchSpan(u, AmmoPouchOff, AmmoPouchSlots).ToArray();
            _snapWhy = why;
            _snapOuting = _outingNo;
            _gathered.Clear(); _gatherWait.Clear();
            Write($"SNAPSHOT ({why}, outing {_outingNo}, quest {QuestNow()}) items:{Describe(_itemSnap)}");
            Write($"SNAPSHOT ({why}) ammo:{Describe(_ammoSnap)}");
            return true;
        }

        // ---------- the reset ----------
        private struct Result { public HashSet<int> Stored, Taken, Short, Kept; }

        // Puts one pouch back to snap. Counts are per item id over the whole pouch.
        private void ResetPouch(long ud, Span<Item> pouch, Item[] snap, string name, Cat box, ref Result r)
        {
            int n = Math.Min(pouch.Length, snap.Length);
            var want = new Dictionary<int, int>();
            for (int i = 0; i < n; i++)
                if (snap[i].Id > 0 && snap[i].Count > 0 && !Untouchable(snap[i].Id)) want[snap[i].Id] = (want.TryGetValue(snap[i].Id, out var w) ? w : 0) + snap[i].Count;

            // 1. to the box: items not wanted, and (SendExtras) counts above the wanted total. Slots where the start
            //    pouch had the same item are kept first, then the others in order.
            var keptSoFar = new Dictionary<int, int>();
            var order = new List<int>();
            for (int i = 0; i < n; i++) if (pouch[i].Id > 0 && pouch[i].Id == snap[i].Id) order.Add(i);
            for (int i = 0; i < n; i++) if (!(pouch[i].Id > 0 && pouch[i].Id == snap[i].Id)) order.Add(i);
            foreach (int i in order)
            {
                ref Item s = ref pouch[i];
                if (s.Id <= 0) continue;
                if (s.Count <= 0) { s.Count = 0; s.Id = 0; continue; }
                int id = s.Id, cnt = s.Count;
                if (Untouchable(id)) { Write($"{name}[{i}] {id}x{cnt}: {UntouchableWhy(id)}, left as it is"); continue; }
                int keepHere;
                if (want.TryGetValue(id, out var wTotal))
                {
                    int already = keptSoFar.TryGetValue(id, out var k) ? k : 0;
                    keepHere = _config.SendExtras ? Math.Min(cnt, Math.Max(0, wTotal - already)) : cnt;
                }
                else keepHere = 0;
                int toStore = cnt - keepHere;
                if (toStore > 0)
                {
                    int moved = BoxAdd(ud, box, id, toStore);
                    if (moved > 0) r.Stored.Add(id);
                    if (moved < toStore) { r.Kept.Add(id); Write($"{name}[{i}] {id}: box full or slot not normal, {toStore - moved} kept"); }
                    keepHere = cnt - moved;
                    s.Count = keepHere;
                    if (keepHere == 0) s.Id = 0;
                    Write($"{name}[{i}] {id}x{cnt} -> box {moved}, pouch {keepHere}");
                }
                if (keepHere > 0) keptSoFar[id] = (keptSoFar.TryGetValue(id, out var k2) ? k2 : 0) + keepHere;
            }

            if (!_refillNow) return;

            // 2. from the box: bring each wanted item up to its start total. It goes into a slot that already holds it
            //    (the start slot first), else its start slot if empty, else an empty slot that was empty at the start,
            //    else any empty slot.
            foreach (var (id, need) in want)
            {
                int have = 0;
                for (int i = 0; i < n; i++) if (pouch[i].Id == id) have += Math.Max(0, pouch[i].Count);
                if (have >= need) continue;
                int start = -1;
                for (int i = 0; i < n && start < 0; i++) if (snap[i].Id == id) start = i;
                int at = -1;
                if (start >= 0 && pouch[start].Id == id) at = start;
                for (int i = 0; i < n && at < 0; i++) if (pouch[i].Id == id) at = i;
                if (at < 0 && start >= 0 && pouch[start].Id == 0) at = start;
                for (int i = 0; i < n && at < 0; i++) if (pouch[i].Id == 0 && snap[i].Id == 0) at = i;
                for (int i = 0; i < n && at < 0; i++) if (pouch[i].Id == 0) at = i;
                if (at < 0) { r.Short.Add(id); Write($"{name} {id}: no free slot"); continue; }
                ref Item s = ref pouch[at];
                int inSlot = s.Id == id ? Math.Max(0, s.Count) : 0;
                int got = BoxTake(ud, box, id, need - have);
                if (got > 0)
                {
                    s.Id = id;
                    s.Count = inSlot + got;
                    r.Taken.Add(id);
                }
                if (have + got < need) r.Short.Add(id);
                Write($"{name}[{at}] {id}: had {have}, start {need}, took {got} (box now {BoxCount(ud, box, id)})");
            }
        }

        // Both pouches back to the snapshot (the ammo pouch only with Ammo on). tag goes before the pouch names in the log.
        private Result ResetBoth(long ud, Span<Item> items, Span<Item> ammo, string tag)
        {
            _refillNow = _config.Refill;
            var r = new Result { Stored = new(), Taken = new(), Short = new(), Kept = new() };
            ResetPouch(ud, items, _itemSnap, tag + "item", Cat.Item, ref r);
            if (_config.Ammo && _ammoSnap != null) ResetPouch(ud, ammo, _ammoSnap, tag + "ammo", Cat.Ammo, ref r);
            return r;
        }

        private static string ResultText(Result r) => $"stored {r.Stored.Count} kinds, taken {r.Taken.Count}, short [{string.Join(",", r.Short)}], kept [{string.Join(",", r.Kept)}]";
        private static bool Nothing(Result r) => r.Stored.Count == 0 && r.Taken.Count == 0 && r.Short.Count == 0 && r.Kept.Count == 0;
        // head with {stored} and {taken} filled in, then MessageShort and MessageKept when they apply.
        private string Compose(string head, Result r)
        {
            var text = (head ?? "").Replace("{stored}", r.Stored.Count.ToString()).Replace("{taken}", r.Taken.Count.ToString());
            if (r.Short.Count > 0) text += (_config.MessageShort ?? "").Replace("{short}", r.Short.Count.ToString());
            if (r.Kept.Count > 0) text += (_config.MessageKept ?? "").Replace("{kept}", r.Kept.Count.ToString());
            return text;
        }

        // Works the put-back out on a copy (region: RegionBytes from the item pouch on), so nothing in the game changes.
        private Result Simulate(byte[] region, out Item[] items, out Item[] ammo)
        {
            IntPtr mem = Marshal.AllocHGlobal(region.Length);
            try
            {
                Marshal.Copy(region, 0, mem, region.Length);
                long copy = (long)mem - ItemPouchOff;
                var it = PouchSpan(copy, ItemPouchOff, ItemPouchSlots);
                var am = PouchSpan(copy, AmmoPouchOff, AmmoPouchSlots);
                var r = ResetBoth(copy, it, am, "copy ");
                items = it.ToArray();
                ammo = am.ToArray();
                return r;
            }
            finally { Marshal.FreeHGlobal(mem); }
        }

        // Count of every item id in a pouch, without the items the reset never moves.
        private static Dictionary<int, int> Totals(ReadOnlySpan<Item> s)
        {
            var d = new Dictionary<int, int>();
            foreach (var it in s)
            {
                if (it.Id <= 0 || it.Count <= 0 || Untouchable(it.Id)) continue;
                d[it.Id] = (d.TryGetValue(it.Id, out var c) ? c : 0) + it.Count;
            }
            return d;
        }
        private static void Diff(ReadOnlySpan<Item> a, ReadOnlySpan<Item> b, string name, StringBuilder sb, ref int all)
        {
            var x = Totals(a);
            var y = Totals(b);
            foreach (var id in x.Keys.Union(y.Keys).OrderBy(k => k))
            {
                int p = x.TryGetValue(id, out var v1) ? v1 : 0, q = y.TryGetValue(id, out var v2) ? v2 : 0;
                if (p == q) continue;
                if (all++ < 8) sb.Append($" {name} {id}: {p}->{q}");
            }
        }
        // "" when the pouches a and b hold the same count of every item the reset moves, else the first differences;
        // kinds = the number of item ids whose count differs.
        private static string PouchChange(Item[] aItems, Item[] aAmmo, Item[] bItems, Item[] bAmmo, out int kinds)
        {
            var sb = new StringBuilder();
            int all = 0;
            Diff(aItems, bItems, "item", sb, ref all);
            Diff(aAmmo, bAmmo, "ammo", sb, ref all);
            if (all > 8) sb.Append($" (and {all - 8} more)");
            kinds = all;
            return sb.ToString().Trim();
        }

        private bool _refillNow = true;

        // Puts the pouches back. quiet = no chat message. Returns a short result, or null when nothing was done.
        private string DoReset(bool quiet, string by)
        {
            bool arena = !_field.Contains(_stage) && _arenaKey.Contains(_stage);
            if (!_field.Contains(_stage) && !arena) { if (!quiet) Chat(_config.MessageNotHere); Write($"{by}: stage {_stage} is not a field stage, nothing done"); return null; }
            if (!Settled()) { Write($"{by}: not settled yet (loading?), nothing done"); return null; }
            if (_itemSnap == null || _snapDue) { if (!quiet) Chat(_config.MessageNoSnapshot); Write($"{by}: no snapshot yet"); return null; }
            if (SaveBusy()) { if (!quiet) Chat(NotNowText("the game is saving")); Write($"{by}: the game is writing the save data, nothing done"); return null; }
            long u = UserDataPtr();
            if (!LayoutOk(u, out var bad)) { Write($"{by}: {bad}, nothing done"); return null; }
            string fixedWhy = KeyFixedWhy(u, out var brief);
            if (fixedWhy != null) { if (!quiet) Chat(NotNowText(brief)); Write($"{by}: {fixedWhy}, nothing done"); return null; }
            if (arena)
            {
                int questIn = OutingQuest(), questNow = QuestNow();
                string arenaWhy = ArenaKeyWhy(questIn, questNow, !InRanges(_arenaBlocked, questIn), _snapOuting == _outingNo, out var arenaBrief);
                if (arenaWhy != null) { if (!quiet) Chat(NotNowText(arenaBrief)); Write($"{by}: arena stage {_stage}: {arenaWhy}, nothing done"); return null; }
            }

            var items = PouchSpan(u, ItemPouchOff, ItemPouchSlots);
            var ammo = PouchSpan(u, AmmoPouchOff, AmmoPouchSlots);
            Write($"RESET by {by} (snapshot from {_snapWhy}), stage {_stage}, action {ActionText()}");
            Write($"before items:{Describe(items)}");
            Write($"before ammo:{Describe(ammo)}");
            var r = ResetBoth(u, items, ammo, "");
            Write($"after items:{Describe(items)}");
            Write($"after ammo:{Describe(ammo)}");
            OwnPouchWrite();
            _gathered.Clear(); _gatherWait.Clear();   // the pouch is as at the start again
            string result = ResultText(r);
            Write(result);

            if (!quiet)
            {
                if (Nothing(r)) Chat(_config.MessageSame);
                else Chat(Compose(_config.MessageDone, r));
            }
            return result;
        }

        // ---------- optional entry points for the Pickup All mod (found by reflection, game thread only) ----------
        // ApiVersion() must stay 1 and the names and signatures must stay as they are: Pickup All looks them up by name.
        private static Plugin _live;
        // Also not while the game writes the save data and not in a quest with a fixed pouch, so that Pickup All gets "will
        // not help" from ApiStartCount (-1) and ApiFreesSlot (false) and does not ask for a reset there.
        private bool ApiReady => _config != null && _config.Enabled && _memOk && _vk != 0 && _field.Contains(_stage) && Settled() && _itemSnap != null && !_snapDue
                                 && !SaveBusy() && KeyFixedWhy(UserDataPtr(), out _) == null;

        public static int ApiVersion() => 1;

        public static int ApiStartCount(int id)
        {
            try
            {
                var p = _live;
                if (p == null || !p.ApiReady) return -1;
                if (Untouchable(id)) return -1;                       // never moved by the reset
                long u = UserDataPtr();
                if (!LayoutOk(u, out _) || BoxRoom(ItemBox(u), id) == 0) return -1;   // the box takes no more of it, so a reset would not help
                int n = 0;
                foreach (var s in p._itemSnap) if (s.Id == id) n += Math.Max(0, s.Count);
                if (n > 0 && !p._config.SendExtras) return -1;         // the reset keeps all of a departure item
                return n;
            }
            catch { return -1; }
        }

        // True when a reset would leave at least one item-pouch slot empty: slots holding an item the departure pouch did
        // not have (and that the item box can take all of) are freed, while Refill fills a slot for every departure item that has
        // no slot now and is in the box. Extras of a departure item keep their slot. As ResetPouch does it.
        public static bool ApiFreesSlot()
        {
            try
            {
                var p = _live;
                if (p == null || !p.ApiReady) return false;
                long u = UserDataPtr();
                if (!LayoutOk(u, out _)) return false;
                var want = new HashSet<int>();
                foreach (var s in p._itemSnap) if (s.Id > 0 && s.Count > 0 && !Untouchable(s.Id)) want.Add(s.Id);
                var pouch = PouchSpan(u, ItemPouchOff, ItemPouchSlots).ToArray();
                var held = Totals(pouch);
                int freed = 0;
                var inPouch = new HashSet<int>();
                foreach (var s in pouch)
                {
                    if (s.Id <= 0 || s.Count <= 0) continue;
                    inPouch.Add(s.Id);
                    if (Untouchable(s.Id) || want.Contains(s.Id)) continue;
                    if (BoxRoom(ItemBox(u), s.Id) >= held[s.Id]) freed++;
                }
                int refill = 0;
                if (p._config.Refill) foreach (var id in want) if (!inPouch.Contains(id) && BoxCount(u, Cat.Item, id) > 0) refill++;
                return freed > refill;
            }
            catch { return false; }
        }

        public static string ApiResetNow(bool quiet, string by)
        {
            try
            {
                var p = _live;
                if (p == null || !p.ApiReady) return null;
                return p.DoReset(quiet, string.IsNullOrEmpty(by) ? "api" : by);
            }
            catch (Exception e) { try { _live?.Error("api reset", e); } catch { } return null; }
        }

        // Sends the materials of the material pouch to the box (see "materials to the box" below). Returns "sent ...",
        // "log only: ..." (SendMaterialsLogOnly) or null when nothing was (or would be) sent.
        public static string ApiSendMaterials(bool quiet, string by)
        {
            try
            {
                var p = _live;
                if (p == null) return null;
                p.FollowQuest();   // this may come before the own OnUpdate of the frame
                return p.SendMaterialsNow(quiet, string.IsNullOrEmpty(by) ? "api" : by);
            }
            catch (Exception e) { try { _live?.Error("api materials", e); } catch { } return null; }
        }

        // ---------- materials to the box (SendMaterials) ----------
        // The material pouch: cUserData +0x38380, 24 slots of 16 bytes (vtable, id, count), kept packed by the game (when a
        // stack is used up, the later slots move down one). Its box section is BoxOf(Cat.Material), 1250 slots.
        // Item data (build 421810): [exe+0x5012000] -> +0xB8 number of entries, +0xC8 pointer array (8 bytes per id);
        // entry +0xC type (0 item, 1 material, 2 account item, 3 ammo, 4 decoration, 5 room decor), +0x12 carry limit
        // (signed byte), +0x18 flags (0x1 special pouch, 0x2 supply, 0x10 appraised at the end of the quest, 0x20 the
        // game never lets it leave the pouch; 0x2000 is set on dummies, "???" items and a few others).
        private const long MatPouchOff = 0x38380;
        private const int MatPouchSlots = 24;
        private const int MatPouchBytes = MatPouchSlots * 16;
        private const long RvaItemData = 0x5012000, RvaItemData2 = 0x5012008, RvaItemData3 = 0x5012060;
        // GiveItem(id, amount, where, int* status): where 0 = the pouch the item belongs in, anything else = the box
        // section it belongs in; a negative amount takes out. It returns the part of amount that was not done: for the
        // box what did not fit (all of it when there is no slot), for a removal from the pouch 0, or a negative number
        // when fewer were there. The pouch kind function: 0 item pouch, 1 ammo, 2 material pouch, 3 special pouch,
        // 4 tools, 6 decorations.
        private const long RvaGiveItem = 0x18951E0, RvaPouchKind = 0x1897610;
        // Globals that GiveItem and the pouch kind function use without a check; they must be set before a call. The pouch
        // branch also uses sPlayer (exe+0x500ECA0) without a check; Settled() requires the main player, which covers it.
        private const long RvaUserDataGlobal = 0x5013950, RvaGuiGlobal = 0x51C4640, RvaAreaGlobal = 0x51C42B8;
        private const string GiveItemPattern = "48 89 5C 24 08 48 89 6C 24 10 48 89 74 24 18 57 48 83 EC 20 49 8B F9 41 8B E8 8B F2 8B D9 81 F9 ?? ?? ?? ??";
        private static readonly byte[] PouchKindStart = { 0x40, 0x53, 0x48, 0x83, 0xEC, 0x20, 0x8B, 0xD9, 0x85, 0xC9, 0x74, 0x30, 0x83, 0xF9, 0xFF, 0x74, 0x2B, 0x48, 0x8B, 0x0D, 0xD8, 0xA9, 0x77, 0x03 };
        // cUserData +0x2691A0: a byte the game sets while it holds a copy of the pouches to give back at the end of the
        // quest (the quests with a fixed pouch).
        private const long PouchBackupFlagOff = 0x2691A0;
        // Quests that hand out a fixed pouch and give the old one back at their end: 50910 (Contract: Trouble in the
        // Ancient Forest), 66851 and 66852.
        private static readonly HashSet<int> NoMaterialQuests = new() { 50910, 66851, 66852 };
        // The appraisal items (flag 0x10) in the item data of build 421810, only for the check line in the own log.
        private static readonly int[] AppraisalIds = { 548, 549, 550, 551, 552, 553, 1409, 1410, 1411, 2688, 2689, 2692, 2693 };

        private long _exe;
        // 0 = not checked yet, 1 = checked and usable, -1 = off (_matOff says why).
        private int _matState;
        private string _matOff = "not checked yet (the item data was not loaded)";
        private bool _kindOk;                       // the pouch kind function has the expected start bytes
        private HashSet<int> _matKeep = new();

        // Outings: an outing starts when the stage number goes from a stage outside _out (FieldStages and the arenas of
        // ArenaKeyStages) to one inside it. Stage numbers below 0 (no area data) are not counted as a change.
        private int _realStage = -2;
        private int _outingNo;
        private double _outingAt = -1, _questAt = -1;
        private int _questIdIn = -1;                // the quest id of the last OnQuestEnter (at _questAt)
        private int _questOverOuting = -1;          // the outing in which a quest was over (see FollowQuest)

        private bool ItemDataReady() => _exe != 0 && ReadPtr(_exe + RvaItemData) != 0 && ReadPtr(_exe + RvaItemData2) != 0 && ReadPtr(_exe + RvaItemData3) != 0;

        // The size of cUserData from the game's type information; 0 when unknown. Kept once known (it is fixed for the
        // build).
        private static long _udSize;
        private static long UserDataSize()
        {
            if (_udSize > 0) return _udSize;
            try { long s = MtDti.Find("cUserData")?.Size ?? 0; if (s > 0) _udSize = s; return s; }
            catch { return 0; }
        }

        private static int QuestNow()
        {
            try { return Quest.CurrentQuestId; }
            catch { return -1; }
        }

        // The quest entered in this outing (OnQuestEnter after the outing started), or -1.
        private int OutingQuest() => _questAt >= _outingAt ? _questIdIn : -1;

        // The byte at cUserData +0x2691A0: -3 = no cUserData, -2 = cUserData smaller than expected (from the type
        // information), -1 = not readable, else the byte (0 = no pouch backup).
        private static int BackupFlag(long u)
        {
            if (u == 0) return -3;
            long size = UserDataSize();
            if (size < PouchBackupFlagOff + 1) return -2;
            return ReadByte(u + PouchBackupFlagOff, out var b) ? b : -1;
        }

        // Why not now when the quest hands out a fixed pouch, else null: questNow = SharpPluginLoader's current quest,
        // questOuting = the quest entered in this outing (-1 = none).
        private static string FixedQuestWhy(int questNow, int questOuting)
        {
            if (NoMaterialQuests.Contains(questNow)) return $"quest {questNow} hands out a fixed pouch";
            if (NoMaterialQuests.Contains(questOuting)) return $"quest {questOuting} hands out a fixed pouch";
            return null;
        }
        // The outing in which the pouch backup byte was seen non-zero in a stage of _out (-1 = none): the key, Ctrl + the key
        // and the Pickup All reset stay off for the rest of it (the game may give the own pouch back while the hunter is
        // still there, and the start contents may be the handed-out pouch), and no automatic put-back after it.
        private int _fixedOuting = -1;
        private int _flagLast = -9;
        private void PollBackupFlag(int f)
        {
            if (f != _flagLast)
            {
                Write($"pouch backup flag {(_flagLast == -9 ? "(first reading)" : _flagLast.ToString())} -> {f} in stage {_realStage} (outing {_outingNo})");
                _flagLast = f;
            }
            if (f <= 0 || !_out.Contains(_realStage)) return;
            if (_fixedOuting != _outingNo)
            {
                _fixedOuting = _outingNo;
                Write($"outing {_outingNo}: the game holds a pouch backup (byte {f}); the key stays off for the rest of this outing");
            }
            if (_config.AutoRestore) MarkBad($"the game held a pouch backup in stage {_realStage} (byte {f}: a fixed pouch)", "a quest with a fixed pouch");
        }
        // Why the pouch may not be put back (a quest with a fixed pouch), else null; brief = the short reason for the chat.
        // heldInOuting = the byte was seen non-zero earlier in this outing.
        internal static string FixedPouchWhy(int questNow, int questOuting, int flag, bool heldInOuting, out string brief)
        {
            brief = "a quest with a fixed pouch";
            string why = FixedQuestWhy(questNow, questOuting);
            if (why != null) return why;
            why = BackupFlagWhy(flag);
            if (why != null) { if (flag < 0) brief = "the save data could not be checked"; return why; }
            if (heldInOuting) return "the game held a pouch backup earlier in this outing";
            brief = null;
            return null;
        }
        // The same for the key, Ctrl + the key and the Pickup All reset, now.
        private string KeyFixedWhy(long u, out string brief) => FixedPouchWhy(QuestNow(), OutingQuest(), BackupFlag(u), _fixedOuting == _outingNo, out brief);
        // "3001" or "3000-3999" (spaces allowed, the two ends in either order) -> (lo, hi); bad = the entries that could not
        // be read. A null list reads as empty (the key then works in every arena quest).
        internal static List<(int lo, int hi)> ParseQuestRanges(List<string> spec, out List<string> bad)
        {
            var res = new List<(int lo, int hi)>();
            bad = new List<string>();
            foreach (var raw in spec ?? new List<string>())
            {
                string e = (raw ?? "").Trim();
                int dash = e.IndexOf('-', 1 < e.Length ? 1 : 0);
                string a = dash > 0 ? e.Substring(0, dash).Trim() : e, b = dash > 0 ? e.Substring(dash + 1).Trim() : e;
                if (int.TryParse(a, out int x) && int.TryParse(b, out int y) && x >= 0 && y >= 0)
                    res.Add(x <= y ? (x, y) : (y, x));
                else bad.Add($"\"{raw}\"");
            }
            return res;
        }
        internal static bool InRanges(List<(int lo, int hi)> r, int id) => r.Any(t => id >= t.lo && id <= t.hi);

        private string NotNowText(string brief) => (_config.MessageNotNow ?? "").Replace("{why}", brief ?? "");
        // Why the key does not work now in an arena, else null; brief = the short reason for MessageNotNow. questIn = the
        // quest entered in this outing (-1 = none), questNow = SharpPluginLoader's current quest, questAllowed = questIn
        // is not in ArenaKeyBlockedQuests, remembered = the start contents were remembered on the way into this outing.
        internal static string ArenaKeyWhy(int questIn, int questNow, bool questAllowed, bool remembered, out string brief)
        {
            brief = null;
            if (questIn < 0) { brief = "the quest has not started yet"; return "no quest entered in this outing yet"; }
            if (!questAllowed) { brief = "a quest with fixed equipment"; return $"quest {questIn} of this outing is in ArenaKeyBlockedQuests"; }
            if (questNow >= 0 && questNow != questIn) { brief = "the quest is not known"; return $"the current quest {questNow} is not the quest {questIn} of this outing"; }
            if (!remembered) { brief = "the starting contents of this arena quest are not known"; return "the start contents were not remembered in this outing"; }
            return null;
        }
        // Why not now from the pouch backup byte (BackupFlag), else null.
        private static string BackupFlagWhy(int flag) => flag switch
        {
            0 => null,
            -3 => "no save data",
            -2 => "the save data object is smaller than expected",
            -1 => "the pouch backup flag is not readable",
            _ => $"the game holds a pouch backup (a quest with a fixed pouch; byte {flag})",
        };

        // ---------- materials to the box on its own (SendMaterialsAtFreeSlots) ----------
        private const long RvaPad = 0x51C4558, RvaReplaceVtbl = 0x347AE98;
        // The game code the replace-window check relies on (where GiveItem finds the window, and its open test).
        private static readonly (string name, long rva, byte[] bytes)[] GuiAnchors =
        {
            ("GiveItem: find uGUIItemReplace in sGui +0x278 / +0x268", 0x1894D20, HexBytes("48 8B 87 78 02 00 00 8B CB 48 8B 34 C8 48 8B CE 48 8B 06 FF 50 20 8B 0D 48 63 79 03 39")),
            ("uGUIItemReplace: open test +0x2298 & 0x80000011", 0x1895195, HexBytes("F7 83 98 22 00 00 11 00 00 80 75 19 33 D2 48 8B")),
        };
        private static byte[] HexBytes(string t) => t.Split(' ').Select(x => Convert.ToByte(x, 16)).ToArray();
        private int _guiState;   // 0 not checked, 1 the replace-window check works, -1 it does not (then never on its own)
        private double _matAutoNext, _gameBusyAt = -100, _matAutoSameUntil, _guiClearAt = -1, _guiLookAt = -100;
        private string _matAutoWhy, _matAutoSame;
        private readonly byte[] _busyBuf = new byte[20];

        // Every frame while the feature can work: the game's own pickup (player +0x7B70, five ints, 2 = running;
        // unreadable counts as running) is noted, so that nothing is sent in the 2 s after it.
        private void GameBusyFrame(double now)
        {
            if (_matState != 1 || !_field.Contains(_realStage)) return;
            if (!_config.MakeRoomForPickups && (_config.SendMaterialsAtFreeSlots <= 0 || !_config.SendMaterials)) return;
            long pl = PlayerPtr();
            if (pl == 0) return;
            if (!TryRead(pl + 0x7B70, _busyBuf)) { _gameBusyAt = now; return; }
            for (int k = 0; k < 5; k++) if (BitConverter.ToInt32(_busyBuf, k * 4) == 2) { _gameBusyAt = now; return; }
        }

        // The game's window to give up or replace an item (uGUIItemReplace). Its confirm removes whatever is in the chosen
        // slot at that moment, and a send packs the pouch again, so nothing is sent while it is open or about to open.
        // Found the way the game finds it (sGui +0x268 count, +0x278 list), open test +0x2298 & 0x80000011. null = closed.
        private string ReplaceWindowState()
        {
            long sg = ReadPtr(_exe + RvaGuiGlobal);
            if (sg == 0) return "no sGui";
            if (!ReadInt(sg + 0x268, out int n) || n < 0 || n > 4096) return "the GUI list is not readable";
            long list = ReadPtr(sg + 0x278);
            if (n > 0 && list == 0) return "the GUI list is not readable";
            for (int i = 0; i < n; i++)
            {
                long g = ReadPtr(list + 8L * i);
                if (g == 0 || ReadPtr(g) != _exe + RvaReplaceVtbl) continue;
                if (!ReadInt(g + 0x2298, out int fl)) return "the replace window is not readable";
                return ((uint)fl & 0x80000011u) == 0 ? null : $"the replace-an-item window is open or pending (0x{(uint)fl:X})";
            }
            return null;
        }

        // The window must be seen closed at two polls in a row. null = closed long enough.
        private string WindowWhy(double now)
        {
            string gui = ReplaceWindowState();
            bool gap = now - _guiLookAt > 0.4;   // the window was not looked at in the poll before: count this as the first look
            _guiLookAt = now;
            if (gui != null) _guiClearAt = -1;
            else if (_guiClearAt < 0 || gap) { _guiClearAt = now; gui = "the replace window was closed only at this check (seen again first)"; }
            else if (now - _guiClearAt < 0.2) gui = "the replace window was closed only a moment ago";
            return gui;
        }

        // Does a menu (or the like) lock the input? null = the pad object cannot be read.
        private bool? InputLocked()
        {
            long pad = ReadPtr(_exe + RvaPad);
            if (pad == 0 || !ReadInt(pad + 0xE68, out int a) || !ReadInt(pad + 0xE88, out int b)) return null;
            return (a & 2) != 0 || (b & 2) != 0;
        }

        // Why the player is busy now (a menu locks the input, the game's own pickup runs or ran in the last 2 s), else null.
        private string PlayerBusyWhy(double now)
        {
            bool? locked = InputLocked();
            if (locked == null) return "the pad object is not readable";
            if (locked == true) return "input locked (menu?)";
            if (PlayerPtr() == 0) return "no player";
            GameBusyFrame(now);
            if (now - _gameBusyAt < 2.0) return "the game's own pickup is running or just ran";
            return null;
        }

        // Once per game start: the game code the replace-window check relies on must be as expected, else the sending on
        // its own stays off (one line in the SharpPluginLoader log; the calls from Pickup All still work).
        private void GuiCheck()
        {
            if (_guiState != 0) return;
            foreach (var (name, rva, bytes) in GuiAnchors)
            {
                var got = new byte[bytes.Length];
                if (!TryRead(_exe + rva, got) || !got.AsSpan().SequenceEqual(bytes))
                {
                    GuiOff($"{name} at exe+0x{rva:X} is not as expected");
                    return;
                }
            }
            long vt = ReadPtr(_exe + RvaReplaceVtbl);
            if (vt < _exe || vt > _exe + 0x8000000) { GuiOff("the replace window vtable is not as expected"); return; }
            _guiState = 1;
        }
        private void GuiOff(string why)
        {
            _guiState = -1;
            Write($"materials on its own and room for pickups: OFF for this game start ({why}); the calls from Pickup All still work");
            try { Log.Warn($"[PouchResetKey] materials on its own and room for pickups are off until the game is restarted ({why}); the calls from Pickup All still work"); } catch { }
        }

        // A count from which one more pickup may not fit: a fifth of the limit or less is left (99: from 80, 10: from 8,
        // under 5: the limit itself).
        internal static bool NearLimit(int count, int limit) => limit > 0 && count >= limit - limit / 5;

        // The first material that may go to the box and is near its carry limit ("id count/limit"), or null.
        private string MatNearLimit(Item[] pouch)
        {
            foreach (var s in pouch)
            {
                if (s.Id <= 0 || !NearLimit(s.Count, ItemLimit(s.Id))) continue;
                var (kind, type, flags) = MatKindTypeFlags(s.Id);
                if (MatSkipWhy(s.Id, s.Count, kind, type, flags, pouch.Count(x => x.Id == s.Id) > 1, _matKeep) == null) return $"{s.Id} {s.Count}/{ItemLimit(s.Id)}";
            }
            return null;
        }

        // Every 0.25 s poll in a field stage: when the material pouch has SendMaterialsAtFreeSlots free slots or fewer or
        // a material that may go is near its carry limit, send the materials as a call from Pickup All would. "Not now" is tried again at the next poll (one log line per
        // new reason). The replace window must be seen closed at two polls in a row. When nothing could go, nothing is
        // tried again for 60 s unless another kind comes into the pouch or the hunter leaves the field. After a send, 3 s;
        // after "log only", 30 s.
        private void MatAuto(double now)
        {
            int at = _config.SendMaterialsAtFreeSlots;
            if (at <= 0 || !_config.SendMaterials || _matState != 1 || now < _matAutoNext) return;
            GuiCheck();
            if (_guiState != 1) return;
            if (!_field.Contains(_stage) || _stage == 201 || _stage == 202 || _stage != _realStage || !Settled())
            { _matAutoSame = null; _matAutoWhy = null; _guiClearAt = -1; return; }
            var pouch = ReadMatPouch(UserDataPtr(), out _);
            if (pouch == null) return;
            int free = 0;
            foreach (var it in pouch) if (it.Id == 0) free++;
            string near = free > at ? MatNearLimit(pouch) : null;
            if (free > at && near == null) { _matAutoSame = null; _matAutoWhy = null; return; }
            string trigger = near == null ? $"{free} free slot(s)" : $"{near} near its carry limit";
            // the kinds only (not the counts): a count that grows does not make a kept item sendable
            string key = _stage + ":" + string.Join(",", pouch.Where(it => it.Id != 0).Select(it => it.Id).OrderBy(i => i));
            if (key == _matAutoSame && now < _matAutoSameUntil) return;
            string why = WindowWhy(now) ?? PlayerBusyWhy(now) ?? MatNotNow(out _, QuestNow());
            if (why != null)
            {
                if (why != _matAutoWhy) { _matAutoWhy = why; Write($"MATERIALS on its own ({trigger}): not now: {why}"); }
                return;
            }
            _matAutoWhy = null;
            bool logOnly = _config.SendMaterialsLogOnly;
            string r = SendMaterialsNow(logOnly, $"PouchResetKey itself, {trigger}");
            if (r == null || logOnly) { _matAutoSame = key; _matAutoSameUntil = now + (logOnly ? 30 : 60); }
            if (logOnly) _matAutoNext = now + 30;
            else if (r != null && r.StartsWith("sent ", StringComparison.Ordinal)) _matAutoNext = now + 3;
        }

        private static string Hex(long v) => v < 0 ? "?" : "0x" + v.ToString("X");

        // Run once, when SendMaterials or MakeRoomForPickups is on and the item data is loaded: the checks that must pass before anything is
        // sent. Any failure turns the feature off for this game start, with one line in the SharpPluginLoader log.
        private void MatSetup()
        {
            if (_matState != 0) return;
            if (!_memOk || _exe == 0) { MatOff("the exe is not build 421810"); return; }
            if (!ItemDataReady()) return;   // not loaded yet: again at the next poll
            long tbl = ReadPtr(_exe + RvaItemData);
            if (!ReadInt(tbl + 0xB8, out int n) || n < 1000 || n > 10000) return;
            var probs = new List<string>();
            var kb = new byte[PouchKindStart.Length];
            _kindOk = TryRead(_exe + RvaPouchKind, kb) && kb.AsSpan().SequenceEqual(PouchKindStart);
            if (!_kindOk) probs.Add("the start bytes of the pouch kind function differ");
            string give;
            try
            {
                var sw = Stopwatch.StartNew();
                var hits = SharpPluginLoader.Core.Memory.PatternScanner.Scan(GiveItemPattern);
                give = $"GiveItem pattern: {hits.Count} hit(s){(hits.Count > 0 ? $", first at +0x{(long)hits[0] - _exe:X}" : "")} ({sw.ElapsedMilliseconds} ms)";
                if (hits.Count != 1 || (long)hits[0] != _exe + RvaGiveItem) probs.Add(give + $", expected exactly one at +0x{RvaGiveItem:X}");
            }
            catch (Exception e) { give = "GiveItem pattern not scanned"; probs.Add($"the GiveItem pattern scan failed: {e.Message}"); }
            string flags = MatFlagsCheck(tbl, n, probs);
            if (probs.Count == 0)
            {
                _matState = 1;
                _matOff = null;
                Write($"materials to the box: checks passed ({give}; {flags}); {(!_config.SendMaterials ? "only for the room for pickups" : _config.SendMaterialsLogOnly ? "log only" : "materials are moved")}");
            }
            else MatOff($"{string.Join("; ", probs)} ({give}; {flags})");
        }

        // Turns the materials to the box off until the game is restarted, with one line in the SharpPluginLoader log.
        private void MatOff(string why)
        {
            _matState = -1;
            _matOff = why;
            Write($"materials to the box and room for pickups: OFF: {why}");
            try { Log.Warn($"[PouchResetKey] materials to the box and room for pickups are off until the game is restarted: {why}"); } catch { }
        }

        // The flags field (+0x18) is taken as right only when the ids with flag 0x2 are exactly SupplyIds and the ids
        // with flag 0x20 exactly FixedIds (both lists were made from that field of the game's item data).
        private string MatFlagsCheck(long tbl, int n, List<string> probs)
        {
            long arr = ReadPtr(tbl + 0xC8);
            var ptrs = new byte[n * 8];
            if (arr == 0 || !TryRead(arr, ptrs)) { probs.Add("the item data pointer array is not readable"); return "flags not checked"; }
            var f2 = new HashSet<int>();
            var f20 = new HashSet<int>();
            var f10 = new List<int>();
            int unread = 0, type2 = 0;
            var e = new byte[0x1C];
            for (int id = 0; id < n; id++)
            {
                long p = BitConverter.ToInt64(ptrs, id * 8);
                if (p == 0 || !TryRead(p, e)) { unread++; continue; }
                uint fl = BitConverter.ToUInt32(e, 0x18);
                if ((fl & 0x2) != 0) f2.Add(id);
                if ((fl & 0x20) != 0) f20.Add(id);
                if ((fl & 0x10) != 0) f10.Add(id);
                if (BitConverter.ToInt32(e, 0xC) == 2) type2++;
            }
            static string Diff(HashSet<int> found, HashSet<int> list) =>
                $"not in the list: [{string.Join(",", found.Except(list).OrderBy(i => i).Take(12))}], missing: [{string.Join(",", list.Except(found).OrderBy(i => i).Take(12))}]";
            bool supplyOk = f2.SetEquals(SupplyIds), fixedOk = f20.SetEquals(FixedIds);
            if (!supplyOk) probs.Add($"flag 0x2 at item data +0x18 does not match SupplyIds ({Diff(f2, SupplyIds)})");
            if (!fixedOk) probs.Add($"flag 0x20 at item data +0x18 does not match FixedIds ({Diff(f20, FixedIds)})");
            bool appOk = f10.Count == AppraisalIds.Length && AppraisalIds.All(f10.Contains);
            return $"item data: {n} entries, {unread} not readable; flags at +0x18: 0x2 on {f2.Count} ids ({(supplyOk ? "= SupplyIds" : "DIFFERS")}), " +
                   $"0x20 on {f20.Count} ids ({(fixedOk ? "= FixedIds" : "DIFFERS")}), 0x10 on [{string.Join(",", f10)}]{(appOk ? "" : " (not the 13 known ones)")}; type 2 on {type2} ids";
        }

        // Pouch kind, item type and flags of id. type and flags are -1 when the item data cannot be read; kind is -1 when
        // the pouch kind function cannot be used. Game thread only (the kind is the game's own).
        private unsafe (int kind, int type, long flags) MatKindTypeFlags(int id)
        {
            int type = -1;
            long flags = -1;
            long tbl = _exe == 0 ? 0 : ReadPtr(_exe + RvaItemData);
            if (tbl != 0 && id > 0 && ReadInt(tbl + 0xB8, out int n) && id < n)
            {
                long arr = ReadPtr(tbl + 0xC8);
                long e = arr == 0 ? 0 : ReadPtr(arr + id * 8L);
                var b = new byte[0x1C];
                if (e != 0 && TryRead(e, b)) { type = BitConverter.ToInt32(b, 0xC); flags = BitConverter.ToUInt32(b, 0x18); }
            }
            int kind = -1;
            if (_kindOk && id > 0 && ItemDataReady()) kind = ((delegate* unmanaged<int, int>)(_exe + RvaPouchKind))(id);
            return (kind, type, flags);
        }

        // The carry limit of id (item data +0x12, a signed byte), -1 when it cannot be read. Kept once read (fixed data).
        private readonly Dictionary<int, int> _limits = new();
        private int ItemLimit(int id)
        {
            if (_limits.TryGetValue(id, out int v)) return v;
            long tbl = _exe == 0 ? 0 : ReadPtr(_exe + RvaItemData);
            if (tbl == 0 || id <= 0 || !ReadInt(tbl + 0xB8, out int n) || id >= n) return -1;
            long arr = ReadPtr(tbl + 0xC8), e = arr == 0 ? 0 : ReadPtr(arr + id * 8L);
            if (e == 0 || !ReadByte(e + 0x12, out byte b)) return -1;
            return _limits[id] = (sbyte)b;
        }

        // The game's GiveItem (game thread only; MatNotNow checked the build, the pattern and the globals it uses).
        private unsafe int GiveLive(int id, int amount, int where) => ((delegate* unmanaged<int, int, int, nint, int>)(_exe + RvaGiveItem))(id, amount, where, 0);

        // A material pouch read as slots: null (why) unless every slot has the same non-zero vtable and ids and counts are
        // in range, as LayoutOk asks of the other pouches.
        private static string MatSlotsBad(Item[] s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i].Vtable == IntPtr.Zero || s[i].Vtable != s[0].Vtable) return $"material pouch [{i}] vtable 0x{(long)s[i].Vtable:X}";
                if (s[i].Id < 0 || s[i].Id > 10000 || s[i].Count < 0 || s[i].Count > BoxMax) return $"material pouch [{i}] id {s[i].Id} count {s[i].Count}";
            }
            return null;
        }
        private static Item[] ReadMatPouch(long ud, out string why)
        {
            var buf = new byte[MatPouchBytes];
            if (ud == 0 || !TryRead(ud + MatPouchOff, buf)) { why = "the material pouch is not readable"; return null; }
            var s = MemoryMarshal.Cast<byte, Item>(buf).ToArray();
            why = MatSlotsBad(s);
            return why == null ? s : null;
        }
        private static Item[] ReadMatBox(long ud, out string why)
        {
            var (off, n) = BoxOf(Cat.Material);
            var buf = new byte[n * 16];
            if (ud == 0 || !TryRead(ud + off, buf)) { why = "the material box section is not readable"; return null; }
            var s = MemoryMarshal.Cast<byte, Item>(buf).ToArray();
            for (int i = 0; i < n; i++)
                if (s[i].Id < 0 || s[i].Id > 10000 || s[i].Count < 0 || s[i].Count > BoxMax) { why = $"box Material[{i}] id {s[i].Id} count {s[i].Count}"; return null; }
            why = null;
            return s;
        }
        // Count of id in the first box slot that holds it (as the game finds it), 0 when none.
        private static int FirstCount(Item[] box, int id)
        {
            foreach (var s in box) if (s.Id == id) return s.Count;
            return 0;
        }

        // Why a material-pouch slot is not sent to the box, or null when it may be sent: kind = the game's pouch kind of
        // the id, type = item data +0xC, flags = item data +0x18 (type or flags -1 = the item data could not be read),
        // dup = the id is in more than one slot. The reasons are short; they go into the result
        // ("kept [1409 appraisal, 494 keep list]").
        private static string MatSkipWhy(int id, int count, int kind, int type, long flags, bool dup, ICollection<int> keep)
        {
            if (id <= 0 || count <= 0) return "empty";
            if (type < 0 || flags < 0) return "unreadable";
            if (kind != 2) return $"kind {kind}";
            if (type == 2) return "account item";
            if (type != 1) return $"type {type}";
            if ((flags & 0x10) != 0) return "appraisal";
            if ((flags & 0x23) != 0) return $"flags 0x{flags:X}";
            if ((flags & 0x2000) != 0) return "flag 0x2000";
            if (Untouchable(id)) return "supply or fixed";
            if (keep != null && keep.Contains(id)) return "keep list";
            if (dup) return "duplicate";
            return null;
        }

        // What the move loop needs: the live game for a real send, a copy (MatSim) for the log-only run.
        private sealed class MatWorld
        {
            public Func<Item[]> Read;                                   // the material slots now; null = not readable
            public Func<int, int, int, int> Give;                       // GiveItem(id, amount, where): the part not done
            public Func<int, int> BoxCount;                             // count of id in the material box section
            public Func<int, (int kind, int type, long flags)> Info;   // as MatKindTypeFlags
        }
        private sealed class MatRun
        {
            public int Kinds, Items;                         // kinds and items that went to the box
            public readonly List<string> Kept = new();       // "id reason", for the result
            public readonly List<string> Lines = new();      // the details, for the own log
            public string Stop;                              // why it stopped early (an answer outside the rules); null = normal end
        }

        // Sends every material that may go, one id at a time: first into the box (GiveItem where 1), then out of the pouch
        // by what the box took (where 0); when the pouch gave fewer, that part is taken back out of the box. The slots are
        // read again from the start after every move (the pouch packs itself), and every move is checked against the
        // counts read before it. It stops at the first answer that does not fit the game's rules.
        private static MatRun MoveMaterials(MatWorld w, ICollection<int> keep)
        {
            var r = new MatRun();
            var done = new HashSet<int>();
            for (int round = 0; round <= MatPouchSlots; round++)
            {
                var slots = w.Read();
                if (slots == null) { r.Stop = "the material pouch could not be read again"; break; }
                var inSlots = new Dictionary<int, int>();
                foreach (var s in slots) if (s.Id > 0) inSlots[s.Id] = (inSlots.TryGetValue(s.Id, out var k) ? k : 0) + 1;
                int id = 0, n = 0;
                foreach (var s in slots)
                {
                    if (s.Id <= 0 || done.Contains(s.Id)) continue;
                    done.Add(s.Id);
                    var (kind, type, flags) = w.Info(s.Id);
                    string why = MatSkipWhy(s.Id, s.Count, kind, type, flags, inSlots[s.Id] > 1, keep);
                    if (why != null)
                    {
                        r.Kept.Add($"{s.Id} {why}");
                        r.Lines.Add($"kept {s.Id}x{s.Count} (kind {kind}, type {type}, flags {Hex(flags)}): {why}");
                        continue;
                    }
                    id = s.Id;
                    n = s.Count;
                    break;
                }
                if (id == 0) break;

                int boxBefore = w.BoxCount(id);
                int left = w.Give(id, n, 1);
                if (left < 0 || left > n) { r.Stop = $"the box answered {left} for {id}x{n}"; break; }
                int moved = n - left;
                if (moved == 0)
                {
                    r.Kept.Add($"{id} box full");
                    r.Lines.Add($"kept {id}x{n}: the box took none (box count {boxBefore})");
                    continue;
                }
                // the box must show what it says it took before anything leaves the pouch
                int boxMid = w.BoxCount(id);
                if (boxMid != boxBefore + moved)
                {
                    r.Stop = $"the box count of {id} is {boxMid} after the box took {moved} (expected {boxBefore + moved}); the pouch was not touched";
                    break;
                }
                int u = w.Give(id, -moved, 0);
                string undo = "";
                if (u < -moved || u > 0) { r.Stop = $"the pouch answered {u} when {moved} of {id} were taken out (they are in the box)"; }
                else if (u < 0)
                {
                    int back = w.Give(id, u, 1);
                    undo = $"; the pouch gave only {moved + u}, so {-u} were taken back out of the box (answer {back})";
                    if (back != 0) r.Stop = $"taking {-u} of {id} back out of the box answered {back}";
                    moved += u;
                }
                // the check against the counts before the move
                var after = w.Read();
                int pouchNow = after == null ? -1 : after.Where(s => s.Id == id).Sum(s => s.Count);
                int boxNow = w.BoxCount(id);
                r.Lines.Add($"{id}x{n} -> box {moved}{(left > 0 ? $" ({left} did not fit)" : "")}{undo}; pouch now {pouchNow}, box {boxBefore} -> {boxNow}");
                if (r.Stop == null && pouchNow > n - moved && pouchNow <= n && boxNow == boxBefore + moved)
                {
                    // the pouch kept more than its answer said: take that many back out of the box, so nothing is doubled
                    int extra = pouchNow - (n - moved);
                    int back = w.Give(id, -extra, 1);
                    moved -= extra;
                    r.Stop = $"the pouch of {id} still held {extra} more than its answer ({u}) said; they were taken back out of the box (answer {back})";
                    r.Lines.Add($"{r.Stop}; box now {w.BoxCount(id)}");
                }
                else if (r.Stop == null && (pouchNow != n - moved || boxNow != boxBefore + moved))
                    r.Stop = $"check failed for {id}: pouch {pouchNow} (expected {n - moved}), box {boxNow} (expected {boxBefore + moved})";
                if (moved > 0) { r.Kinds++; r.Items += moved; }
                if (left > 0) r.Kept.Add($"{id} box full ({left} left)");
                else if (moved < n) r.Kept.Add($"{id} pouch short ({n - moved} left)");
                if (r.Stop != null) break;
            }
            return r;
        }

        // A copy of the material pouch and the material box section that answers GiveItem as the game does for materials
        // (for SendMaterialsLogOnly): the box takes up to 9999 per slot, a new id goes to the first empty slot, nothing
        // when there is no slot; a removal from the pouch uses the last slot with the id, and a used-up stack moves the
        // later slots down one. (Adding to the pouch is never needed here and does nothing.)
        private sealed class MatSim
        {
            public readonly Item[] Pouch, Box;
            public MatSim(Item[] pouch, Item[] box) { Pouch = (Item[])pouch.Clone(); Box = (Item[])box.Clone(); }
            public Item[] Read() => (Item[])Pouch.Clone();
            public int Count(int id) => FirstCount(Box, id);
            public int Give(int id, int amount, int where)
            {
                if (id <= 0 || amount == 0) return amount;
                if (where != 0)
                {
                    int i = Array.FindIndex(Box, s => s.Id == id);
                    if (i >= 0)
                    {
                        int now = Box[i].Count + amount;
                        if (now < 0) { Box[i].Count = 0; Box[i].Id = 0; return now; }
                        if (now > BoxMax) { Box[i].Count = BoxMax; return now - BoxMax; }
                        Box[i].Count = now;
                        if (now == 0) Box[i].Id = 0;
                        return 0;
                    }
                    if (amount < 0) return amount;
                    int e = Array.FindIndex(Box, s => s.Id == 0);
                    if (e < 0) return amount;
                    Box[e].Id = id;
                    Box[e].Count = Math.Min(amount, BoxMax);
                    return amount - Box[e].Count;
                }
                if (amount > 0) return amount;
                int last = Array.FindLastIndex(Pouch, s => s.Id == id);
                if (last < 0) return amount;
                int c = Pouch[last].Count;
                if (-amount < c) { Pouch[last].Count = c + amount; return 0; }
                int j = last;
                for (; j < Pouch.Length - 1 && Pouch[j + 1].Id != 0; j++) Pouch[j] = Pouch[j + 1];
                Pouch[j].Id = 0;
                Pouch[j].Count = 0;
                return c + amount;
            }
        }

        // null when materials may be sent now, else why not; u = the checked cUserData.
        private string MatNotNow(out long u, int quest)
        {
            u = 0;
            if (_config == null || !_config.Enabled || !_memOk) return "the plugin is off or the exe is not build 421810";
            if (!_config.SendMaterials) return "SendMaterials is off";
            return MoveNotNow(out u, quest);
        }

        // The checks shared with the room for pickups.
        private string MoveNotNow(out long u, int quest)
        {
            u = 0;
            if (_matState != 1) return $"not usable ({_matOff})";
            // 1.2.0: the arenas of ArenaKeyStages count too (only reached from Pickup All: the own check MatAuto stays in the
            // field stages), for a quest entered in this outing that is not in ArenaKeyBlockedQuests
            bool arenaStage = _stage == 201 || _stage == 202 || (!_field.Contains(_stage) && _arenaKey.Contains(_stage));
            if (arenaStage)
            {
                if (!_arenaKey.Contains(_stage)) return $"stage {_stage} is not a field stage (an arena not in ArenaKeyStages)";
                int questIn = OutingQuest();
                if (questIn < 0) return $"arena stage {_stage}: no quest entered in this outing yet";
                if (InRanges(_arenaBlocked, questIn)) return $"arena stage {_stage}: quest {questIn} is in ArenaKeyBlockedQuests";
                if (quest >= 0 && quest != questIn) return $"arena stage {_stage}: the current quest {quest} is not the quest {questIn} of this outing";
                // the game backs up the material pouch too for a fixed pouch and puts it back at the quest end
                if (_fixedOuting == _outingNo) return $"arena stage {_stage}: a pouch backup was seen earlier in this outing";
            }
            else if (!_field.Contains(_stage)) return $"stage {_stage} is not a field stage";
            if (!Settled()) return "not settled yet (loading?)";
            long a = AreaPtr();
            if (a == 0 || !ReadInt(a + 0xD328, out var st) || st != _stage) return "the stage number changed";
            if (!ReadByte(a + 0xD330, out var pending) || pending != 0) return "a stage change is pending";
            if (_questOverOuting == _outingNo) return "a quest ended in this outing";
            if (Now - _loadedAt < _config.SettleSeconds) return "the stage was loaded again a moment ago";
            string fixedQuest = FixedQuestWhy(quest, OutingQuest());
            if (fixedQuest != null) return fixedQuest;
            if (SaveBusy()) return "the game is writing the save data";
            if (ReadPtr(_exe + RvaUserDataGlobal) == 0 || ReadPtr(_exe + RvaGuiGlobal) == 0 || ReadPtr(_exe + RvaAreaGlobal) == 0 || !ItemDataReady())
                return "the game objects GiveItem uses are not all there";
            u = UserDataPtr();
            if (!LayoutOk(u, out var bad)) return bad;
            return BackupFlagWhy(BackupFlag(u));
        }

        private static string DescribeMat(Item[] pouch, Item[] box)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < pouch.Length; i++)
                if (pouch[i].Id != 0) sb.Append($" [{i}]{pouch[i].Id}x{pouch[i].Count}{(box != null ? $" (box {FirstCount(box, pouch[i].Id)})" : "")}");
            return sb.Length == 0 ? " (empty)" : sb.ToString();
        }

        private string SendMaterialsNow(bool quiet, string by)
        {
            int quest = QuestNow();
            string why = MatNotNow(out long u, quest);
            if (why != null) { Write($"MATERIALS by {by}: {why}; nothing done"); return null; }
            var pouch = ReadMatPouch(u, out var bad);
            var box = pouch == null ? null : ReadMatBox(u, out bad);
            if (pouch == null || box == null) { Write($"MATERIALS by {by}: {bad}; nothing done"); return null; }
            bool test = _config.SendMaterialsLogOnly;
            string tag = test ? "MATERIALS (log only)" : "MATERIALS";
            Write($"{tag} by {by}, stage {_stage}, quest {quest}, action {ActionText()}, keep [{string.Join(",", _matKeep.OrderBy(i => i))}]: before{DescribeMat(pouch, box)}");
            MatRun r;
            Item[] afterPouch, afterBox;
            if (test)
            {
                // on a copy: nothing in the game changes
                var sim = new MatSim(pouch, box);
                r = MoveMaterials(new MatWorld { Read = sim.Read, Give = sim.Give, BoxCount = sim.Count, Info = MatKindTypeFlags }, _matKeep);
                afterPouch = sim.Pouch;
                afterBox = sim.Box;
            }
            else
            {
                r = MoveMaterials(new MatWorld { Read = () => ReadMatPouch(u, out _), Give = GiveLive, BoxCount = id => BoxCount(u, Cat.Material, id), Info = MatKindTypeFlags }, _matKeep);
                afterPouch = ReadMatPouch(u, out _);
                afterBox = ReadMatBox(u, out _);
            }
            foreach (var l in r.Lines) Write($"{tag}: {l}");
            if (afterPouch != null) Write($"{tag}: after{DescribeMat(afterPouch, afterBox)}");
            string kept = string.Join(", ", r.Kept);
            if (r.Stop != null)
            {
                Write($"{tag} by {by}: stopped: {r.Stop}");
                if (!test) MatOff($"stopped after an answer of the game outside the rules: {r.Stop}");
            }
            if (r.Kinds == 0)
            {
                Write($"{tag} by {by}: nothing {(test ? "would be" : "was")} sent; kept [{kept}]");
                return null;
            }
            string res = $"{(test ? "log only: would send" : "sent")} {r.Kinds} kinds ({r.Items} items) to the box; kept [{kept}]" +
                         (r.Stop != null ? $"; stopped: {r.Stop}" : "");
            Write($"{tag} by {by}, stage {_stage}: {res}");
            if (!quiet && _config.SendMaterialsChat)
                ChatRaw(test ? $"[Pouch] Log only: would send {r.Kinds} kinds of materials to the box."
                             : (_config.MessageMaterials ?? "").Replace("{kinds}", r.Kinds.ToString()));
            return res;
        }

        // ---------- the quest, for the materials and the room for pickups (reads only) ----------
        // Followed once per frame by the game's own numbers, not by the quest events of SharpPluginLoader: of a goal or a failure it tells only
        // online, and it tells of everything just before the game changes its numbers.
        //   sQuest +0x54, the state: 0 none, 1 accepted, 2 running, 3 and 4 goal reached, 5 failed, 6 abandoned, 7 returned from
        //   sQuest +0x38, the phase: 2 running, 4 the count-down after the end, more than 4 the results
        // After the goal both go on until the results begin, alone and online. A failure, giving up, returning and leaving stop them at once.
        // Then nothing is sent for the rest of the outing, with one exception: after a quest that reached its goal they go on with a new quest in
        // the same field stage, or when that stage is loaded again without a quest (the hunter stayed there). Not after the other ends: the
        // game takes the box back to the departure when a quest is given up, and it is not known when it does that.
        private const long RvaQuest = 0x500ED30;
        private int _questState = -1, _questId = -1;   // as in the last frame, -1 = not read yet
        private bool _goal;                            // the last quest reached its goal in this outing
        private bool _loadsAgain;                      // the same stage is loaded again after it
        private double _loadedAt = -100;               // when that was last seen, or when the new quest began

        // Also while the plugin is off.
        private void FollowQuest()
        {
            long q = _exe == 0 ? 0 : ReadPtr(_exe + RvaQuest);
            if (q == 0 || !ReadInt(q + 0x54, out int state) || !ReadInt(q + 0x38, out int phase) || !ReadInt(q + 0x4C, out int id)) return;
            if (state >= 0 && state <= 7 && (state == 0 || id != -1))   // (a state without a number: the game is accepting the quest just now)
            {
                bool left = _questState >= 2 && (state < 2 || id != _questId);
                bool entered = state >= 2 && _questState >= 0 && (left || _questState < 2 || (state == 2 && _questState > 2));
                bool ended = state > 2 && (entered || _questState == 2);
                if (left) QuestOver($"quest {_questId} is left");
                if (entered)
                {
                    if (MayGoOn()) GoOn($"quest {id} begins");
                    _goal = false;
                }
                if (ended && state <= 4)
                {
                    _goal = _questOverOuting != _outingNo;
                    Write($"quest {id}: goal reached in stage {_realStage} (outing {_outingNo})");
                }
                else if (ended)
                {
                    _goal = false;
                    QuestOver($"quest {id} {(state == 5 ? "failed" : state == 6 ? "is abandoned" : "is returned from")}");
                }
                _questState = state;
                _questId = id;
            }
            if (state > 2 && phase > 4 && _questOverOuting != _outingNo) QuestOver($"the results of quest {id} begin");

            if (!MayGoOn() && !_loadsAgain) return;
            double now = Now;
            bool loads = SameStageLoads();
            if (loads && state < 2 && MayGoOn())
            {
                _loadsAgain = true;
                GoOn("the stage is loaded again after the quest");
            }
            if (loads && _loadsAgain) _loadedAt = now;   // SettleSeconds count from the end of the loading
            else if (now - _loadedAt >= _config.SettleSeconds) _loadsAgain = false;
        }

        // No materials and no room for pickups for the rest of the outing (the arenas too: materials may go there).
        private void QuestOver(string why)
        {
            if (!_out.Contains(_realStage)) return;
            _questOverOuting = _outingNo;
            Write($"{why} in stage {_realStage} (outing {_outingNo}): no materials and no room for pickups from now on");
        }

        private bool MayGoOn() => _questOverOuting == _outingNo && _goal && _field.Contains(_realStage) && _realStage != 201 && _realStage != 202;
        private void GoOn(string why)
        {
            _questOverOuting = -1;
            _loadedAt = Now;
            Write($"{why} in stage {_realStage} (outing {_outingNo}): materials and room for pickups go on");
        }

        // The stage in which the hunter is gets loaded again. Its number stays the same: the change is pending for one frame, after that one of
        // the areas is not loaded for some seconds.
        private bool SameStageLoads()
        {
            long a = AreaPtr();
            if (a == 0 || !ReadInt(a + 0xD328, out int s) || s != _realStage || !ReadInt(a + 0xD320, out int wanted) || wanted != s) return false;
            if (ReadByte(a + 0xD330, out byte pending) && pending != 0) return true;
            if (!ReadInt(a + 0x803C, out int areas)) return false;
            for (int i = 0; i < Math.Min(8, areas); i++)
            {
                long ar = ReadPtr(a + 0x8048 + i * 8L);
                if (ar != 0 && ReadByte(ar + 0x38, out byte loaded) && loaded == 0) return true;
            }
            return false;
        }

        // Back on after being off (ModMenu can switch Enabled while the game runs): the stage was not followed meanwhile,
        // so a quest end may have been missed. No materials are sent for the rest of the current outing.
        // The start contents are dropped too (the pouch backup byte was not watched meanwhile, so they may be a handed-out
        // pouch): the key needs Ctrl + the key or the next outing. A fixed-pouch mark on the outing stays, the quest entered
        // before is forgotten (SharpPluginLoader's current quest still counts), and the stage seen now is taken as it is, so
        // that the next poll does not remember the pouch in the middle of a quest as the start contents.
        private void MatResync()
        {
            int s = ReadStage();
            // no area data yet: try again on the next frame (the poll does not count stage numbers below 0 as a change)
            if (s < 0) { _wasOff = true; return; }
            _realStage = s;
            double now = Now;
            bool wasFixed = _fixedOuting == _outingNo;
            _outingNo++;
            _outingAt = now;
            if (wasFixed) _fixedOuting = _outingNo;
            _goal = _loadsAgain = false;
            if (_field.Contains(_realStage)) _questOverOuting = _outingNo;
            ForgetCopies();
            _itemSnap = null; _ammoSnap = null; _snapOuting = -1; _snapDue = false;
            _stage = s; _stageSince = now;
            _gameBusyAt = now;   // the game's own pickup was not watched while the plugin was off
            Write($"turned on again in stage {s}: the start contents are not known until the next outing or Ctrl+key, no materials to the box until the next outing");
        }

        // The player's current action (action set:id), for the log.
        private static string ActionText()
        {
            try
            {
                var p = Player.MainPlayer;
                var a = p?.ActionController?.CurrentAction;
                return a == null ? "?" : $"{a.Value.ActionSet}:{a.Value.ActionId}";
            }
            catch { return "?"; }
        }

        // ---------- chat ----------
        // The game's chat message function is called directly with UTF-8 text, so that messages in any language show
        // correctly. Its address comes from SharpPluginLoader's internal address list ("Gui:DisplayMessage"), read once
        // by reflection; if it is not there (another SharpPluginLoader version), no chat message is shown.
        private static IntPtr _displayMessage = IntPtr.Zero;
        private static bool _searched;
        private IntPtr DisplayMessagePointer()
        {
            if (_searched) return _displayMessage;
            _searched = true;
            try
            {
                var t = typeof(Gui).Assembly.GetType("SharpPluginLoader.Core.Memory.AddressRepository");
                var m = t?.GetMethod("Get", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(string) }, null);
                if (m != null) _displayMessage = (IntPtr)(nint)m.Invoke(null, new object[] { "Gui:DisplayMessage" });
            }
            catch (Exception e) { Write($"could not find Gui:DisplayMessage: {e.Message}"); }
            if (_displayMessage == IntPtr.Zero) { try { Log.Warn("[PouchResetKey] the chat message function was not found; no chat messages"); } catch { } }
            return _displayMessage;
        }
        private readonly List<IntPtr> _texts = new();
        // auto = a message of the automatic put-back (AutoRestoreChat decides), else of the key (Chat decides).
        private void Chat(string text, bool auto = false)
        {
            if (_config == null || (auto ? _autoChat == AutoChat.Off : !_config.Chat)) return;
            ChatRaw(text);
        }
        // The message itself, without those settings (the materials have SendMaterialsChat, the room MakeRoomChat).
        private unsafe void ChatRaw(string text)
        {
            if (_config == null || string.IsNullOrEmpty(text)) return;
            try
            {
                var fn = DisplayMessagePointer();
                if (fn == IntPtr.Zero) return;
                var chat = SingletonManager.GetSingleton("sChat");
                if (chat == null || chat.Instance == 0) return;
                var bytes = Encoding.UTF8.GetBytes(text + "\0");
                var mem = Marshal.AllocHGlobal(bytes.Length);
                Marshal.Copy(bytes, 0, mem, bytes.Length);
                _texts.Add(mem);
                if (_texts.Count > 20) { Marshal.FreeHGlobal(_texts[0]); _texts.RemoveAt(0); }
                var f = (delegate* unmanaged<nint, nint, float, uint, byte, void>)fn;
                f(chat.Instance, mem, 0f, 0u, 0);
                Write($"chat: {text}");
            }
            catch (Exception e) { Write($"chat error: {e.Message}"); }
        }

        // ---------- stage and player ----------
        private int _stage = -2;
        private double _nextPoll, _stageSince, _playerSince;
        private long _player;
        private bool _snapDue;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double Now => _clock.Elapsed.TotalSeconds;
        private static long AreaPtr()
        {
            try { var area = SingletonManager.GetSingleton("sMhArea"); return area == null ? 0 : area.Instance; }
            catch { return 0; }
        }
        // Stage number: an int in the sMhArea singleton at +0xD328 (build 421810). (+0xD330 is non-zero while a stage
        // change is pending.)
        private int ReadStage()
        {
            long a = AreaPtr();
            if (a == 0) return -1;
            return ReadInt(a + 0xD328, out var s) ? s : -1;
        }
        private static long PlayerPtr() { try { var p = Player.MainPlayer; return p == null ? 0 : p.Instance; } catch { return 0; } }
        private bool Settled()
        {
            double now = Now, need = _config.SettleSeconds;
            return _player != 0 && now - _playerSince >= need && now - _stageSince >= need;
        }

        // ---------- outings and coming home (the automatic put-back, AutoRestore) ----------
        // An outing for which the automatic put-back must not run, and why (see MarkBad); _badBrief is the short reason
        // for the chat line.
        private int _badOuting = -1;
        private string _badWhy, _badBrief;
        // The outing whose start contents were found equal to the pouch in town before leaving, or were chosen with Ctrl +
        // the key (-1 = none).
        private int _departOkOuting = -1;
        // The outing in which OnQuestLeave came, when, and the end-of-outing copy as it was then (the last frame before
        // the call); when the outing ended (the stage change out of it, seen at a poll).
        private int _leftOuting = -1;
        private double _leftAt, _leaveEndAt, _outEndAt;
        private byte[] _leaveBuf;

        private void MarkBad(string why, string brief)
        {
            if (_badOuting == _outingNo) return;
            _badOuting = _outingNo;
            _badWhy = why;
            _badBrief = brief;
            Write($"outing {_outingNo}: {why}; no automatic put-back after it");
        }

        private void StageChanged(int from, int to, double now)
        {
            bool outNow = _out.Contains(to), outBefore = _out.Contains(from);
            if (outNow && !outBefore)
            {
                _outingNo++;
                _outingAt = now;
                _snapDue = true;   // remember the start contents once settled
                // the pouch in town just before leaving (frozen at OnQuestDepart), for the check when the start
                // contents are remembered
                _departBuf = _homeBuf != null && now - _homeAt < 10 ? (byte[])_homeBuf.Clone() : null;
                _homeFrozen = false;
                Write($"outing {_outingNo} starts in stage {to}{(_config.AutoRestore && _departBuf == null ? " (the pouch before leaving was not read)" : "")}");
            }
            if (!outNow) _snapDue = false;
            if (_autoDue)
            {
                if (!outNow && _town.Contains(to))
                {
                    // another town (a walk or a fast travel before the put-back ran): wait for this one instead
                    _autoAt = now;
                    _readyAt = -1; _menuShut = false;
                    _waitWhy = "";
                    Write($"auto: still due, the hunter moved on to town {to}");
                }
                else
                {
                    _autoDue = false;
                    Write($"automatic put-back not done: the stage changed to {to} before it ran (waiting: {_waitWhy})" +
                         (_autoExpOff ? "; an expedition with AutoRestoreAfterExpeditions off, so no chat line" : ""));
                    // no chat line when the put-back would not have run anyway (chosen in the config)
                    AutoNotDone(_autoOuting, _autoExpOff ? null : outNow ? "you left town before it ran" : "the area changed before it ran");
                }
            }
            if (outBefore && !outNow)
            {
                _gathered.Clear(); _gatherWait.Clear();
                _outEndAt = now;
                if (!_town.Contains(to)) Write($"outing {_outingNo} ends in stage {to}: not a town, no automatic put-back");
                else if (!_from.Contains(from)) Write($"outing {_outingNo} ends in town {to}: stage {from} is not in AutoRestoreFrom, no automatic put-back");
                else if (_config.AutoRestore)
                {
                    _autoDue = true;
                    _autoAt = now;
                    _readyAt = -1; _menuShut = false;
                    _waitWhy = "";
                    _autoFrom = from;
                    _autoOuting = _outingNo;
                    // decided now, while _outingAt is still the start of this outing (it moves at the next departure)
                    _autoExpOff = !_config.AutoRestoreAfterExpeditions && !(_questAt >= _outingAt);
                    Write($"outing {_outingNo} ends in town {to}: automatic put-back once the town is ready" +
                          (_autoExpOff ? " (an expedition with AutoRestoreAfterExpeditions off: it will do nothing)" : ""));
                }
            }
        }

        // Once the start contents of an outing are remembered: they must equal the pouch in town just before leaving.
        // The pouch does not change during the loading screen, so a difference means the game handed out a pouch (a
        // quest with fixed equipment) or something else changed it on the way out.
        private void CheckDeparture()
        {
            if (_departBuf == null) { MarkBad("the pouch in town before leaving was not read", "the pouch was not checked before leaving"); return; }
            var d = PouchChange(Slots(_departBuf, 0, ItemPouchSlots), Slots(_departBuf, ItemPouchSlots, AmmoPouchSlots), _itemSnap, _ammoSnap, out _);
            if (d.Length > 0) MarkBad($"the pouch changed on the way out ({d})", "the pouch changed on the way out");
            else { _departOkOuting = _outingNo; Write($"outing {_outingNo}: the start contents equal the pouch in town before leaving"); }
        }

        // Pouch copies read every frame (only when the stage number is the current one and no stage change is
        // pending):
        //   - during an outing, once its start contents are remembered: the pouches (and, for the log-only put-back,
        //     the item and ammo box too) at the last frame, so that the put-back at home can see whether the pouch
        //     changed on the way (OnQuestLeave keeps a copy of it as it was then);
        //   - in a town or a room: the pouches, for the check on the way out (frozen at OnQuestDepart).
        private byte[] _endBuf, _spareBuf, _homeBuf, _homeSpare, _departBuf;
        private int _endOuting = -1;
        private double _endAt, _homeAt, _homeFrozenAt, _afterUntil;
        private bool _homeFrozen;
        private long _areaNow, _udNow;   // refreshed at every poll

        private bool ReadPouchesInto(ref byte[] buf, int len)
        {
            if (buf == null || buf.Length != len) buf = new byte[len];
            return TryRead(_udNow + ItemPouchOff, buf);
        }

        private void Watch(double now)
        {
            bool room = _config.MakeRoomForPickups;
            if (!(_config.AutoRestore || room) || _areaNow == 0 || _udNow == 0) return;
            if (room && InputLocked() != false) _lockedAt = now;
            if (!ReadInt(_areaNow + 0xD328, out var st) || st != _realStage) return;
            if (!ReadByte(_areaNow + 0xD330, out var pending) || pending != 0) return;
            if (_out.Contains(_realStage))
            {
                if (_snapOuting != _outingNo) return;
                if (!ReadPouchesInto(ref _spareBuf, _config.AutoRestoreLogOnly ? RegionBytes : PouchBytes)) return;
                if (_endBuf != null && _endOuting == _outingNo && !_endBuf.AsSpan(0, PouchBytes).SequenceEqual(_spareBuf.AsSpan(0, PouchBytes)))
                {
                    PouchFrame(_endBuf, _spareBuf, false);
                    if (room) NoteGathered(Slots(_endBuf, 0, ItemPouchSlots), Slots(_spareBuf, 0, ItemPouchSlots), now);
                }
                // (after the comparison above, so that it still sees the box as it was before a change)
                if (room && now >= _boxNext) { _boxNext = now + 0.25; ReadItemBox(); }
                (_endBuf, _spareBuf) = (_spareBuf, _endBuf);
                _endOuting = _outingNo;
                _endAt = now;
            }
            else if (_config.AutoRestore && _realStage > 0)   // a town, a room or another stage that is not out in the field
            {
                if (_homeFrozen && now - _homeFrozenAt < 30) return;
                _homeFrozen = false;
                if (!ReadPouchesInto(ref _homeSpare, PouchBytes)) return;
                if (_homeBuf != null && now < _afterUntil) PouchFrame(_homeBuf, _homeSpare, true);
                (_homeBuf, _homeSpare) = (_homeSpare, _homeBuf);
                _homeAt = now;
            }
        }

        // After an own write to the pouch: the copy of the last frame is read again, so that the next frame does not take the
        // write for a change by something else.
        private void OwnPouchWrite()
        {
            if (_endBuf != null && _endOuting == _outingNo && _udNow != 0 && !ReadPouchesInto(ref _endBuf, _endBuf.Length)) _endOuting = -1;
        }

        // Nothing read before is trusted any more (another save slot, or the plugin was off).
        private void ForgetCopies()
        {
            _autoDue = false; _endBuf = null; _endOuting = -1;
            _homeBuf = null; _homeFrozen = false; _departBuf = null; _leaveBuf = null; _leftOuting = -1;
            _notDoneBrief = null; _flagLast = -9; _departOkOuting = -1;
            _gathered.Clear(); _gatherWait.Clear(); _boxPrev = null;
        }

        // Two readings of the pouches in a row: the differences go to the own log. In a stage where the key does not
        // work (the arenas), 4 or more item kinds changing in one frame mean the pouch was replaced (no gathering, item
        // box or loadout there, and crafting changes at most 3 kinds), so that outing gets no automatic put-back.
        // afterPutBack: the town after the put-back, where such a replacement is only reported.
        private void PouchFrame(byte[] prev, byte[] cur, bool afterPutBack)
        {
            if (prev.AsSpan(0, PouchBytes).SequenceEqual(cur.AsSpan(0, PouchBytes))) return;
            var d = PouchChange(Slots(prev, 0, ItemPouchSlots), Slots(prev, ItemPouchSlots, AmmoPouchSlots),
                                Slots(cur, 0, ItemPouchSlots), Slots(cur, ItemPouchSlots, AmmoPouchSlots), out var kinds);
            if (kinds == 0) return;
            Write($"pouch change in stage {_realStage}{(afterPutBack ? " after the automatic put-back" : "")}: {d}");
            if (kinds < 4) return;
            if (afterPutBack) Write($"the pouch changed by {kinds} item kinds at once in town after the automatic put-back ({d})");
            else if (!_field.Contains(_realStage)) MarkBad($"the pouch was replaced in stage {_realStage} ({kinds} item kinds at once: {d})", "the pouch was replaced during the quest");
        }

        // The automatic put-back waiting for the town.
        private bool _autoDue;
        private double _autoAt, _readyAt = -1, _menuAt = -100;   // _menuAt: a menu was last seen open after the town was ready
        private int _autoFrom, _autoOuting;
        private string _waitWhy = "";
        // The finished outing was an expedition and AutoRestoreAfterExpeditions is off (set when it ended).
        private bool _autoExpOff;

        // sMhArea fields (build 421810): +0xD330 stage change pending, +0x8040 pending jump, +0xD2E8 area rebuild
        // pending, +0xD2EA town flag, +0x803C number of areas, +0x8048 the areas; the byte +0x38 of an area is 0 while it
        // is still loading. null when the town is ready for the put-back, else why not.
        // AreaNotReady: the part that every stage has (also used before the chat line of a put-back that was not done).
        private static string AreaNotReady(long a)
        {
            if (a == 0) return "no area data";
            if (!ReadByte(a + 0xD330, out var b) || b != 0) return "stage change pending";
            if (!ReadLong(a + 0x8040, out var jump) || jump != 0) return "jump pending";
            if (!ReadByte(a + 0xD2E8, out b) || b != 0) return "area rebuild pending";
            if (!ReadInt(a + 0x803C, out var n) || n < 1 || n > 8) return $"area count {n}";
            for (int i = 0; i < n; i++)
            {
                if (!ReadLong(a + 0x8048 + i * 8L, out var ar) || ar == 0) return $"area {i} missing";
                if (!ReadByte(ar + 0x38, out b) || b == 0) return $"area {i} still loading";
            }
            return null;
        }
        private string TownNotReady()
        {
            long a = AreaPtr();
            string area = AreaNotReady(a);
            if (area != null) return area;
            if (!ReadByte(a + 0xD2EA, out var b) || b != 1) return "town flag not set";
            if (!Settled()) return "the hunter is not there yet";
            if (_homeFrozen) return "the hunter is departing";
            if (SaveBusy()) return "the game is writing the save data";
            return null;
        }

        // Input was seen free since the hunter is in this town: a lock after that is a menu the player opened.
        private bool _menuShut;
        private void AutoStep(double now)
        {
            if (!_config.AutoRestore)
            {
                // switched off (in the settings menu) while it was waiting
                _autoDue = false;
                Write("automatic put-back dropped: AutoRestore was turned off");
                return;
            }
            double limit = 90 + _config.SettleSeconds + _config.AutoRestoreDelaySeconds;
            // A menu the player opened in this town (the item box, a loadout...): wait until it is closed, however long that
            // takes. Input that has been locked without a break since the arrival is waited for 10 s only.
            bool? locked = InputLocked();
            if (locked == false && Settled()) _menuShut = true;
            if (_readyAt >= 0 && locked == true && (_menuShut || now - _readyAt < 10))
            {
                if (_waitWhy != "a menu is open") { Write("auto: waiting: a menu is open"); _waitWhy = "a menu is open"; }
                _menuAt = now;
                return;
            }
            if (now - Math.Max(_autoAt, _menuAt) > limit)
            {
                _autoDue = false;
                Write($"automatic put-back given up: the town was not ready {limit:0} s after the stage change ({_waitWhy})" +
                     (_autoExpOff ? "; an expedition with AutoRestoreAfterExpeditions off, so no chat line" : ""));
                AutoNotDone(_autoOuting, _autoExpOff ? null : "the town was not ready in time");
                return;
            }
            string why = TownNotReady();
            if (why != null)
            {
                if (why != _waitWhy) { Write($"auto: waiting: {why} ({now - _autoAt:0.00}s after the stage change)"); _waitWhy = why; }
                _readyAt = -1;
                return;
            }
            if (_readyAt < 0)
            {
                _readyAt = now;
                _waitWhy = "ready";
                Write($"auto: town ready {now - _autoAt:0.00}s after the stage change");
                if (locked == true) return;   // the next poll waits for the menu, also with AutoRestoreDelaySeconds 0
            }
            if (now - Math.Max(_readyAt, _menuAt) < _config.AutoRestoreDelaySeconds) return;
            _autoDue = false;
            _afterUntil = now + 30;   // log pouch changes in town for 30 s
            RunAuto(now);
        }

        // ---- the decision of the automatic put-back ----
        // What RunAuto found. AutoSkip checks it in this order; the first reason that applies wins.
        internal sealed class AutoFacts
        {
            public bool ExpeditionOff;          // AutoRestoreAfterExpeditions is off and no quest was entered in this outing
            public string FixedWhy, FixedBrief; // FixedPouchWhy: a quest with a fixed pouch, the pouch backup byte
            public string QuestWhy, QuestBrief; // a quest with fixed equipment (ArenaKeyBlockedQuests), else null
            public bool Remembered;             // the start contents of this outing are remembered
            public string BadWhy, BadBrief;     // the mark on this outing (MarkBad), else null
            public bool Checked = true;         // the start contents were checked on the way out, or chosen with Ctrl + the key
            public string ReadBad;              // the save data check or the pouch read failed, else null
            public bool EndRead;                // the copy at the end of the outing is there
            public string Changed;              // the end of the outing against now ("" = the same); null = not compared yet
            public bool AtStart;                // the pouch now already holds the start contents (only looked at with Changed)
        }
        // The reason the put-back is not done (for the log) and its short form for the chat line (null = no chat line: a
        // reason chosen in the config, or the pouch already holds the start contents). (null, null) = it may be done.
        internal static (string why, string brief) AutoSkip(AutoFacts f)
        {
            if (f.ExpeditionOff) return ("no quest was started in this outing (AutoRestoreAfterExpeditions is off)", null);
            if (f.FixedWhy != null) return (f.FixedWhy, f.FixedBrief ?? "a quest with a fixed pouch");
            if (f.QuestWhy != null) return (f.QuestWhy, f.QuestBrief);
            if (!f.Remembered) return ("the start contents of this outing were not remembered", "the starting contents were not remembered");
            if (f.BadWhy != null) return (f.BadWhy, f.BadBrief ?? "the pouch changed during the outing");
            if (!f.Checked) return ("the start contents were not checked on the way out (AutoRestore was turned on during this outing?)", "it was turned on during this outing");
            if (f.ReadBad != null) return (f.ReadBad, "the pouch data could not be checked");
            if (!f.EndRead) return ("the pouch at the end of the outing was not read", "the pouch was not checked at the end of the outing");
            // (another mod, or the game, already put the pouch back: nothing to say when it holds the start contents)
            if (!string.IsNullOrEmpty(f.Changed)) return ($"the pouch changed on the way home ({f.Changed})", f.AtStart ? null : "the pouch changed on the way home");
            return (null, null);
        }
        // The chat line for a put-back that was not done, or null: none with AutoRestoreLogOnly (it has its own line),
        // none with AutoRestoreChat Off, none when brief is null (see AutoSkip).
        internal static string NotDoneText(bool logOnly, AutoChat chat, string brief, string template) =>
            logOnly || chat == AutoChat.Off || brief == null ? null : (template ?? "").Replace("{why}", brief);
        // The line as shown: MessageAutoNotDoneOut in a quest or expedition stage (the hunter left town before the
        // put-back ran, and that outing's start contents are the pouch that was not put back), else MessageAutoNotDone.
        internal static string NotDoneLine(Config c, AutoChat chat, string brief, bool inOuting) =>
            NotDoneText(c.AutoRestoreLogOnly, chat, brief, inOuting ? c.MessageAutoNotDoneOut : c.MessageAutoNotDone)?.Replace("{key}", c.Key ?? "");

        // Why no automatic put-back after the quest of this outing (the start contents may be a handed-out pouch), else null:
        // a quest in ArenaKeyBlockedQuests, and in the arenas also when the quest or that list is not known.
        internal static string AutoQuestWhy(int quest, bool blocked, bool fromArena, bool listBad, out string brief)
        {
            brief = null;
            if (quest >= 0 && blocked) { brief = "a quest with fixed equipment"; return $"quest {quest} of this outing is in ArenaKeyBlockedQuests"; }
            if (!fromArena) return null;
            if (listBad) { brief = "ArenaKeyBlockedQuests cannot be read"; return "ArenaKeyBlockedQuests cannot be read"; }
            if (quest < 0) { brief = "the quest is not known"; return "the quest of this arena outing is not known"; }
            return null;
        }

        // The reason of the chat line waiting to be shown (at most one per outing; null = none), and its outing.
        private string _notDoneBrief;
        private int _notDoneOuting = -1;
        private void AutoNotDone(int outing, string brief)
        {
            if (NotDoneText(_config.AutoRestoreLogOnly, _autoChat, brief, "{why}") == null || _notDoneOuting == outing) return;
            _notDoneOuting = outing;
            _notDoneBrief = brief;
        }
        // At every poll: the waiting line is shown once the hunter is settled in a stage that has finished loading (at
        // once after RunAuto in town; after a stage change, in the next stage, not during the loading screen). The area
        // check has only been used in towns and fields so far; after 30 s in the stage with no stage change pending the
        // line is shown anyway, so that it never waits for the next town.
        private void ShowNotDone()
        {
            if (_notDoneBrief == null || _stage <= 0 || _stage != _realStage || !Settled()) return;
            long a = AreaPtr();
            if (AreaNotReady(a) != null && !(Now - _stageSince >= 30 && a != 0 && ReadByte(a + 0xD330, out var pending) && pending == 0)) return;
            string text = NotDoneLine(_config, _autoChat, _notDoneBrief, _out.Contains(_stage));
            _notDoneBrief = null;
            Chat(text, true);
        }

        private void RunAuto(double now)
        {
            bool test = _config.AutoRestoreLogOnly;
            string tag = test ? "auto (log only)" : "auto";
            string where = $"from stage {_autoFrom} to {_realStage}, {now - _autoAt:0.0}s after the stage change";
            long u = UserDataPtr();
            int quest = QuestNow(), outingQuest = OutingQuest(), flag = BackupFlag(u);
            Write($"AUTO{(test ? " (log only)" : "")} {where} (snapshot from {_snapWhy ?? "-"}, outing {_autoOuting}, quest {quest}, " +
                  $"quest of the outing {outingQuest}, pouch backup flag {flag})");

            var f = new AutoFacts
            {
                ExpeditionOff = _autoExpOff,
                Remembered = _itemSnap != null && _snapOuting == _autoOuting,
                BadWhy = _badOuting == _autoOuting ? _badWhy : null,
                BadBrief = _badOuting == _autoOuting ? _badBrief : null,
            };
            // Not SharpPluginLoader's current quest: in town that is a quest accepted for the next outing (or -1), never
            // the one that just ended; the quest entered in the outing and the byte cover the finished outing.
            f.FixedWhy = FixedPouchWhy(-1, outingQuest, flag, _fixedOuting == _autoOuting, out var fixedBrief);
            f.FixedBrief = fixedBrief;
            f.QuestWhy = AutoQuestWhy(outingQuest, InRanges(_arenaBlocked, outingQuest), !_field.Contains(_autoFrom), _arenaListBad, out f.QuestBrief);
            f.Checked = _departOkOuting == _autoOuting;
            byte[] nowBuf = null;
            if (!LayoutOk(u, out var bad)) f.ReadBad = bad;
            else
            {
                nowBuf = new byte[test ? RegionBytes : PouchBytes];
                if (!TryRead(u + ItemPouchOff, nowBuf)) { f.ReadBad = "the pouch could not be read"; nowBuf = null; }
            }
            // The copy to compare with: as it was at OnQuestLeave when the quest was left shortly before the stage change
            // (a pouch given back at that moment by the game or another mod then counts as a change), else the last frame
            // before the stage change (an expedition, or a multiplayer quest left long before the trip home).
            byte[] end = _endBuf;
            double endAt = _endAt;
            string endWhat = "the last frame before the stage change";
            if (_leftOuting == _autoOuting)
            {
                double gap = _outEndAt - _leftAt;
                if (gap <= 3.0 && _leaveBuf != null) { end = _leaveBuf; endAt = _leaveEndAt; endWhat = "the last frame before the quest was left"; }
                else endWhat = $"the last frame before the stage change; the quest was left {gap:0.0} s before it";
            }
            f.EndRead = end != null && _endOuting == _autoOuting && end.Length >= PouchBytes;
            var (skip, brief) = AutoSkip(f);
            string changed = "";
            Item[] nowItems = null, nowAmmo = null;
            if (skip == null)
            {
                nowItems = Slots(nowBuf, 0, ItemPouchSlots);
                nowAmmo = Slots(nowBuf, ItemPouchSlots, AmmoPouchSlots);
                var endItems = Slots(end, 0, ItemPouchSlots);
                var endAmmo = Slots(end, ItemPouchSlots, AmmoPouchSlots);
                Write($"end of the outing ({endWhat}, {now - endAt:0.00}s ago) items:{Describe(endItems)}");
                Write($"end of the outing ammo:{Describe(endAmmo)}");
                Write($"now items:{Describe(nowItems)}");
                Write($"now ammo:{Describe(nowAmmo)}");
                changed = PouchChange(endItems, endAmmo, nowItems, nowAmmo, out _);
                f.Changed = changed;
                // changed on the way home: does the pouch already hold the start contents (as the put-back compares them;
                // the ammo pouch only with Ammo on)?
                if (changed.Length > 0)
                    f.AtStart = PouchChange(_itemSnap, _config.Ammo && _ammoSnap != null ? _ammoSnap : nowAmmo, nowItems, nowAmmo, out _).Length == 0;
                (skip, brief) = AutoSkip(f);
            }

            if (skip != null)
            {
                // (AtStart is only set when every earlier reason passed, so it belongs to the "on the way home" skip)
                Write($"{tag} {where}: nothing done: {skip}{(!test && f.AtStart ? "; the pouch already holds the start contents, so no chat line" : "")}");
                // Log only: what it would have done from the end of the outing, and whether the pouch now looks like that.
                if (test && changed.Length > 0 && end.Length == RegionBytes)
                {
                    var r0 = Simulate(end, out var ia, out var aa);
                    string same = PouchChange(ia, aa, nowItems, nowAmmo, out _);
                    Write($"log only: from the end of the outing, after items:{Describe(ia)}");
                    Write($"log only: from the end of the outing, after ammo:{Describe(aa)}");
                    Write($"{tag}: from the end of the outing it would have done: {ResultText(r0)}; the pouch now " +
                         (same.Length == 0 ? "is the same as that result" : $"differs from that result ({same})"));
                }
                if (test) Chat($"[Pouch] Log only: the automatic put-back would do nothing ({skip}).", true);
                else AutoNotDone(_autoOuting, brief);   // one chat line (AutoRestoreChat decides; none when brief is null)
                return;
            }

            Result r;
            if (test)
            {
                r = Simulate(nowBuf, out var ia, out var aa);
                Write($"log only: after items:{Describe(ia)}");
                Write($"log only: after ammo:{Describe(aa)}");
            }
            else
            {
                var items = PouchSpan(u, ItemPouchOff, ItemPouchSlots);
                var ammo = PouchSpan(u, AmmoPouchOff, AmmoPouchSlots);
                r = ResetBoth(u, items, ammo, "");
                Write($"after items:{Describe(items)}");
                Write($"after ammo:{Describe(ammo)}");
            }
            // The town copy becomes the pouch as it is now, so this write is not reported as a change and a departure
            // right after it has a copy to compare with.
            if (!test) { var hb = new byte[PouchBytes]; if (TryRead(u + ItemPouchOff, hb)) { _homeBuf = hb; _homeAt = now; } else _homeBuf = null; }
            Write($"{tag} {where}: {(Nothing(r) ? "the pouch already held the start contents" : ResultText(r))}");
            bool show = _autoChat == AutoChat.Changes ? !Nothing(r) : _autoChat == AutoChat.Short && (r.Short.Count > 0 || r.Kept.Count > 0);
            if (!show) return;
            if (test) Chat($"[Pouch] Log only, nothing was changed. It would send {r.Stored.Count} kinds to the box and take {r.Taken.Count} kinds from the box" +
                           (r.Short.Count > 0 ? $"; {r.Short.Count} kinds would be short." : "."), true);
            else Chat(Compose(_config.MessageAuto, r), true);
        }

        // ---------- room for pickups (MakeRoomForPickups) ----------
        // What was picked up in this outing: item id -> count (item pouch, without the items the reset never moves). Kept
        // per frame while the start contents are known; never more than the pouch holds of it.
        private readonly Dictionary<int, int> _gathered = new();
        // Counts that grew a moment ago; they count as picked up when nothing in the pouch goes down within 0.15 s.
        private readonly List<(int id, int n, double at)> _gatherWait = new();
        private double _lockedAt = -100, _usedAt = -100, _boxNext, _roomNext, _roomSameUntil;
        private Item[] _boxPrev;      // the item section of the box at the last reading (4 times a second)
        private string _roomSame, _roomWhy, _roomOff;

        private void ReadItemBox()
        {
            var (off, n) = BoxOf(Cat.Item);
            var buf = new byte[n * 16];
            _boxPrev = _udNow != 0 && TryRead(_udNow + off, buf) ? MemoryMarshal.Cast<byte, Item>(buf).ToArray() : null;
        }

        // Which counts of the item pouch grew, and whether any count went down (all items): two readings in a row.
        internal static List<(int id, int n)> Grown(Item[] prev, Item[] cur, out bool used)
        {
            var d = new Dictionary<int, int>();
            foreach (var s in cur) if (s.Id > 0) d[s.Id] = (d.TryGetValue(s.Id, out int c) ? c : 0) + s.Count;
            foreach (var s in prev) if (s.Id > 0) d[s.Id] = (d.TryGetValue(s.Id, out int c) ? c : 0) - s.Count;
            used = d.Values.Any(v => v < 0);
            return d.Where(x => x.Value > 0 && !Untouchable(x.Key)).Select(x => (x.Key, x.Value)).ToList();
        }

        // Something in the pouch went down at the same time: crafted or swapped, not picked up. A menu open now or a moment
        // ago: crafted there, or taken out of the box at a camp. The box holds fewer of it than at the last reading: taken
        // out of the box. In doubt a count is not taken as picked up, and stays in the pouch.
        private void NoteGathered(Item[] prev, Item[] cur, double now)
        {
            var grown = Grown(prev, cur, out bool used);
            if (used)
            {
                _usedAt = now;
                SettleGathered(now);                                 // what waited long enough was picked up, whatever goes down now
                _gatherWait.Clear();
            }
            else if (now - _usedAt >= 0.15 && now - _lockedAt >= 0.5 && _boxPrev != null)
                foreach (var (id, n) in grown)
                    if (BoxCount(_udNow, Cat.Item, id) >= FirstCount(_boxPrev, id)) _gatherWait.Add((id, n, now));
            TrimGathered(cur);
        }
        // Nothing went down in the 0.15 s after it: it was picked up. The rest waits on.
        private void SettleGathered(double now)
        {
            for (int i = 0; i < _gatherWait.Count; i++)
            {
                var (id, n, at) = _gatherWait[i];
                if (now - at < 0.15) continue;
                _gathered[id] = (_gathered.TryGetValue(id, out int g) ? g : 0) + n;
                _gatherWait.RemoveAt(i--);
            }
        }
        private void TrimGathered(Item[] cur)
        {
            if (_gathered.Count == 0) return;
            var have = Totals(cur);
            foreach (int id in _gathered.Keys.ToList())
            {
                int h = have.TryGetValue(id, out int c) ? c : 0;
                if (h <= 0) _gathered.Remove(id);
                else if (_gathered[id] > h) _gathered[id] = h;
            }
        }

        // What to send: (id, count) of picked-up items. slots: picked-up kinds that were not in the start contents, when
        // atFree free slots or fewer are left (only when all of it was picked up, else no slot comes free). limit: picked-up
        // items near their carry limit, down to the start count (without extras: only kinds not in the start contents).
        // Never more than room, what the item box still takes of the item.
        internal static List<(int id, int n)> RoomPlan(Item[] pouch, Item[] snap, IReadOnlyDictionary<int, int> gathered, Func<int, int> limit, Func<int, int> room, int atFree, bool extras, out string why)
        {
            var res = new List<(int id, int n)>();
            var have = Totals(pouch);
            var start = Totals(snap);
            int free = pouch.Count(s => s.Id == 0);
            var whys = new List<string>();
            foreach (var (id, g) in gathered.OrderBy(x => x.Key))
            {
                int h = have.TryGetValue(id, out int a) ? a : 0, st = start.TryGetValue(id, out int b) ? b : 0;
                int n = Math.Min(Math.Min(g, h - st), room(id));
                if (n <= 0 || (st > 0 && !extras)) continue;
                bool full = NearLimit(h, limit(id)), slot = free <= atFree && st == 0 && n == h;
                if (!full && !slot) continue;
                res.Add((id, n));
                if (full) whys.Add($"{id} {h}/{limit(id)}");
            }
            why = (whys.Count > 0 ? string.Join(", ", whys) + " near the carry limit, " : "") + $"{free} free slot(s)";
            return res;
        }

        // Why an item is not sent, or null: only plain items of the item pouch (pouch kind 0, item type 0, no special flag).
        internal static string RoomSkipWhy(int id, int kind, int type, long flags) =>
            type < 0 || flags < 0 ? "unreadable" : kind != 0 ? $"kind {kind}" : type != 0 ? $"type {type}" : (flags & 0x2023) != 0 ? $"flags 0x{flags:X}" : Untouchable(id) ? "supply or fixed" : null;

        // Moves up to n of id from the item pouch to the box: first the slots that did not hold it at the start, from the
        // back. Returns how many went; bad = the counts of pouch and box together are not as before.
        private static int RoomMove(long ud, Span<Item> pouch, Item[] snap, int id, int n, out string bad)
        {
            static int Sum(Span<Item> p, int id) { int c = 0; foreach (var s in p) if (s.Id == id) c += Math.Max(0, s.Count); return c; }
            int pouchBefore = Sum(pouch, id), boxBefore = BoxCount(ud, Cat.Item, id), moved = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = pouch.Length - 1; i >= 0 && moved < n; i--)
                {
                    ref Item s = ref pouch[i];
                    if (s.Id != id || s.Count <= 0 || (pass == 0) == (snap[i].Id == id)) continue;
                    int part = BoxAdd(ud, Cat.Item, id, Math.Min(s.Count, n - moved));
                    if (part <= 0) { pass = 2; break; }   // the box is full
                    s.Count -= part;
                    if (s.Count == 0) s.Id = 0;
                    moved += part;
                }
            int pouchNow = Sum(pouch, id), boxNow = BoxCount(ud, Cat.Item, id);
            bad = pouchNow == pouchBefore - moved && boxNow == boxBefore + moved ? null
                : $"check failed for {id}: pouch {pouchBefore} -> {pouchNow}, box {boxBefore} -> {boxNow}, moved {moved}";
            return moved;
        }

        // Every 0.25 s poll in a field stage, with the waits of the materials on their own. "Not now" is tried again at the
        // next poll. When nothing could go, 60 s unless what was picked up changes; after a send, 3 s.
        private void RoomAuto(double now)
        {
            if (!_config.MakeRoomForPickups || _roomOff != null || _matState != 1 || _udNow == 0) return;
            SettleGathered(now);
            if (_gathered.Count == 0 || now < _roomNext) return;
            if (!_field.Contains(_stage) || _stage == 201 || _stage == 202 || _stage != _realStage || !Settled() || _itemSnap == null || _snapDue || _snapOuting != _outingNo) return;
            GuiCheck();
            if (_guiState != 1) return;
            var buf = new byte[ItemPouchSlots * 16];
            var boxBuf = new byte[BoxOf(Cat.Item).n * 16];
            if (!TryRead(_udNow + ItemPouchOff, buf) || !TryRead(_udNow + BoxOf(Cat.Item).off, boxBuf)) return;
            var pouch = Slots(buf, 0, ItemPouchSlots);
            var box = Slots(boxBuf, 0, BoxOf(Cat.Item).n);
            TrimGathered(pouch);
            var plan = RoomPlan(pouch, _itemSnap, _gathered, ItemLimit, id => BoxRoom(box, id), _config.MakeRoomAtFreeSlots, _config.SendExtras, out string trigger);
            if (plan.Count == 0) { _roomSame = null; _roomWhy = null; return; }
            string key = string.Join(",", plan.Select(x => $"{x.id}x{x.n}"));
            if (key == _roomSame && now < _roomSameUntil) return;
            string why = WindowWhy(now) ?? PlayerBusyWhy(now) ?? MoveNotNow(out _, QuestNow()) ?? KeyFixedWhy(UserDataPtr(), out _);
            if (why != null)
            {
                if (why != _roomWhy) { _roomWhy = why; Write($"ROOM ({trigger}): not now: {why}"); }
                return;
            }
            _roomWhy = null;
            bool any = RoomSend(UserDataPtr(), plan, trigger);
            _roomNext = now + 3;
            // (after a send the same item and count may be picked up again, so nothing is held back then)
            _roomSame = any ? null : key;
            _roomSameUntil = now + 60;
        }

        // True when something went to the box.
        private bool RoomSend(long u, List<(int id, int n)> plan, string trigger)
        {
            var pouch = PouchSpan(u, ItemPouchOff, ItemPouchSlots);
            Write($"ROOM ({trigger}), stage {_stage}, action {ActionText()}: before{Describe(pouch)}");
            int kinds = 0;
            foreach (var (id, n) in plan)
            {
                var (kind, type, flags) = MatKindTypeFlags(id);
                string skip = RoomSkipWhy(id, kind, type, flags);
                if (skip != null) { Write($"ROOM: {id}x{n} stays: {skip}"); _gathered.Remove(id); continue; }
                int moved = RoomMove(u, pouch, _itemSnap, id, n, out string bad);
                Write($"ROOM: {id}x{n} -> box {moved} (box now {BoxCount(u, Cat.Item, id)})");
                if (moved > 0) kinds++;
                if (_gathered[id] <= moved) _gathered.Remove(id); else _gathered[id] -= moved;
                if (bad == null) continue;
                _roomOff = bad;
                Write($"ROOM: OFF until the game is restarted: {bad}");
                try { Log.Warn($"[PouchResetKey] room for pickups is off until the game is restarted: {bad}"); } catch { }
                break;
            }
            Write($"ROOM: after{Describe(pouch)}");
            OwnPouchWrite();
            if (kinds > 0 && _config.MakeRoomChat) ChatRaw((_config.MessageMadeRoom ?? "").Replace("{kinds}", kinds.ToString()));
            return kinds > 0;
        }

        // ---------- main loop ----------
        private bool _keyDown;
        // True after OnUpdate returned early because Enabled was off (the settings menu can switch it while the game runs).
        private bool _wasOff;

        public void OnUpdate(float deltaTime)
        {
            EmbeddedModMenu.EmbeddedMenu.Update();
            // (with an unknown key the poll still runs, for ApiSendMaterials; the key part is skipped)
            if (_config == null || !_memOk) return;
            try { FollowQuest(); } catch (Exception e) { Error("quest", e); }
            if (!_config.Enabled) { _wasOff = true; return; }
            bool down = false;
            try
            {
                double now = Now;
                if (_wasOff) { _wasOff = false; MatResync(); }
                if (now >= _nextPoll)
                {
                    _nextPoll = now + 0.25;
                    _areaNow = AreaPtr();
                    int s = ReadStage();
                    if (s != _stage)
                    {
                        Write($"stage {_stage} -> {s}");
                        // outings, without the stage numbers below 0 (no area data)
                        if (s >= 0 && s != _realStage) { StageChanged(_realStage, s, now); _realStage = s; }
                        _stage = s;
                        _stageSince = now;
                    }
                    long p = PlayerPtr();
                    if (p != _player) { _player = p; _playerSince = now; }
                    if (_snapDue && _out.Contains(_stage) && Settled())
                    {
                        _snapDue = false;
                        if (!TakeSnapshot($"entered stage {_stage}")) { _itemSnap = null; _ammoSnap = null; _snapOuting = -1; }
                        else if (_config.AutoRestore) CheckDeparture();
                    }
                    bool isOut = _out.Contains(_realStage);
                    _udNow = isOut || (_config.AutoRestore && _realStage > 0) ? UserDataPtr() : 0;
                    try { if (_udNow != 0) PollBackupFlag(BackupFlag(_udNow)); } catch (Exception e) { Error("pouch backup flag", e); }
                    // the automatic put-back, once the town is ready, and its chat line when it was not done
                    try
                    {
                        if (_autoDue) AutoStep(now);
                        if (_notDoneBrief != null) ShowNotDone();
                    }
                    catch (Exception e) { _autoDue = false; Error("automatic put-back", e); }
                    // materials to the box: the checks once; its own try, so that it never stops the rest of the update
                    try { if ((_config.SendMaterials || _config.MakeRoomForPickups) && _matState == 0) MatSetup(); }
                    catch (Exception e) { Error("materials setup", e); }
                    // materials to the box on its own, when the material pouch is nearly full
                    try { MatAuto(now); } catch (Exception e) { Error("materials on its own", e); }
                    // room in the item pouch for the next pickup by hand
                    try { RoomAuto(now); } catch (Exception e) { Error("room for pickups", e); }
                }
                try { Watch(now); } catch (Exception e) { Error("pouch watch", e); }
                try { GameBusyFrame(now); } catch { }

                // The key counts only while the game window is in front (also when the chat input or a menu is open).
                if (_vk != 0)
                {
                    down = GameInFront() && (GetAsyncKeyState(_vk) & 0x8000) != 0;
                    if (down && !_keyDown)
                    {
                        bool ctrl = (GetAsyncKeyState(VkControl) & 0x8000) != 0;
                        if (ctrl)
                        {
                            if (!_field.Contains(_stage)) { Chat(_config.MessageNotHere); Write($"Ctrl+key: stage {_stage} is not a field stage"); }
                            else if (!Settled()) Write("Ctrl+key: not settled yet");
                            else if (SaveBusy()) { Chat(NotNowText("the game is saving")); Write("Ctrl+key: the game is writing the save data, not remembered"); }
                            // a pouch the game handed out is never remembered
                            else if (KeyFixedWhy(UserDataPtr(), out var brief) is string fixedWhy) { Chat(NotNowText(brief)); Write($"Ctrl+key: {fixedWhy}, not remembered"); }
                            else if (TakeSnapshot("Ctrl+key"))
                            {
                                Chat(_config.MessageRemembered);
                                // contents chosen by the player: the check on the way out no longer applies
                                _departOkOuting = _outingNo;
                                if (_badOuting == _outingNo) _badOuting = -1;
                            }
                        }
                        else DoReset(false, "key");
                    }
                }
            }
            catch (Exception e) { Error("update", e); }
            _keyDown = down;
        }

        public void OnSelectSaveSlot(int slot)
        {
            try { _itemSnap = null; _ammoSnap = null; _snapDue = false; _snapOuting = -1; _fixedOuting = -1; ForgetCopies(); Write($"save slot {slot}: snapshot cleared"); }
            catch (Exception e) { Error("save slot", e); }
        }

        // The hunter departs on a quest (still in town): the town copy of the pouch stays as it is now, so that a pouch the
        // game hands out from here on shows up in the check on the way out.
        public void OnQuestDepart(int questId)
        {
            try
            {
                if (_config == null || !_config.Enabled) return;
                if (!_out.Contains(_realStage)) { _homeFrozen = true; _homeFrozenAt = Now; }
                Write($"quest depart {questId} in stage {_realStage}");
            }
            catch (Exception e) { Error("quest depart", e); }
        }

        // A quest started (expeditions start none): the quest of this outing, for the fixed-pouch check (the key, the Pickup
        // All reset and the materials), the arena key and the automatic put-back.
        public void OnQuestEnter(int questId)
        {
            try { _questAt = Now; _questIdIn = questId; Write($"quest enter {questId} (outing {_outingNo})"); }
            catch (Exception e) { Error("quest enter", e); }
        }

        // only for the log, see FollowQuest
        public void OnQuestComplete(int questId) { try { Write($"event: quest complete {questId}"); } catch { } }
        public void OnQuestFail(int questId) { try { Write($"event: quest fail {questId}"); } catch { } }
        public void OnQuestAbandon(int questId) { try { Write($"event: quest abandon {questId}"); } catch { } }
        public void OnQuestReturn(int questId) { try { Write($"event: quest return {questId}"); } catch { } }
        // The quest is left (a moment before the stage change; in multiplayer it can come much earlier). The copy of the last
        // frame is kept, so that a pouch given back now shows up as a change on the way home (used only when the stage change
        // comes within 3 s).
        public void OnQuestLeave(int questId)
        {
            try
            {
                if (_out.Contains(_realStage))
                {
                    _leftOuting = _outingNo;
                    _leftAt = Now;
                    _leaveBuf = _endBuf != null && _endOuting == _outingNo ? (byte[])_endBuf.Clone() : null;
                    _leaveEndAt = _endAt;
                }
                Write($"event: quest leave {questId} in stage {_realStage} (outing {_outingNo})");
            }
            catch (Exception e) { Error("quest leave", e); }
        }
    }
}
