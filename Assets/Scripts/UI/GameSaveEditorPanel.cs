using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Runtime UGUI overlay owned by the title input controller. No scene or prefab dependencies.
internal sealed class GameSaveEditorPanel
{
    enum Page { Closed, Entry, Sources, Edit, Catalogue, Replacement, Targets, Confirm, Message }
    sealed class Control
    {
        internal RectTransform rect;
        internal Image image;
        internal Action action;
        internal bool repeat;
    }
    const int Width = 900, Height = 510, PageSize = 12;
    static readonly Color Background = new Color32(10, 19, 35, 255);
    static readonly Color Paper = Color.white;
    static readonly Color Normal = new Color32(38, 52, 72, 255);
    static readonly Color Selected = new Color32(0, 101, 223, 255);
    static readonly Color Disabled = new Color32(38, 46, 68, 184);
    const string Increase = "#FF918E", Decrease = "#77EDAA", Replacement = "#FFF096";
    static readonly string[] Types = { "道具", "武器", "防具", "饰品" };
    static readonly string[] Stats = { "队伍金钱", "基础体力", "基础术力" };
    static readonly int[][] Steps = { new[] { 1, 100, 1000, 10000 }, new[] { 1, 10, 100 }, new[] { 1, 10, 100 } };
    readonly int[] stepIndex = { 1, 0, 0 };
    readonly List<Control> controls = new List<Control>();
    RectTransform root, sheet, titleFrame, saveRow;
    Camera sourceCamera;
    Canvas canvas;
    RectTransform panelBackground;
    float backgroundHeight, pixelsPerPoint = 1f;
    const float VerticalPadding = 8f;
    const int EntryWidth = 160, EntryHeight = 52;
    const float EntryTitleHeightRatio = .8f;

#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern IntPtr UnityGetGLView();
    [System.Runtime.InteropServices.DllImport("/usr/lib/libobjc.A.dylib")]
    static extern IntPtr sel_registerName(string name);
    [System.Runtime.InteropServices.DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
    static extern double ReadCGFloat(IntPtr receiver, IntPtr selector);
#endif
    readonly Vector3[] corners = new Vector3[4];
    Font font;
    Page page, returnPage;
    int focus, pressed = -1, partyIndex, itemSlot, filter, cataloguePage;
    float nextRepeat;
    bool dirty, heldKey, repeated;
    GameSaveEditDraft draft;
    GameItemType equipType;
    GameItem pending;
    Action confirmed;
    string message;
    byte[][] slots;
    int Unit { get { return draft.Party[partyIndex]; } }

    internal void Dispose() { if (root != null) UnityEngine.Object.Destroy(root.gameObject); }
    static bool Down(GameInputCode code) { return GameInputManager.getKeyDown(code); }

    internal bool HandleFrame()
    {
        GameSLUI sl = GameSLUI.instance;
        bool visible = sl != null && sl.IsShow && sl.Type == GameSLType.Load &&
            !sl.IsFadeIn && !sl.IsShowAskUI && !GameBlackUI.instance.IsShow;
        if (!visible)
        {
            if (page != Page.Closed) { Go(Page.Closed); root.gameObject.SetActive(false); draft = null; }
            return false;
        }
        if (page == Page.Closed)
        {
            if (root == null) CreateCanvas(sl);
            root.gameObject.SetActive(true);
            Go(Page.Entry);
        }
        Layout();
        if (dirty) Draw();
        bool modal = page != Page.Entry;
        if (!modal && Down(GameInputCode.Right)) { Run(OpenSelected); return true; }
        if (Pointer()) return true;
        if (!modal) return false;
        if (Down(GameInputCode.Cancel)) { Back(); return true; }
        if (Down(GameInputCode.Left)) Move(Vector2.left);
        if (Down(GameInputCode.Right)) Move(Vector2.right);
        if (Down(GameInputCode.Up)) Move(Vector2.up);
        if (Down(GameInputCode.Down)) Move(Vector2.down);
        if (Down(GameInputCode.Confirm) && controls.Count > 0)
        {
            heldKey = controls[focus].repeat;
            nextRepeat = Time.unscaledTime + .45f;
            Run(controls[focus].action);
        }
        else if (heldKey && controls.Count > 0 && controls[focus].repeat && GameInputManager.getKey(GameInputCode.Confirm))
        {
            if (Time.unscaledTime >= nextRepeat) { Run(controls[focus].action); nextRepeat = Time.unscaledTime + .08f; }
        }
        else heldKey = false;
        return true;
    }

    void CreateCanvas(GameSLUI sl)
    {
        root = new GameObject("Save editor", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<RectTransform>();
        canvas = root.GetComponent<Canvas>();
        canvas.pixelPerfect = true;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        font = SwordsmanIosChineseFont.Font;
        if (font == null) font = sl.transform.Find("text").GetComponent<Text>().font;
        titleFrame = (RectTransform)sl.transform.Find("back1");
        saveRow = (RectTransform)sl.transform.Find("item0");
        Canvas sourceCanvas = sl.GetComponentInParent<Canvas>().rootCanvas;
        sourceCamera = sourceCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : sourceCanvas.worldCamera;
        sheet = new GameObject("Safe area", typeof(RectTransform)).GetComponent<RectTransform>();
        sheet.SetParent(root, false);
        sheet.sizeDelta = new Vector2(Width, Height);
    }
    void Layout()
    {
        Vector2 screenCenter = new Vector2(Screen.width, Screen.height) * .5f;
        if (page == Page.Entry)
        {
            // Anchor the compact entry to the title top and the save row’s right edge.
            titleFrame.GetWorldCorners(corners);
            Vector2 bottom = RectTransformUtility.WorldToScreenPoint(sourceCamera, corners[0]);
            Vector2 top = RectTransformUtility.WorldToScreenPoint(sourceCamera, corners[2]);
            Vector2 size = top - bottom;
            saveRow.GetWorldCorners(corners);
            float right = RectTransformUtility.WorldToScreenPoint(sourceCamera, corners[2]).x;
            float entryScale = Mathf.Max(.01f, size.y * EntryTitleHeightRatio / EntryHeight);
            canvas.scaleFactor = entryScale;
            Vector2 center = new Vector2(right - EntryWidth * entryScale * .5f, top.y - EntryHeight * entryScale * .5f);
            sheet.anchoredPosition = (center - screenCenter) / entryScale;
            return;
        }
        Rect safe = Screen.safeArea;
        float margin = VerticalPadding * pixelsPerPoint;
        float insetY = Mathf.Max(Mathf.Max(safe.yMin, Screen.height - safe.yMax), margin);
        float insetX = Mathf.Max(Mathf.Max(safe.xMin, Screen.width - safe.xMax), Screen.width * .025f);
        float scale = Mathf.Min((Screen.width - 2 * insetX) / Width, (Screen.height - 2 * insetY) / Height);
        // UGUI requests dynamic glyphs at the canvas scale, matching their on-screen size.
        canvas.scaleFactor = scale;
        sheet.anchoredPosition = Vector2.zero;
        // Width and safe-area constraints can shrink the controls. Keep the panel margins exact.
        backgroundHeight = (Screen.height - 2 * margin) / scale;
        if (panelBackground != null) panelBackground.sizeDelta = new Vector2(Width, backgroundHeight);
    }
    void Go(Page next)
    {
#if UNITY_IOS && !UNITY_EDITOR
        if (page == Page.Entry && next != Page.Entry)
            pixelsPerPoint = Mathf.Max(1f, (float)ReadCGFloat(UnityGetGLView(), sel_registerName("contentScaleFactor")));
#endif
        page = next;
        focus = 0;
        if (next == Page.Targets)
        {
            int empty = Array.FindIndex(slots, bytes => bytes == null);
            // The first control is Back; the five save buttons follow in file order.
            focus = 1 + (empty >= 0 ? empty : draft.Slot);
        }
        pressed = -1; heldKey = false; dirty = true;
    }
    void Run(Action action)
    {
        try { action(); }
        catch (Exception e)
        {
            Debug.LogWarning("Save editor: " + e.GetType().Name + " " + e.Message);
            Notice(e is InvalidDataException || e is InvalidOperationException ? e.Message : "文件操作失败。请检查存储空间或重新选择存档。", draft == null ? Page.Sources : Page.Edit);
        }
    }
    bool Pointer()
    {
        Vector2 pos = Input.mousePosition;
        bool down = Input.GetMouseButtonDown(0), up = Input.GetMouseButtonUp(0), hold = Input.GetMouseButton(0);
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0); pos = t.position;
            down = t.phase == TouchPhase.Began; up = t.phase == TouchPhase.Ended;
            hold = !up && t.phase != TouchPhase.Canceled;
            if (t.phase == TouchPhase.Canceled) pressed = -1;
        }
        if (down)
        {
            pressed = controls.FindIndex(c => RectTransformUtility.RectangleContainsScreenPoint(c.rect, pos));
            if (pressed >= 0)
            {
                SetFocus(pressed); repeated = false; nextRepeat = Time.unscaledTime + .42f;
            }
        }
        if (pressed < 0 || pressed >= controls.Count) return false;
        Control c = controls[pressed];
        bool inside = RectTransformUtility.RectangleContainsScreenPoint(c.rect, pos);
        if (up)
        {
            pressed = -1;
            if (inside && !repeated) Run(c.action);
        }
        else if (hold && inside && c.repeat && Time.unscaledTime >= nextRepeat)
        {
            repeated = true; nextRepeat = Time.unscaledTime + .08f; Run(c.action);
        }
        else if (!hold) pressed = -1;
        return true;
    }
    void SetFocus(int index)
    {
        if (controls.Count == 0) return;
        controls[focus].image.color = Normal;
        focus = index;
        controls[focus].image.color = Selected;
    }
    void Move(Vector2 direction)
    {
        if (controls.Count == 0) return;
        Vector2 origin = Center(controls[focus]);
        float best = float.MaxValue; int next = focus;
        for (int i = 0; i < controls.Count; i++)
        {
            Vector2 delta = Center(controls[i]) - origin;
            float along = Vector2.Dot(delta, direction);
            if (along < 1) continue;
            float across = Mathf.Abs(delta.x * direction.y - delta.y * direction.x);
            float score = along + 4 * across;
            if (score < best) { best = score; next = i; }
        }
        SetFocus(next);
    }
    static Vector2 Center(Control c) { return c.rect.anchoredPosition + new Vector2(c.rect.rect.width, -c.rect.rect.height) / 2; }

