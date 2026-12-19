// Pouch Reset Key (PouchResetKey) 1.2.0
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
// When the plugin is turned off and on again (ModMenu), the start contents are dropped: the key needs Ctrl + the key or
// the next outing.
//
// Materials to the box (SendMaterials, on by default):
//   - The materials of the material pouch go to the material section of the item box (a) on their own, as soon as
//     the material pouch has SendMaterialsAtFreeSlots free slots or fewer (6 by default; 0 = never on its own), and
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
//   - (a) only in FieldStages and never in multiplayer (another hunter in the stage or another member in the quest
//     session). (b) also in the arenas of ArenaKeyStages for a quest that is not in ArenaKeyBlockedQuests, and also in
//     multiplayer (Pickup All decides that with its AutoSendMaterialsInMultiplayer). Both: after the hunter has
//     settled, with no stage change pending, not while
//     the game is writing the save data, when the save data checks pass, when no quest ended in this outing, not in
//     the quests that hand out a fixed pouch (50910, 66851, 66852) and not while the game holds a copy of the pouches
//     to give back at the end of the quest.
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
// outside FieldStages and ArenaKeyStages to one inside them. The game writes that number at the start of the stage change, so this is about 2 s into the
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
// reset (the key and ApiResetNow) uses only the item and ammo sections of the box.
// Safety: the save data pointer is checked (save slot 0-2, cUserData size from the game's type information, non-zero
// base) and every section that is used is read with ReadProcessMemory and checked before anything is touched. Writes
// happen only on the key press (in this plugin's OnUpdate) or when Pickup All calls ApiResetNow (from its own update),
// so always on the game thread; only for Id and Count (never the vtable), and only if the exe is build 421810 (PE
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
        // Send on its own as soon as the material pouch (24 slots) has this many free slots or fewer (checked every
        // 0.25 s in FieldStages, never in multiplayer, never while the game's window to give up or replace an item is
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
        private const string Ver = "1.2.0";

        // (The optional menu mod ModMenu reads _config by reflection; keep the name.)
        private Config _config;
        private HashSet<int> _field = new();
        // The arenas where the key works (ArenaKeyStages without FieldStages) and the stages where the start contents are
        // remembered (FieldStages and those arenas).
        private HashSet<int> _arenaKey = new(), _out = new();
        // ArenaKeyBlockedQuests read (lo, hi), and the entries that could not be read
        private List<(int lo, int hi)> _arenaBlocked = new();
        private List<string> _arenaBlockedBad = new();
        private int _vk;
        private bool _memOk;

        // ---------- save data layout (offsets from the cUserData instance) ----------
        private const long ItemPouchOff = 0x38080, AmmoPouchOff = 0x38200;
        private const int ItemPouchSlots = 24, AmmoPouchSlots = 16; // the game shows 24 items and 16 ammo/coatings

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

        public void OnLoad()
        {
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
                _field = new HashSet<int>(_config.FieldStages ?? new());
                _arenaKey = new HashSet<int>(_config.ArenaKeyStages ?? new());
                _arenaKey.ExceptWith(_field);
                _arenaBlocked = ParseQuestRanges(_config.ArenaKeyBlockedQuests, out _arenaBlockedBad);
                // fail closed: a list that is null or has an entry that cannot be read turns the arenas off (a quest with
                // a fixed pouch must never be let through by a typo)
                if (_config.ArenaKeyBlockedQuests == null || _arenaBlockedBad.Count > 0)
                {
                    if (_arenaKey.Count > 0)
                        Log.Warn($"[PouchResetKey] ArenaKeyBlockedQuests {(_config.ArenaKeyBlockedQuests == null ? "is null" : "has entries that cannot be read: " + string.Join(",", _arenaBlockedBad))}; the key and the materials do nothing in the arenas");
                    _arenaKey.Clear();
                }
                _out = new HashSet<int>(_field);
                _out.UnionWith(_arenaKey);
                _vk = ParseKey(_config.Key);
                if (_config.SettleSeconds < 0.5f) _config.SettleSeconds = 0.5f;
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
                          $"materials={(_config.SendMaterials ? (_config.SendMaterialsLogOnly ? "on (log only)" : "on") : "off")}, " +
                          $"material keep=[{string.Join(",", _matKeep.OrderBy(i => i))}], material chat={_config.SendMaterialsChat}, " +
                          $"materials on its own at {_config.SendMaterialsAtFreeSlots} free slot(s) or fewer{(_config.SendMaterialsAtFreeSlots <= 0 ? " (off)" : "")}, " +
                          $"timestamp=0x{stamp:X8} ({(_memOk ? "421810, on" : "NOT 421810, OFF")}), log={(_w != null ? "on" : "off")}";
                Log.Info("[PouchResetKey] " + msg);
                Write(msg);
                if (_vk == 0)
                {
                    Log.Warn($"[PouchResetKey] the key '{_config.Key}' is not known: the key and the Pickup All reset entry points do nothing (ApiSendMaterials still works)");
                    Write($"the key '{_config.Key}' is not known: the key and the Pickup All reset entry points do nothing (ApiSendMaterials still works)");
                }
                _live = this;   // for the Pickup All entry points
            }
            catch (Exception e)
            {
                _memOk = false;
                try { Log.Error($"[PouchResetKey] load failed, the plugin does nothing: {e.GetType().Name}: {e.Message}"); } catch { }
            }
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

