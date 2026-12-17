using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace Tide
{
    public class Catch
    {
        public int Id, Serial, Length, Price;
        public bool InTank, Shiny, Altered;
    }

    public class Bite
    {
        public int Id, Rank;
        public bool Item, Night;
        public double Delay;
    }

    [XmlRoot("Tide")]
    public partial class Game
    {
        public const int Capacity = 300, TankCapacity = 24;
        public static readonly int[] Costs = { 0, 260, 820, 2200, 5200 };
        static readonly int[] RodCosts = { 120, 360, 940, 2100, 4500 };
        static readonly int[] RarityPrice = { 12, 26, 60, 145, 360 };
        static readonly int[] ZoneRate = { 100, 140, 190, 250, 330 };
        static readonly int[] Lengths = {
            15, 22, 24, 36, 58, 67, 135, 255,
            12, 18, 26, 47, 36, 22, 32, 140,
            36, 42, 68, 91, 178, 216, 204, 392,
            19, 30, 45, 104, 136, 116, 90, 315,
            21, 26, 80, 122, 174, 272, 240, 168
        };

        [XmlAttribute] public int Version;
        public List<Catch> Fish = new List<Catch>();
        public int[] Records = new int[40], Counts = new int[40];
        public bool[] Unlocked = { true, false, false, false, false };
        public int Coins, Zone, Rod, Theme, Total;
        public int[] Items = new int[20], Found = new int[20];
        public int[] Gear = { -1, -1, -1, -1 };
        public int UiSize = 1, Attempts;
        public bool Auto = true, Sound = false, Top = true, Compact = false;
        public int DockPosition = -1;
        [XmlIgnore] public bool SaveRecovered { get; private set; }
        string path, legacySnapshot;
        bool badMain, planned;
        readonly Random random = new Random(Guid.NewGuid().GetHashCode());

        public int TankCount
        {
            get { int n = 0; foreach (Catch f in Fish) if (f.InTank) n++; return n; }
        }
        public int BagCount { get { return Fish.Count - TankCount; } }
        public int Seen
        {
            get { int n = 0; foreach (int r in Records) if (r > 0) n++; return n; }
        }
        public static int Rarity(int id) { int k = id % 8; return k < 6 ? k / 2 : k - 3; }
        public static int BaseLength(int id) { return Lengths[id]; }
        public static int BasePrice(int id) { return (RarityPrice[Rarity(id)] * ZoneRate[id / 8] + 50) / 100; }
        public int UpgradeCost { get { return Rod < RodCosts.Length ? RodCosts[Rod] : -1; } }

        public bool Upgrade()
        {
            int cost = UpgradeCost;
            if (cost < 0 || Coins < cost) return false;
            Coins -= cost;
            Rod++;
            return true;
        }

        public bool Travel(int zone)
        {
            if (zone < 0 || zone >= Costs.Length) return false;
            if (!Unlocked[zone])
            {
                if (Coins < Costs[zone]) return false;
                Coins -= Costs[zone];
                Unlocked[zone] = true;
            }
            Zone = zone;
            return true;
        }

        // Each pair contains one daylight and one nighttime species.
        // In the abyss the lanternfish, ghost jelly and nightmare ray all hunt by night.
        static readonly int[] DayOffset = {
            0, 3, 4,  1, 2, 5,  1, 3, 4,  1, 3, 5,  0, 3, 4
        };
        static readonly int[] DelayLow = { 21, 33, 47, 68, 92 };
        static readonly int[] DelayHigh = { 42, 59, 83, 113, 155 };
        static readonly int[] CoatBonus = { 0, 3, 5, 7 };
        static readonly int[] ScarfBonus = { 0, 4, 7, 10 };
        static readonly int[] RodBonus = { 0, 8, 14, 20 };

        public static int Habit(int id)
        {
            if (id < 0 || id >= 40 || Rarity(id) >= 3) return 0;
            return id % 8 == DayOffset[id / 8 * 3 + Rarity(id)] ? 1 : 2;
        }

        int EquipmentTier(int slot)
        {
            int id = Gear[slot];
            return (id < 8 || id > 19 || Items[id] < 1 || Loot.Slot(id) != slot)
                ? 0 : 1 + (id - 8) % 3;
        }

        public double WaitFactor
        {
            get { return Math.Pow(0.89, Rod) * (100 - RodBonus[EquipmentTier(3)]) / 100.0; }
        }

        public int HookRate(bool manual)
        {
            return manual ? 92 + CoatBonus[EquipmentTier(0)] : 28 + ScarfBonus[EquipmentTier(2)];
        }

        public bool Hook(bool manual)
        {
            if (Attempts < int.MaxValue) ++Attempts;
            return random.Next(100) < HookRate(manual);
        }

        public int[] Odds()
        {
            int levels = Rod + EquipmentTier(1);
            int[] odds = { 80 - 2 * levels, 10, 6, 3, 1 };
            for (int step = 1; step <= levels; ++step)
            {
                ++odds[1];
                ++odds[step % 4 == 0 ? 4 : (step % 2 == 0 ? 3 : 2)];
            }
            return odds;
        }

        public Bite Plan(bool night)
        {
            Bite bite = new Bite { Night = night };
            int kind = random.Next(100), roll = random.Next(100);
            bite.Item = kind < 24;
            if (bite.Item)
            {
                if (kind < 10) bite.Id = random.Next(4);
                else if (kind < 17) bite.Id = roll < 50 ? 4 : roll < 80 ? 5 : roll < 95 ? 6 : 7;
                else bite.Id = 8 + random.Next(4) * 3 + (roll < 56 ? 0 : roll < 87 ? 1 : 2);
                bite.Rank = Loot.Ranks[bite.Id];
            }
            else
            {
                int[] weights = Odds();
                int rank = 0;
                while (rank < 4 && roll >= weights[rank]) roll -= weights[rank++];
                int slot = rank < 3 ? DayOffset[Zone * 3 + rank] : rank + 3;
                if (night && rank < 3) slot ^= 1;
                bite.Id = Zone * 8 + slot;
                bite.Rank = rank;
            }
            bool first = !planned && Total == 0 && Attempts == 0;
            planned = true;
            int lo = DelayLow[bite.Rank], hi = DelayHigh[bite.Rank];
            bite.Delay = first ? 6 + 6 * random.NextDouble() :
                (lo + (hi - lo) * random.NextDouble()) * WaitFactor;
            return bite;
        }

        public bool Equip(int id)
        {
            if (id < 8 || id >= Items.Length || Items[id] < 1) return false;
            int slot = Loot.Slot(id);
            Gear[slot] = Gear[slot] == id ? -1 : id;
            return true;
        }

        public bool SellItem(int id)
        {
            if (id < 0 || id >= Items.Length || Items[id] <= 0 ||
                (Items[id] == 1 && id >= 8 && Gear[Loot.Slot(id)] == id) ||
                Loot.Prices[id] > int.MaxValue - Coins) return false;
            Items[id]--;
            Coins += Loot.Prices[id];
            return true;
        }

        public int SellJunk()
        {
            long sum = 0;
            for (int i = 0; i < 4; ++i) sum += (long)Items[i] * Loot.Prices[i];
            if (sum > int.MaxValue - Coins) return 0;
            Array.Clear(Items, 0, 4);
            Coins += (int)sum;
            return (int)sum;
        }

        public Catch Land(Bite plan, bool manual)
        {
            if (plan == null || plan.Id < 0) return null;
            int id = plan.Id;
            if (plan.Item)
            {
                if (id < Items.Length && Found[id] < int.MaxValue)
                {
                    ++Items[id];
                    ++Found[id];
                }
                return null;
            }
            if (id >= 40 || BagCount >= Capacity || Total == int.MaxValue) return null;
            bool shiny = random.Next(1000) < (manual ? 32 : 16) + Rod * 2;
            double ratio = 0.48 + 0.56 * (random.NextDouble() + random.NextDouble());
            if (random.Next(40) == 0) ratio += 0.55;
            int length = (int)Math.Round(BaseLength(id) * ratio);
            int price = (int)Math.Round(BasePrice(id) *
                Math.Pow((double)length / BaseLength(id), 1.45) * (shiny ? 2.5 : 1.0));
            Catch f = new Catch { Id = id, Serial = ++Total, Length = length,
                                  Shiny = shiny, Price = Math.Max(1, price) };
            Counts[id]++;
            Records[id] = Math.Max(Records[id], length);
            Fish.Insert(0, f);
            return f;
        }

        public bool Move(Catch f)
        {
            if (f == null || !Fish.Contains(f)) return false;
            if (f.InTank ? BagCount >= Capacity : TankCount >= TankCapacity) return false;
            f.InTank = !f.InTank;
            return true;
        }

        public bool Sell(Catch f)
        {
            if (f == null || f.InTank || f.Price > int.MaxValue - Coins || !Fish.Remove(f)) return false;
            Coins += f.Price;
            return true;
        }

        // Preserve display, shiny and altered fish, and at least one longest specimen per species.
        // A protected fish wins a size tie so ordinary copies in the bag can be safely sold.
        int Extras(bool commit)
        {
            Catch[] keep = new Catch[40];
            foreach (Catch f in Fish)
            {
                Catch current = keep[f.Id];
                if (current == null || f.Length > current.Length ||
                    (f.Length == current.Length && (f.Shiny || f.InTank || f.Altered))) keep[f.Id] = f;
            }
            int value = 0;
            for (int i = Fish.Count - 1; i >= 0; --i)
            {
                Catch f = Fish[i];
                if (f.Shiny || f.InTank || f.Altered || keep[f.Id] == f || f.Price > int.MaxValue - Coins - value) continue;
                value += f.Price;
                if (commit) Fish.RemoveAt(i);
            }
            if (commit) Coins += value;
            return value;
        }

        public int ExtrasValue() { return Extras(false); }
        public int SellExtras() { return Extras(true); }

        // Do not install a partially parsed save. The previous snapshot is always read as a unit.
        bool Valid()
        {
            if (Version != 2 || Fish == null || Fish.Count > Capacity + TankCapacity ||
                Counts == null || Counts.Length != 40 || Records == null || Records.Length != 40 ||
                Unlocked == null || Unlocked.Length != 5 || !Unlocked[0] ||
                Zone < 0 || Zone > 4 || !Unlocked[Zone] || Rod < 0 || Rod > 5 ||
                Items == null || Items.Length != 20 || Found == null || Found.Length != 20 ||
                Gear == null || Gear.Length != 4 || UiSize < 0 || UiSize > 2 || Attempts < 0 ||
                Theme < 0 || Theme > 2 || Coins < 0 || Total < 0) return false;
            for (int i = 0; i < Items.Length; i++)
                if (Items[i] < 0 || Found[i] < Items[i]) return false;
            for (int i = 0; i < Gear.Length; i++)
                if (Gear[i] != -1 && EquipmentTier(i) == 0) return false;
            long sum = 0;
            for (int i = 0; i < 40; ++i)
            {
                if (Counts[i] < 0 || Records[i] < 0 || Records[i] > 10000 ||
                    (Counts[i] == 0) != (Records[i] == 0)) return false;
                sum += Counts[i];
            }
            if (sum != Total) return false;
            int[] owned = new int[40];
            HashSet<int> serials = new HashSet<int>();
            foreach (Catch f in Fish)
            {
                if (f == null || f.Id < 0 || f.Id >= 40 || f.Length < 1 || f.Length > Records[f.Id] ||
                    f.Price <= 0 || f.Price > 100000 || f.Serial < 1 || f.Serial > Total ||
                    !serials.Add(f.Serial) || ++owned[f.Id] > Counts[f.Id]) return false;
            }
            return TankCount <= TankCapacity && BagCount <= Capacity;
        }

        static readonly Lazy<XmlSerializer> Codec =
            new Lazy<XmlSerializer>(() => new XmlSerializer(typeof(Game)));

        static Game ReadSave(string file)
        {
            try
            {
                if (!File.Exists(file)) return null;
                XmlReaderSettings settings = new XmlReaderSettings {
                    DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                    MaxCharactersInDocument = 512 * 1024
                };
                using (FileStream stream = File.OpenRead(file))
                using (XmlReader reader = XmlReader.Create(stream, settings))
                {
                    Game data = (Game)Codec.Value.Deserialize(reader);
                    if (data != null && data.Version == 1)
                    {
                        data.Version = 2;
                        data.Attempts = data.Total;
                        data.UiSize = 1;
                        data.Items = new int[20];
                        data.Found = new int[20];
                        data.Gear = new int[] { -1, -1, -1, -1 };
                        data.legacySnapshot = file;
                    }
                    return data != null && data.Valid() ? data : null;
                }
            }
            catch (Exception) { return null; }
        }

        public static Game Load(string path)
        {
            if (String.IsNullOrWhiteSpace(path)) return new Game { Version = 2 };
            Game result = ReadSave(path);
            if (result == null)
            {
                result = ReadSave(path + ".bak") ?? ReadSave(path + ".v1.bak");
                bool restored = result != null;
                if (!restored) result = new Game { Version = 2 };
                result.badMain = File.Exists(path);
                result.SaveRecovered = restored;
            }
            result.path = path;
            return result;
        }

        public bool Save()
        {
            if (String.IsNullOrWhiteSpace(path)) return false;
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                if (!Valid()) return false;
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
                if (legacySnapshot != null && !File.Exists(path + ".v1.bak"))
                    File.Copy(legacySnapshot, path + ".v1.bak");
                using (FileStream stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    Codec.Value.Serialize(stream, this);
                    stream.Flush(true);
                }
                if (File.Exists(path))
                {
                    File.Replace(temp, path, path + (badMain ? ".broken" : ".bak"));
                }
                else
                {
                    File.Move(temp, path);
                    if (!File.Exists(path + ".bak")) File.Copy(path, path + ".bak");
                }
                badMain = false;
                legacySnapshot = null;
                return true;
            }
            catch (Exception) { return false; }
            finally { try { if (File.Exists(temp)) File.Delete(temp); } catch (Exception) { } }
        }
    }
}
