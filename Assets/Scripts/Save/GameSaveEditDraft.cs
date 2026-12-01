using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

// The ordinary save writer uses packed little-endian fields, including a two-byte header level.
internal sealed class GameSaveEditDraft
{
    const int GoldOffset = 4 + 2 + 5 * 4 + 10 * 4 + 4;
    const int UnitsOffset = GoldOffset + 4 + GameDefine.MAX_GAMEDATA * 4;
    const int Equipment = 20 + (int)GameSpiritType.Count * 2;
    const int Inventory = Equipment + 10;
    const int RecordSize = Inventory + GameDefine.MAX_SLOT * 4;
    const int CoreSize = UnitsOffset + GameDefine.MAX_USER * RecordSize + GameDefine.MAX_ITEMBAG * 2;
    const int Size = 3000;
    const short Empty = GameDefine.INVALID_ID;
    readonly byte[] original;
    readonly byte[] draft;
    internal readonly List<int> Party = new List<int>();
    internal readonly int Slot;
    internal bool Changed { get { return !original.SequenceEqual(draft); } }
    internal int Stage { get { return BitConverter.ToInt32(original, 0); } }

    internal static string PathFor(int slot)
    {
        if (slot < 0 || slot >= GameDefine.MAX_SAVE) throw new ArgumentOutOfRangeException(nameof(slot));
        return Path.Combine(GameSetting.PersistentDataPath, "Save" + slot + ".dat");
    }

    internal GameSaveEditDraft(int slot, byte[] bytes)
    {
        Slot = slot;
        if (bytes.Length != Size || BitConverter.ToInt32(bytes, 0) <= 0 ||
            BitConverter.ToInt32(bytes, 0) >= GameDefine.MAX_STAGE)
            throw new InvalidDataException("普通存档格式或章节无效。");
        original = (byte[])bytes.Clone();
        draft = (byte[])bytes.Clone();
        for (int i = 0; i < GameDefine.MAX_USER; i++)
        {
            if (i != 0 && Read(i, Equipment + 6) <= 0) continue;
            if (UnitId(i) != i) throw new InvalidDataException("人物记录无效。");
            Party.Add(i);
        }
        GameSkillSaveExtension.CheckAndRefreshDigest(original, draft, CoreSize);
    }

    internal void Reset() { Array.Copy(original, draft, Size); }
    static int At(int unit, int field) { return UnitsOffset + RecordSize * unit + field; }
    short Read(int unit, int field, bool initial = false) { return BitConverter.ToInt16(initial ? original : draft, At(unit, field)); }
    void Write(int unit, int field, short value)
    {
        if (!Party.Contains(unit)) throw new InvalidOperationException("只能编辑当前队员。");
        BitConverter.GetBytes(value).CopyTo(draft, At(unit, field));
    }
    internal int UnitId(int unit) { return Read(unit, 0); }
    internal const int Gold = 0, Health = 1, Mana = 2;
    static int StatField(int stat) { return stat == Health ? 6 : 8; }
    internal int Value(int unit, int stat, bool initial = false)
    {
        byte[] bytes = initial ? original : draft;
        return stat == Gold ? BitConverter.ToInt32(bytes, GoldOffset) : BitConverter.ToInt16(bytes, At(unit, StatField(stat)));
    }

    internal void Adjust(int unit, int stat, int difference)
    {
        int initial = Value(unit, stat, true);
        if (stat == Mana && initial == 0) return;
        int minimum = stat == Health ? 1 : 0;
        // Reserve headroom for normal growth, purchases and battle rewards after editing.
        int maximum = Math.Max(initial, stat == Gold ? 9999999 : 9999);
        int value = (int)Math.Max(minimum, Math.Min(maximum, (long)Value(unit, stat) + difference));
        if (stat == Gold) BitConverter.GetBytes(value).CopyTo(draft, GoldOffset);
        else Write(unit, StatField(stat), (short)value);
    }

    internal short Item(int unit, int slot, bool initial = false) { return Read(unit, Inventory + slot * 2, initial); }
    internal short Equipped(int unit, GameItemType type, bool initial = false) { return Read(unit, Equipment + ((int)type - 1) * 2, initial); }
    internal int Find(int unit, short id)
    {
        for (int i = 0; i < GameDefine.MAX_SLOT; i++) if (Item(unit, i) == id) return i;
        return -1;
    }
    internal bool Worn(int unit, int slot)
    {
        short id = Item(unit, slot);
        if (id == Empty || Find(unit, id) != slot) return false;
        for (int t = 1; t < (int)GameItemType.Count; t++)
            if (Equipped(unit, (GameItemType)t) == id) return true;
        return false;
    }

    internal void SetItem(int unit, int slot, short id)
    {
        if (slot < 0 || slot >= GameDefine.MAX_SLOT || Worn(unit, slot))
            throw new InvalidOperationException("请先换下当前装备。");
        if (id != Empty && GameItemData.instance.getData(id) == null)
            throw new InvalidOperationException("物品无效。");
        if (id != Empty && Item(unit, slot) == Empty && Find(unit, Empty) != slot)
            throw new InvalidOperationException("请使用第一个空格添加物品。");
        if (id == Empty)
        {
            for (int i = slot; i + 1 < GameDefine.MAX_SLOT; i++)
                Write(unit, Inventory + i * 2, Item(unit, i + 1));
            slot = GameDefine.MAX_SLOT - 1;
        }
        Write(unit, Inventory + slot * 2, id);
    }

    internal void Equip(int unit, GameItemType type, short id, int replacement)
    {
        if (type <= GameItemType.Item || type >= GameItemType.Count) throw new ArgumentOutOfRangeException(nameof(type));
        if (id == Empty)
        {
            if (type != GameItemType.Accessory) throw new InvalidOperationException("武器和防具须直接换装。");
        }
        else
        {
            GameItem item = GameItemData.instance.getData(id);
            if (item == null || item.ItemType != type || !item.canEquip(UnitId(unit)))
                throw new InvalidOperationException("此人物无法穿戴该装备。");
            if (Find(unit, id) < 0)
            {
                int slot = Find(unit, Empty);
                SetItem(unit, slot >= 0 ? slot : replacement, id);
            }
        }
        Write(unit, Equipment + ((int)type - 1) * 2, id);
    }

    internal void Save(int target, byte[] expected)
    {
        if (!File.ReadAllBytes(PathFor(Slot)).SequenceEqual(original))
            throw new IOException("源存档已变化，请重新打开。");
        byte[] output = (byte[])draft.Clone();
        GameSkillSaveExtension.CheckAndRefreshDigest(original, output, CoreSize);
        Install(target, output, expected, true);
    }
    internal static void Restore(int slot, byte[] expected, byte[] backup)
    {
        if (!File.ReadAllBytes(PathFor(slot) + ".bak").SequenceEqual(backup))
            throw new IOException("备份已变化，请重新选择。");
        Install(slot, backup, expected, false);
    }
    static void Install(int slot, byte[] output, byte[] expected, bool keepBackup)
    {
        string path = PathFor(slot);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(output, 0, output.Length);
                stream.Flush(true);
            }
            byte[] check = File.ReadAllBytes(temp);
            if (!check.SequenceEqual(output)) throw new IOException("存档回读失败。");
            new GameSaveEditDraft(slot, check);
            if (expected == null) File.Move(temp, path);
            else
            {
                if (!File.ReadAllBytes(path).SequenceEqual(expected))
                    throw new IOException("目标存档已变化，请重新选择。");
                File.Replace(temp, path, keepBackup ? path + ".bak" : null);
            }
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