#if TEST
        // Offline test hooks, built only with the TEST symbol (-p:DefineConstants=TEST).
        internal static string TestArenaKey(int questIn, int questNow, Config cfg, bool remembered)
        {
            var r = ParseQuestRanges(cfg.ArenaKeyBlockedQuests, out _);
            string why = ArenaKeyWhy(questIn, questNow, !InRanges(r, questIn), remembered, out var brief);
            return why == null ? "-" : $"{why} | {brief}";
        }
        internal static int TestCount(long ud, int id) { int a = BoxCount(ud, Cat.Item, id), b = BoxCount(ud, Cat.Ammo, id); return a + b; }
        internal string TestReset(long ud, Item[] pouch, Item[] snap, Config cfg)
        {
            _config = cfg;
            _refillNow = cfg.Refill;
            var r = new Result { Stored = new(), Taken = new(), Short = new(), Kept = new() };
            ResetPouch(ud, pouch.AsSpan(), snap, "item", Cat.Item, ref r);
            return $"stored {r.Stored.Count} taken {r.Taken.Count} short [{string.Join(",", r.Short)}] kept [{string.Join(",", r.Kept)}]";
        }
        internal string TestResetIn(long ud, Item[] pouch, Item[] snap, Config cfg, bool ammo)
        {
            _config = cfg;
            _refillNow = cfg.Refill;
            var r = new Result { Stored = new(), Taken = new(), Short = new(), Kept = new() };
            ResetPouch(ud, pouch.AsSpan(), snap, ammo ? "ammo" : "item", ammo ? Cat.Ammo : Cat.Item, ref r);
            return $"stored [{string.Join(",", r.Stored.OrderBy(x => x))}] taken [{string.Join(",", r.Taken.OrderBy(x => x))}] short [{string.Join(",", r.Short.OrderBy(x => x))}] kept [{string.Join(",", r.Kept.OrderBy(x => x))}]";
        }
        internal static int TestParseKey(string s) => ParseKey(s);