    RectTransform Box(string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(sheet, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h);
        return rect;
    }
    void TextAt(string value, float x, float y, float w, float h, int size = 22, bool center = false)
    {
        var text = Box("Label", x, y, w, h).gameObject.AddComponent<Text>();
        text.font = font; text.text = value; text.color = Paper; text.fontSize = size;
        text.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        text.resizeTextForBestFit = true; text.resizeTextMinSize = 14; text.resizeTextMaxSize = size;
        text.raycastTarget = false;
    }
    void Button(string value, int x, int y, int w, int h, Action action, bool repeat = false)
    {
        RectTransform rect = Box(value, x, y, w, h);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = action == null ? Disabled : Normal;
        if (action != null)
            controls.Add(new Control { rect = rect, image = image, action = action, repeat = repeat });
        TextAt(value, x + 3, y, w - 6, h, 21, true);
    }
    void Draw()
    {
        dirty = false;
        for (int i = sheet.childCount - 1; i >= 0; i--)
        {
            GameObject obj = sheet.GetChild(i).gameObject;
            obj.SetActive(false); UnityEngine.Object.Destroy(obj);
        }
        controls.Clear();
        if (page == Page.Entry) Button("存档修改器  ›", (Width - EntryWidth) / 2, (Height - EntryHeight) / 2, EntryWidth, EntryHeight, OpenSelected);
        else
        {
            panelBackground = Box("Panel", 0, 0, Width, backgroundHeight);
            panelBackground.anchorMin = panelBackground.anchorMax = panelBackground.pivot = new Vector2(.5f, .5f);
            panelBackground.gameObject.AddComponent<Image>().color = Background;
            switch (page)
            {
                case Page.Sources: DrawSlots(true); break;
                case Page.Edit: DrawEditor(); break;
                case Page.Catalogue: DrawCatalogue(); break;
                case Page.Replacement: DrawReplacement(); break;
                case Page.Targets: DrawSlots(false); break;
                case Page.Confirm:
                case Page.Message:
                    TextAt(page == Page.Confirm ? "请确认" : "存档修改器", 35, 26, 820, 58, 34);
                    TextAt(message, 40, 104, 810, 230, 26);
                    Button(page == Page.Confirm ? "返回" : "知道了", 40, 410, 170, 60, Back);
                    if (page == Page.Confirm) Button("确认", 680, 410, 175, 60, confirmed);
                    break;
            }
        }
        if (controls.Count > 0) { focus = Mathf.Clamp(focus, 0, controls.Count - 1); SetFocus(focus); }
    }
    void OpenSelected()
    {
        SnapshotSlots();
        int slot = GameSLUI.instance.Selection;
        if (slots[slot] != null) Open(slot);
        else if (slots.All(bytes => bytes == null)) Notice("当前没有普通存档。请先在营地保存一次，再回到这里编辑。", Page.Entry);
        else Go(Page.Sources);
    }
    void SnapshotSlots()
    {
        slots = new byte[GameDefine.MAX_SAVE][];
        for (int i = 0; i < slots.Length; i++)
        {
            string path = GameSaveEditDraft.PathFor(i);
            if (File.Exists(path)) slots[i] = File.ReadAllBytes(path);
        }
    }
    void Open(int slot)
    {
        draft = new GameSaveEditDraft(slot, slots[slot]); partyIndex = 0; Go(Page.Edit);
    }
    string SlotLabel(int slot)
    {
        byte[] bytes = slots[slot];
        if (bytes == null) return "存档 " + (slot + 1) + "　空档";
        if (bytes.Length < 6) return "存档 " + (slot + 1) + "　无效文件";
        return "存档 " + (slot + 1) + "　章节 " + BitConverter.ToInt32(bytes, 0) + "　等级 " + BitConverter.ToInt16(bytes, 4);
    }
    void DrawSlots(bool sources)
    {
        TextAt(sources ? "选择要编辑的存档" : "另存为存档", 32, 14, 820, 55, 32);
        Button("返回", 32, 446, 150, 48, Back);
        for (int i = 0; i < slots.Length; i++)
        {
            int slot = i;
            bool enabled = !sources || slots[i] != null;
            Button(SlotLabel(i), 80, 81 + 68 * i, 740, 56, enabled ? (Action)(() => ChooseSlot(slot, sources)) : null);
        }
    }
    void ChooseSlot(int slot, bool source)
    {
        if (source) { Open(slot); return; }
        string verb = slots[slot] == null ? "另存到空档" : "覆盖已有存档";
        Confirm(verb + "\n来源：" + SlotLabel(draft.Slot) + "\n目标：" + SlotLabel(slot), Page.Targets, () =>
        {
            draft.Save(slot, slots[slot]); Finish(slot, "修改已保存至存档 " + (slot + 1) + "。");
        });
    }
    void Finish(int slot, string result)
    {
        GameUserData.instance.loadSaveInfo(); GameSLUI.instance.updateData(); GameSLUI.instance.select(slot);
        draft = null; Notice(result, Page.Entry);
    }
    void Confirm(string value, Page back, Action action)
    {
        message = value; returnPage = back; confirmed = action; Go(Page.Confirm);
    }
    void Notice(string value, Page back) { message = value; returnPage = back; Go(Page.Message); }
    void Back()
    {
        switch (page)
        {
            case Page.Edit:
                if (draft.Changed) Confirm("放弃本次所有修改？", Page.Edit, Close);
                else Close();
                break;
            case Page.Sources: Close(); break;
            case Page.Message:
            case Page.Confirm: Go(returnPage); break;
            case Page.Replacement: Go(Page.Catalogue); break;
            default: Go(Page.Edit); break;
        }
    }
    void Close() { draft = null; Go(Page.Entry); }
    string ItemName(short id)
    {
        if (id == GameDefine.INVALID_ID) return "空";
        GameItem item = GameItemData.instance.getData(id);
        return item != null && !string.IsNullOrEmpty(item.Name) ? item.Name : "物品 " + id;
    }
    static string Mark(string value, string color) { return "<color=" + color + ">" + value + "</color>"; }

