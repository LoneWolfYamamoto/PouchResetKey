// Pouch Reset Key (PouchResetKey) 1.0.0
// SharpPluginLoader 2.0.0 plugin for Monster Hunter: World Iceborne 15.23 (build 421810).
//
// One key (PageDown by default) puts the item pouch and the ammo pouch back to what they held when the hunter went
// out to the field (quest or expedition), like applying the item loadout again, with no menu and no confirmation:
//   - Items that were not there at the start, and (SendExtras) counts above the start count, go to the item box.
//   - Items that were used up are taken back from the item box (Refill, on by default), up to the start count.
//   - The material pouch is not touched.
//   - Supply items, and the items the game always keeps in the pouch (Normal Ammo 1, Close-range Coating, the tools,
//     mantles, boosters and Palico gadgets), are left as they are.
//   - The box section follows from the pouch, as the game itself sorts them: items of the item pouch go to (and come
//     from) the item section of the item box, ammo and coatings of the ammo pouch the ammo section.
// Counts are per item id over the whole pouch, so an item that moved to another slot is not moved again.
// Ctrl + the key remembers the pouch as it is now instead, as the contents to go back to.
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
//   They use primitive types only (each plugin has its own load context) and do nothing when the plugin is off, on
//   another game build, outside FieldStages, before the start contents are remembered, or when the key name is unknown.
//
// The start contents are remembered SettleSeconds after the stage number (sMhArea+0xD328) changed from a non-field
// to a field stage. The game writes that number at the start of the stage change, so this is about 2 s into the
// loading screen, not after the hunter appears; the pouch does not change during the load, so the contents are the
// departure pouch either way.
// It works only in the stages listed in FieldStages (the regions, the Guiding Lands and the special quest maps; not the
// arenas 201/202, where challenge quests hand out a fixed pouch, nor the towns, rooms or the training area), only after
// the stage number and the player object have been the same for SettleSeconds, and only when the save data checks
// pass. The key can therefore work in the later part of a loading screen; nothing changes the pouch then.
//
// The key is read with the Windows function GetAsyncKeyState whenever the game window is in front, also while the chat
// input or a menu is open. That is why the default key is one that is not used for typing.
//
// Save data layout (offsets from the cUserData object of the current save slot, build 421810): item pouch +0x38080
// (24 slots), ammo pouch +0x38200 (16 slots), item box sections: item +0x38A08 (200), ammo +0x39688 (200), material
// +0x3A308 (1250), misc +0x3F128 (500). Every slot is 16 bytes (vtable, id, count). Only the item and ammo sections of
// the box are used.
// Safety: the save data pointer is checked (save slot 0-2, cUserData size from the game's type information, non-zero
// base) and every section that is used is read with ReadProcessMemory and checked before anything is touched. Writes
// happen only on the key press (in this plugin's OnUpdate) or when Pickup All calls ApiResetNow (from its own update),
// so always on the game thread; only for Id and Count (never the vtable), and only if the exe is build 421810 (PE
// timestamp 0x66D13CB6). A box slot that is not in a normal state is never written.
using System;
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
        // Stage numbers where the plugin works (from HunterPie's stage list): 101-105 the five regions, 106-107 the Great
        // Ravine, 108 Hoarfrost Reach, 109 the Guiding Lands, 203/411 the Siege areas, 403 Ley Line Corridor, 405 the
        // Confluence, 406 the special Ancient Forest, 409 El Dorado, 412-413 Origin Isle, 415-416 Secluded Valley,
        // 417 Castle Schrade. Not 201/202 (arenas), 0 (title), 301-306 (towns), 501-506 (rooms, training area).
        public List<int> FieldStages { get; set; } = new() { 101, 102, 103, 104, 105, 106, 107, 108, 109, 203, 403, 405, 406, 409, 411, 412, 413, 415, 416, 417 };
        // Write what the plugin does to its own log file (nativePC\plugins\CSharp\PouchResetKey\logs\, a new file at every
        // game start). false = no log file and no logs folder; only the "loaded" line and errors go to the
        // SharpPluginLoader log.
        public bool WriteLog { get; set; } = false;
    }

    public class Plugin : IPlugin
    {
        public string Name => "PouchResetKey";
        public string Author => "LoneWolfYamamoto";
        private const string Ver = "1.0.0";

        // (The optional menu mod ModMenu reads _config by reflection; keep the name.)
        private Config _config;
        private HashSet<int> _field = new();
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
                try
                {
                    _config = ConfigManager.GetConfig<Config>(this);
                    ConfigManager.SaveConfig<Config>(this);
                }
                catch (Exception e)
                {
                    Log.Warn($"[PouchResetKey] could not read the config, using defaults: {e.Message}");
                    _config = new Config();
                }
                if (_config.WriteLog) OpenLog();
                _field = new HashSet<int>(_config.FieldStages ?? new());
                _vk = ParseKey(_config.Key);
                if (_config.SettleSeconds < 0.5f) _config.SettleSeconds = 0.5f;

                long exe = 0;
                try { exe = Process.GetCurrentProcess().MainModule?.BaseAddress.ToInt64() ?? 0; } catch { }
                uint stamp = 0;
                if (exe != 0 && ReadInt(exe + 0x3C, out var lfanew) && lfanew > 0 && lfanew < 0x1000 && ReadInt(exe + lfanew + 8, out var ts)) stamp = (uint)ts;
                _memOk = stamp == 0x66D13CB6;

                var msg = $"loaded {Ver}: enabled={_config.Enabled}, key={_config.Key} (vk 0x{_vk:X2}), refill={_config.Refill}, extras={_config.SendExtras}, " +
                          $"ammo={_config.Ammo}, settle={_config.SettleSeconds:0.0}s, fields={string.Join(",", _field)}, " +
                          $"timestamp=0x{stamp:X8} ({(_memOk ? "421810, on" : "NOT 421810, OFF")}), log={(_w != null ? "on" : "off")}";
                Log.Info("[PouchResetKey] " + msg);
                Write(msg);
                if (_vk == 0)
                {
                    Log.Warn($"[PouchResetKey] the key '{_config.Key}' is not known, the plugin does nothing");
                    Write($"the key '{_config.Key}' is not known, the plugin does nothing");
                }
                _live = this;   // for the Pickup All entry points
            }
            catch (Exception e)
            {
                _memOk = false;
                try { Log.Error($"[PouchResetKey] load failed, the plugin does nothing: {e.GetType().Name}: {e.Message}"); } catch { }
            }
        }

        public void OnUnload()
        {
            if (_live == this) _live = null;   // for the Pickup All entry points
            try { Write("unload"); _w?.Dispose(); } catch { }
            _w = null;
        }

        // ---------- snapshot ----------
        private Item[] _itemSnap, _ammoSnap;
        private string _snapWhy;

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
            Write($"SNAPSHOT ({why}) items:{Describe(_itemSnap)}");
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
            if (!_field.Contains(_stage)) { if (!quiet) Chat(_config.MessageNotHere); Write($"{by}: stage {_stage} is not a field stage, nothing done"); return null; }
            if (!Settled()) { Write($"{by}: not settled yet (loading?), nothing done"); return null; }
            if (_itemSnap == null || _snapDue) { if (!quiet) Chat(_config.MessageNoSnapshot); Write($"{by}: no snapshot yet"); return null; }
            long u = UserDataPtr();
            if (!LayoutOk(u, out var bad)) { Write($"{by}: {bad}, nothing done"); return null; }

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
        private bool ApiReady => _config != null && _config.Enabled && _memOk && _vk != 0 && _field.Contains(_stage) && Settled() && _itemSnap != null && !_snapDue;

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
        private unsafe void Chat(string text)
        {
            if (_config == null || !_config.Chat || string.IsNullOrEmpty(text)) return;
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
        // Stage number: an int in the sMhArea singleton at +0xD328 (build 421810).
        private int ReadStage()
        {
            try
            {
                var area = SingletonManager.GetSingleton("sMhArea");
                if (area == null || area.Instance == 0) return -1;
                return ReadInt(area.Instance + 0xD328, out var s) ? s : -1;
            }
            catch { return -1; }
        }
        private static long PlayerPtr() { try { var p = Player.MainPlayer; return p == null ? 0 : p.Instance; } catch { return 0; } }
        private bool Settled()
        {
            double now = Now, need = _config.SettleSeconds;
            return _player != 0 && now - _playerSince >= need && now - _stageSince >= need;
        }

        // ---------- main loop ----------
        private bool _keyDown;

        public void OnUpdate(float deltaTime)
        {
            if (_config == null || !_config.Enabled || !_memOk || _vk == 0) return;
            bool down = false;
            try
            {
                double now = Now;
                if (now >= _nextPoll)
                {
                    _nextPoll = now + 0.25;
                    int s = ReadStage();
                    if (s != _stage)
                    {
                        Write($"stage {_stage} -> {s}");
                        // out of a non-field stage into a field stage: remember the pouch once settled
                        if (_field.Contains(s) && !_field.Contains(_stage)) _snapDue = true;
                        if (!_field.Contains(s)) _snapDue = false;
                        _stage = s;
                        _stageSince = now;
                    }
                    long p = PlayerPtr();
                    if (p != _player) { _player = p; _playerSince = now; }
                    if (_snapDue && Settled())
                    {
                        _snapDue = false;
                        if (!TakeSnapshot($"entered stage {_stage}")) { _itemSnap = null; _ammoSnap = null; }
                    }
                }

                // The key counts only while the game window is in front (also when the chat input or a menu is open).
                down = GameInFront() && (GetAsyncKeyState(_vk) & 0x8000) != 0;
                if (down && !_keyDown)
                {
                    bool ctrl = (GetAsyncKeyState(VkControl) & 0x8000) != 0;
                    if (ctrl)
                    {
                        if (!_field.Contains(_stage)) { Chat(_config.MessageNotHere); Write($"Ctrl+key: stage {_stage} is not a field stage"); }
                        else if (!Settled()) Write("Ctrl+key: not settled yet");
                        else if (TakeSnapshot("Ctrl+key")) Chat(_config.MessageRemembered);
                    }
                    else DoReset(false, "key");
                }
            }
            catch (Exception e) { Error("update", e); }
            _keyDown = down;
        }

        public void OnSelectSaveSlot(int slot)
        {
            try { _itemSnap = null; _ammoSnap = null; _snapDue = false; Write($"save slot {slot}: snapshot cleared"); }
            catch (Exception e) { Error("save slot", e); }
        }
    }
}