#endif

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

            _refillNow = _config.Refill;
            var items = PouchSpan(u, ItemPouchOff, ItemPouchSlots);
            var ammo = PouchSpan(u, AmmoPouchOff, AmmoPouchSlots);
            Write($"RESET by {by} (snapshot from {_snapWhy}), stage {_stage}, action {ActionText()}");
            Write($"before items:{Describe(items)}");
            Write($"before ammo:{Describe(ammo)}");
            var r = new Result { Stored = new(), Taken = new(), Short = new(), Kept = new() };
            ResetPouch(u, items, _itemSnap, "item", Cat.Item, ref r);
            if (_config.Ammo && _ammoSnap != null) ResetPouch(u, ammo, _ammoSnap, "ammo", Cat.Ammo, ref r);
            Write($"after items:{Describe(items)}");
            Write($"after ammo:{Describe(ammo)}");
            string result = $"stored {r.Stored.Count} kinds, taken {r.Taken.Count}, short [{string.Join(",", r.Short)}], kept [{string.Join(",", r.Kept)}]";
            Write(result);

            if (!quiet)
            {
                if (r.Stored.Count == 0 && r.Taken.Count == 0 && r.Short.Count == 0 && r.Kept.Count == 0) Chat(_config.MessageSame);
                else
                {
                    var text = (_config.MessageDone ?? "").Replace("{stored}", r.Stored.Count.ToString()).Replace("{taken}", r.Taken.Count.ToString());
                    if (r.Short.Count > 0) text += (_config.MessageShort ?? "").Replace("{short}", r.Short.Count.ToString());
                    if (r.Kept.Count > 0) text += (_config.MessageKept ?? "").Replace("{kept}", r.Kept.Count.ToString());
                    Chat(text);
                }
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
                int n = 0;
                foreach (var s in p._itemSnap) if (s.Id == id) n += Math.Max(0, s.Count);
                if (n > 0 && !p._config.SendExtras) return -1;         // the reset keeps all of a departure item
                return n;
            }
            catch { return -1; }
        }

        // True when a reset would leave at least one item-pouch slot empty: slots holding an item the departure pouch did
        // not have (and that the item box can take) are freed, while Refill fills a slot for every departure item that has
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
                bool boxHasEmpty = BoxFind(u, Cat.Item, 0) >= 0;
                int freed = 0;
                var inPouch = new HashSet<int>();
                foreach (var s in pouch)
                {
                    if (s.Id <= 0 || s.Count <= 0) continue;
                    inPouch.Add(s.Id);
                    if (Untouchable(s.Id) || want.Contains(s.Id)) continue;
                    if (BoxFind(u, Cat.Item, s.Id) >= 0 || boxHasEmpty) freed++;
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
        // sPlayer (the hunters in the stage) and the network object (the quest session), for the multiplayer check.
        private const long RvaPlayerMgr = 0x500ECA0, RvaNet = 0x51C46B8;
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
        private int _questOverOuting = -1;          // the outing in which a quest end event came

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
        // still there, and the start contents may be the handed-out pouch).
        private int _fixedOuting = -1;
        private void PollBackupFlag()
        {
            if (!_out.Contains(_realStage) || _fixedOuting == _outingNo) return;
            long u = UserDataPtr();
            if (u == 0) return;
            int f = BackupFlag(u);
            if (f > 0) { _fixedOuting = _outingNo; Write($"outing {_outingNo}: the game holds a pouch backup (byte {f}); the key stays off for the rest of this outing"); }
        }
        // Why the key, Ctrl + the key and the Pickup All reset do nothing now (a quest with a fixed pouch), else null;
        // brief = the short reason for MessageNotNow.
        private string KeyFixedWhy(long u, out string brief)
        {
            brief = "a quest with a fixed pouch";
            string why = FixedQuestWhy(QuestNow(), OutingQuest());
            if (why != null) return why;
            int flag = BackupFlag(u);
            why = BackupFlagWhy(flag);
            if (why != null) { if (flag < 0) brief = "the save data could not be checked"; return why; }
            if (_fixedOuting == _outingNo) return "the game held a pouch backup earlier in this outing";
            brief = null;
            return null;
        }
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

        // Why this is multiplayer, else null: another hunter in the stage, or more than one member in the quest session.
        // A session that cannot be read counts as multiplayer.
        private string MultiplayerWhy()
        {
            long sp = ReadPtr(_exe + RvaPlayerMgr);
            if (sp == 0) return "no player manager";
            long me = PlayerPtr();
            for (int i = 0; i < 24; i++)
            {
                long p = ReadPtr(sp + 0x58 + i * 0x740L);
                if (p != 0 && p != me && ReadByte(p + 0xC, out var b) && (b & 0xE) != 0) return "another hunter in the stage";
            }
            long net = ReadPtr(_exe + RvaNet);
            long s0 = net != 0 ? ReadPtr(net + 0x258) : 0;
            long db0 = s0 != 0 ? ReadPtr(s0 + 0x10) : 0;
            if (db0 != 0 && ReadByte(db0 + 0xBFF0, out var on) && (on & 1) != 0)
            {
                var flags = new byte[16 * 0x130];
                if (!TryRead(db0 + 0x66D0, flags)) return "the quest session is not readable";
                int members = 0;
                for (int i = 0; i < 16; i++) if (flags[i * 0x130] != 0) members++;
                if (members > 1) return $"{members} members in the quest session";
            }
            return null;
        }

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
            if (_config.SendMaterialsAtFreeSlots <= 0 || !_config.SendMaterials || _matState != 1 || !_field.Contains(_realStage)) return;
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

        // Why the player is busy now (a menu locks the input, the game's own pickup runs or ran in the last 2 s), else null.
        private string PlayerBusyWhy(double now)
        {
            long pad = ReadPtr(_exe + RvaPad);
            if (pad == 0) return "no pad object";
            if (!ReadInt(pad + 0xE68, out int a) || !ReadInt(pad + 0xE88, out int b)) return "the pad object is not readable";
            if ((a & 2) != 0 || (b & 2) != 0) return "input locked (menu?)";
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
            Write($"materials on its own: OFF for this game start ({why}); the calls from Pickup All still work");
            try { Log.Warn($"[PouchResetKey] materials on its own is off until the game is restarted ({why}); the calls from Pickup All still work"); } catch { }
        }

        // Every 0.25 s poll in a field stage: when the material pouch has SendMaterialsAtFreeSlots free slots or fewer,
        // send the materials as a call from Pickup All would. "Not now" is tried again at the next poll (one log line per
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
            if (free > at) { _matAutoSame = null; _matAutoWhy = null; return; }
            // the kinds only (not the counts): a count that grows does not make a kept item sendable
            string key = _stage + ":" + string.Join(",", pouch.Where(it => it.Id != 0).Select(it => it.Id).OrderBy(i => i));
            if (key == _matAutoSame && now < _matAutoSameUntil) return;
            string gui = ReplaceWindowState();
            bool gap = now - _guiLookAt > 0.4;   // the window was not looked at in the poll before: count this as the first look
            _guiLookAt = now;
            if (gui != null) _guiClearAt = -1;
            else if (_guiClearAt < 0 || gap) { _guiClearAt = now; gui = "the replace window was closed only at this check (seen again first)"; }
            else if (now - _guiClearAt < 0.2) gui = "the replace window was closed only a moment ago";
            string why = MultiplayerWhy() ?? gui ?? PlayerBusyWhy(now) ?? MatNotNow(out _, QuestNow());
            if (why != null)
            {
                if (why != _matAutoWhy) { _matAutoWhy = why; Write($"MATERIALS on its own ({free} free slot(s)): not now: {why}"); }
                return;
            }
            _matAutoWhy = null;
            bool logOnly = _config.SendMaterialsLogOnly;
            string r = SendMaterialsNow(logOnly, $"PouchResetKey itself, {free} free slot(s)");
            if (r == null || logOnly) { _matAutoSame = key; _matAutoSameUntil = now + (logOnly ? 30 : 60); }
            if (logOnly) _matAutoNext = now + 30;
            else if (r != null && r.StartsWith("sent ", StringComparison.Ordinal)) _matAutoNext = now + 3;
        }

        private static string Hex(long v) => v < 0 ? "?" : "0x" + v.ToString("X");

        // Run once, when SendMaterials is on and the item data is loaded: the checks that must pass before anything is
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
                Write($"materials to the box: checks passed ({give}; {flags}); {(_config.SendMaterialsLogOnly ? "log only" : "materials are moved")}");
            }
            else MatOff($"{string.Join("; ", probs)} ({give}; {flags})");
        }

        // Turns the materials to the box off until the game is restarted, with one line in the SharpPluginLoader log.
        private void MatOff(string why)
        {
            _matState = -1;
            _matOff = why;
            Write($"materials to the box: OFF: {why}");
            try { Log.Warn($"[PouchResetKey] materials to the box is off until the game is restarted: {why}"); } catch { }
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
            string fixedQuest = FixedQuestWhy(quest, OutingQuest());
            if (fixedQuest != null) return fixedQuest;
            // 1.2.0: no multiplayer check here: Pickup All decides that (AutoSendMaterialsInMultiplayer); MatAuto checks it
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

        // A quest ended (complete, failed, abandoned, returned or left): no materials are sent for the rest of the outing.
        // Recorded also while the plugin is off.
        private void QuestOver(string what, int questId)
        {
            if (_out.Contains(_realStage)) _questOverOuting = _outingNo;   // 1.2.0: the arenas too (materials may go there)
            Write($"quest {what} {questId} in stage {_realStage} (outing {_outingNo})");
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
            if (_field.Contains(_realStage)) _questOverOuting = _outingNo;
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
        // A message of the key (Chat decides).
        private void Chat(string text)
        {
            if (_config == null || !_config.Chat) return;
            ChatRaw(text);
        }
        // The message itself, without the Chat setting (the materials have SendMaterialsChat).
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

        // ---------- main loop ----------
        private bool _keyDown;
        // True after OnUpdate returned early because Enabled was off (ModMenu can switch it while the game runs).
        private bool _wasOff;

        public void OnUpdate(float deltaTime)
        {
            // (with an unknown key the poll still runs, for ApiSendMaterials; the key part is skipped)
            if (_config == null || !_memOk) return;
            if (!_config.Enabled) { _wasOff = true; return; }
            bool down = false;
            try
            {
                double now = Now;
                if (_wasOff) { _wasOff = false; MatResync(); }
                if (now >= _nextPoll)
                {
                    _nextPoll = now + 0.25;
                    int s = ReadStage();
                    if (s != _stage)
                    {
                        Write($"stage {_stage} -> {s}");
                        // out of a stage not in _out into a stage of _out (a field stage or a key arena): remember the pouch once settled
                        if (_out.Contains(s) && !_out.Contains(_stage)) _snapDue = true;
                        if (!_out.Contains(s)) _snapDue = false;
                        // outings (for the materials to the box, the fixed-pouch mark and the arena key), without the stage numbers below
                        // 0 (no area data)
                        if (s >= 0 && s != _realStage)
                        {
                            if (_out.Contains(s) && !_out.Contains(_realStage)) { _outingNo++; _outingAt = now; Write($"outing {_outingNo} starts in stage {s}"); }
                            _realStage = s;
                        }
                        _stage = s;
                        _stageSince = now;
                    }
                    long p = PlayerPtr();
                    if (p != _player) { _player = p; _playerSince = now; }
                    if (_snapDue && Settled())
                    {
                        _snapDue = false;
                        if (!TakeSnapshot($"entered stage {_stage}")) { _itemSnap = null; _ammoSnap = null; _snapOuting = -1; }
                    }
                    try { PollBackupFlag(); } catch (Exception e) { Error("pouch backup flag", e); }
                    // materials to the box: the checks once; its own try, so that it never stops the rest of the update
                    try { if (_config.SendMaterials && _matState == 0) MatSetup(); }
                    catch (Exception e) { Error("materials setup", e); }
                    // materials to the box on its own, when the material pouch is nearly full
                    try { MatAuto(now); } catch (Exception e) { Error("materials on its own", e); }
                }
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
                            else if (TakeSnapshot("Ctrl+key")) Chat(_config.MessageRemembered);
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
            try { _itemSnap = null; _ammoSnap = null; _snapDue = false; _snapOuting = -1; _fixedOuting = -1; Write($"save slot {slot}: snapshot cleared"); }
            catch (Exception e) { Error("save slot", e); }
        }

        // A quest started (expeditions start none): the quest of this outing, for the fixed-pouch check (the key, the Pickup
        // All reset and the materials) and the arena key.
        public void OnQuestEnter(int questId)
        {
            try { _questAt = Now; _questIdIn = questId; Write($"quest enter {questId} (outing {_outingNo})"); }
            catch (Exception e) { Error("quest enter", e); }
        }

        // The quest end events: after one, no materials are sent in this outing.
        public void OnQuestComplete(int questId)
        {
            try { QuestOver("complete", questId); }
            catch (Exception e) { Error("quest complete", e); }
        }
        public void OnQuestFail(int questId)
        {
            try { QuestOver("fail", questId); }
            catch (Exception e) { Error("quest fail", e); }
        }
        public void OnQuestAbandon(int questId)
        {
            try { QuestOver("abandon", questId); }
            catch (Exception e) { Error("quest abandon", e); }
        }
        public void OnQuestReturn(int questId)
        {
            try { QuestOver("return", questId); }
            catch (Exception e) { Error("quest return", e); }
        }
        public void OnQuestLeave(int questId)
        {
            try { QuestOver("leave", questId); }
            catch (Exception e) { Error("quest leave", e); }
        }
    }
}