    void DrawEditor()
    {
        TextAt("存档修改器", 20, 7, 188, 44, 30);
        TextAt("存档 " + (draft.Slot + 1) + "　章节 " + draft.Stage, 207, 8, 210, 44);
        Button("‹", 435, 8, 52, 44, () => ChangeUnit(-1));
        TextAt(GameUnitData.instance.getData(draft.UnitId(Unit)).Name, 492, 8, 220, 44, 25, true);
        Button("›", 720, 8, 52, 44, () => ChangeUnit(1));
        TextAt((partyIndex + 1) + "/" + draft.Party.Count, 795, 8, 85, 44);
        for (int i = 0; i < Stats.Length; i++)
        {
            int stat = i, y = 63 + 52 * i;
            int value = draft.Value(Unit, i), old = draft.Value(Unit, i, true);
            TextAt(Stats[i], 24, y, 145, 45);
            TextAt(old == value ? value.ToString() : old + " → " + Mark(value.ToString(), value > old ? Increase : Decrease), 170, y, 280, 45, 25);
            bool enabled = stat != GameSaveEditDraft.Mana || old != 0;
            Button("−", 463, y, 70, 45, enabled ? (Action)(() => Adjust(stat, -1)) : null, true);
            Button("＋", 540, y, 70, 45, enabled ? (Action)(() => Adjust(stat, 1)) : null, true);
            Button("步长  " + Steps[i][stepIndex[i]] + "  ›", 627, y, 248, 45, () =>
            { stepIndex[stat] = (stepIndex[stat] + 1) % Steps[stat].Length; dirty = true; });
        }
        for (int i = 1; i <= 3; i++)
        {
            var type = (GameItemType)i;
            short equipped = draft.Equipped(Unit, type);
            string name = ItemName(equipped);
            if (equipped != draft.Equipped(Unit, type, true)) name = Mark(name, Replacement);
            Button(Types[i] + "　" + name, 20 + (i - 1) * 288, 227, 280, 52, () => Catalogue(type, -1));
        }
        TextAt("随身物品", 22, 286, 450, 32);
        for (int i = 0; i < GameDefine.MAX_SLOT; i++)
        {
            int slot = i;
            bool available = draft.Item(Unit, i) >= 0 || draft.Find(Unit, -1) == i;
            string label = draft.Item(Unit, i) < 0 && available ? "添加" : ItemName(draft.Item(Unit, i));
            if (draft.Item(Unit, i) != draft.Item(Unit, i, true))
                label = Mark(label, Replacement);
            Button((i + 1) + "　" + label, 20 + i % 5 * 173, 322 + i / 5 * 48, 166, 43,
                available ? (Action)(() => { if (draft.Worn(Unit, slot)) Notice("此物品正在穿戴，请从装备栏换装。", Page.Edit); else Catalogue(GameItemType.Item, slot); }) : null);
        }
        Button("取消", 20, 445, 107, 52, Back);
        Button("重置本次修改", 136, 445, 198, 52, draft.Changed ? (Action)(() =>
            Confirm("将所有人物、物品、装备和队伍金钱恢复到打开此档时的值？", Page.Edit, () => { draft.Reset(); Go(Page.Edit); })) : null);
        string backup = GameSaveEditDraft.PathFor(draft.Slot) + ".bak";
        if (File.Exists(backup)) Button("恢复覆盖前存档", 343, 445, 222, 52, () =>
        {
            int slot = draft.Slot; byte[] bytes = File.ReadAllBytes(backup);
            Confirm("恢复存档 " + (slot + 1) + " 最近一次覆盖前的存档？本次草稿将关闭。", Page.Edit, () =>
            { GameSaveEditDraft.Restore(slot, slots[slot], bytes); Finish(slot, "已恢复覆盖前存档。"); });
        });
        Button("另存为", 624, 445, 251, 52, draft.Changed ? (Action)(() => { SnapshotSlots(); Go(Page.Targets); }) : null);
    }
    void Adjust(int stat, int sign) { draft.Adjust(Unit, stat, sign * Steps[stat][stepIndex[stat]]); dirty = true; }
    void ChangeUnit(int by) { partyIndex = (partyIndex + by + draft.Party.Count) % draft.Party.Count; dirty = true; }
    void Catalogue(GameItemType type, int slot)
    {
        equipType = type; itemSlot = slot; filter = -1; cataloguePage = 0; Go(Page.Catalogue);
    }
    void DrawCatalogue()
    {
        bool bag = itemSlot >= 0;
        TextAt(bag ? "选择随身物品　·　第 " + (itemSlot + 1) + " 格" : "选择" + Types[(int)equipType], 22, 8, 640, 48, 30);
        Button("返回", 744, 8, 132, 45, Back);
        if (bag)
        {
            for (int i = -1; i < Types.Length; i++)
            {
                int tab = i; string name = i < 0 ? "全部" : Types[i];
                Button((filter == i ? "● " : "") + name, 22 + (i + 1) * 173, 65, 164, 44,
                    () => { filter = tab; cataloguePage = 0; dirty = true; });
            }
        }
        var items = GameItemData.instance.Data.Where(item => item != null &&
            item.ItemType >= GameItemType.Item && item.ItemType < GameItemType.Count &&
            (bag ? filter < 0 || (int)item.ItemType == filter : item.ItemType == equipType && item.canEquip(draft.UnitId(Unit)))).ToList();
        int pages = Math.Max(1, (items.Count + PageSize - 1) / PageSize);
        for (int i = 0; i < PageSize && cataloguePage * PageSize + i < items.Count; i++)
        {
            GameItem item = items[cataloguePage * PageSize + i];
            Button(ItemName(item.ID), 22 + i % 3 * 287, 132 + i / 3 * 62, 278, 54, () => Pick(item));
        }
        Button("上一页", 22, 425, 145, 56, cataloguePage > 0 ? (Action)(() => { cataloguePage--; dirty = true; }) : null);
        TextAt((cataloguePage + 1) + " / " + pages, 171, 425, 124, 56, 22, true);
        Button("下一页", 302, 425, 145, 56, cataloguePage + 1 < pages ? (Action)(() => { cataloguePage++; dirty = true; }) : null);
        if (bag && draft.Item(Unit, itemSlot) >= 0)
            Button("移除此物品", 640, 425, 230, 56, () => Confirm("移除 " + ItemName(draft.Item(Unit, itemSlot)) + "？", Page.Catalogue,
                () => { draft.SetItem(Unit, itemSlot, -1); Go(Page.Edit); }));
        if (!bag && equipType == GameItemType.Accessory && draft.Equipped(Unit, equipType) >= 0)
            Button("卸下饰品", 640, 425, 230, 56, () => Confirm("卸下饰品并留在随身物品中？", Page.Catalogue,
                () => { draft.Equip(Unit, equipType, -1, -1); Go(Page.Edit); }));
    }
    void Pick(GameItem item)
    {
        pending = item;
        if (itemSlot >= 0)
        {
            Confirm("第 " + (itemSlot + 1) + " 格：" + ItemName(draft.Item(Unit, itemSlot)) + " → " + ItemName(item.ID) + "\n" + item.Description, Page.Catalogue,
                () => { draft.SetItem(Unit, itemSlot, item.ID); Go(Page.Edit); });
        }
        else if (draft.Find(Unit, item.ID) < 0 && draft.Find(Unit, -1) < 0) Go(Page.Replacement);
        else ConfirmEquip(-1);
    }
    void DrawReplacement()
    {
        TextAt("随身格已满，选择要替换的物品", 22, 24, 840, 64, 31);
        Button("返回", 22, 425, 145, 56, Back);
        for (int i = 0; i < GameDefine.MAX_SLOT; i++)
        {
            int slot = i;
            Button((i + 1) + "　" + ItemName(draft.Item(Unit, i)), 22 + i % 2 * 429, 100 + i / 2 * 61, 417, 52,
                draft.Worn(Unit, i) ? null : (Action)(() => ConfirmEquip(slot)));
        }
    }
    void ConfirmEquip(int replacement)
    {
        string change = draft.Find(Unit, pending.ID) < 0 ? "加入并穿戴 " : "穿戴 ";
        if (replacement >= 0) change = "移除 " + ItemName(draft.Item(Unit, replacement)) + "，" + change;
        Confirm(change + ItemName(pending.ID) + "\n当前" + Types[(int)equipType] + "：" + ItemName(draft.Equipped(Unit, equipType)) + "\n" + pending.Description,
            replacement >= 0 ? Page.Replacement : Page.Catalogue, () => { draft.Equip(Unit, equipType, pending.ID, replacement); Go(Page.Edit); });
    }
}
