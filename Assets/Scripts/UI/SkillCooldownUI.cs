using Cinderport;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// One screen-space bar for the equipment and skills. It survives level
// transitions and reads the inventory again after a new game or respawn.
[DefaultExecutionOrder(50)]
public class SkillCooldownUI : MonoBehaviour
{
    private const int Weapons = 1;
    private const int Cells = 6;
    private const float Step = 74, Gap = 20;
    private static readonly Color Ink = new Color32(16, 21, 45, 255);
    private static readonly Color Cream = new Color32(255, 240, 205, 255);
    private static readonly Color Mint = new Color32(121, 229, 207, 255);
    private static readonly Color Gold = new Color32(255, 204, 110, 255);
    private static readonly Color Quiet = new Color32(124, 134, 158, 255);
    private static readonly string[] Numbers = { "1", "2" };
    // The bundled font is missing the triangle. Draw the two face buttons on
    // the same pixel grid so neither depends on the platform's fallback font.
    private static Sprite triangle, square, arrow;
    private static Sprite Arrow => arrow ? arrow : (arrow = CompanionFlourish.Glyph("D-pad direction",
        ".....#.....","....###....","...#####...","..#######..",".#########.","###########",
        "....###....","....###....","....###....","....###....","....###...."));
    private static Sprite Triangle => triangle ? triangle : (triangle = CompanionFlourish.Glyph("Triangle",
        ".....##.....",".....##.....","....####....","....####....","...##..##...","...##..##...",
        "..##....##..","..##....##..",".##......##.",".##......##.","############","############"));
    private static Sprite Square => square ? square : (square = CompanionFlourish.Glyph("Square",
        "##########","##########","##......##","##......##","##......##",
        "##......##","##......##","##......##","##########","##########"));
    private RectTransform fury;
    private readonly Image[] swordComboPips = new Image[3];
    private static SkillCooldownUI instance;
    private sealed class Cell
    {
        internal RectTransform root;
        internal Image backing, icon, cover, outline, keycap, track, symbol, cycle;
        internal TMP_Text label, timer, badge;
        internal int seconds, count = -1, kind = -1;
        internal string key, swap;
    }

    private readonly Cell[] cells = new Cell[Cells];
    private RectTransform bar;
    private Image reserve, reserveIcon;
    private TMP_Text tooltip;
    private Image tipPlate;
    internal static bool TipShown => instance && instance.tipPlate && instance.tipPlate.gameObject.activeInHierarchy;
    private CanvasGroup group;
    private int selected = -1, tipIndex = -1;
    private float changeTime;
    private float combatDisplayUntil;
    private float nextEncounterCheck;
    private bool nearbyCombat;
    private int lastLife;
    private ActiveInventory owner;
    private int revision;
    private AudioClip tick;
    private AudioSource sound;

    public static bool PointerOverBar => Contains(Input.mousePosition);
    private bool OverReserve(Vector2 point) => reserve && reserve.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(reserve.rectTransform, point);
    public static bool Contains(Vector2 point) => instance && instance.bar && instance.bar.gameObject.activeInHierarchy &&
        (RectTransformUtility.RectangleContainsScreenPoint(instance.bar, point) || instance.OverReserve(point));

#if CINDERPORT_DESKTOP_PREVIEW
    // Only the archived player has scenes without the authored Loadout.
    internal static void Bootstrap()
    {
        if (!instance && ActiveInventory.Instance)
            ActiveInventory.Instance.gameObject.AddComponent<SkillCooldownUI>();
    }

    private void BuildLegacyRow()
    {
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        bar = Box(canvas.transform, "Loadout", 0, 54, Cells * Step + 2 * Gap, 92);
        bar.anchorMin = bar.anchorMax = new Vector2(.5f, 0);
        var box = Resources.Load<Sprite>("SkillIcons/slot_box");
        var outline = Resources.Load<Sprite>("SkillIcons/slot_outline");
        string[] iconNames = { "SkillIcons/icon_heal", "SkillIcons/icon_lightning", "SkillIcons/icon_shield" };
        for (int i = 0; i < Cells; i++)
        {
            float x = (i - (Cells-1)*.5f)*Step + (i == 0 ? -Gap : i >= 4 ? Gap : 0);
            var slot = Box(bar, "Slot " + (i+1), x, 0, 70, 88);
            Draw(slot, "Tile", 0, 10, 56, 56, Ink, box);
            Draw(slot, "Icon", 0, 10, 40, 40, Color.white).preserveAspect = true;
            Draw(slot, "Outline", 0, 10, 64, 64, Mint, outline);
            var cap = Draw(slot, "Binding", 0, -32, 32, 18, Ink);
            Text(cap.transform, "", 0, 0, 30, 18, 15);
        }
        for (int i = 0; i < iconNames.Length; i++)
            bar.Find("Slot " + (Weapons+i+1) + "/Icon").GetComponent<Image>().sprite = Resources.Load<Sprite>(iconNames[i]);
    }
#endif

    private void Awake()
    {
        bar = transform.Find("Loadout") as RectTransform;
        if ((instance && instance != this) || ActiveInventory.Instance != GetComponent<ActiveInventory>())
        {
            if (bar) bar.gameObject.SetActive(false);
            enabled = false;
            return;
        }
#if CINDERPORT_DESKTOP_PREVIEW
        if (!bar) BuildLegacyRow();
#endif
        if (!bar)
        {
            Debug.LogError("Missing Loadout in UICanvas", this);
            enabled = false;
            return;
        }
        instance = this;
        bar.gameObject.SetActive(false);
        if (!bar.TryGetComponent(out group)) group = bar.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        sound = gameObject.AddComponent<AudioSource>();
        sound.playOnAwake = false;
        tick = BossArt.Synth("blip");
        Draw(bar, "Deck shadow",0,-2,476,86,new Color(.025f,.045f,.1f,.82f)).transform.SetAsFirstSibling();
        foreach (int sign in new[]{-1,1})
            Draw(bar,"Divider",sign*(sign<0?158:84),6,2,60,new Color(.78f,.58f,.32f,.65f));
        for (int i = 0; i < Cells; i++) cells[i] = BindCell(i);
        // Keep the full-size cells, binding labels and combo pips in place.
        reserve = Draw(cells[0].root, "Reserve weapon", -56, 10, 40, 40, Quiet);
        Draw(reserve.transform, "Inset", 0, 0, 36, 36, Ink);
        reserveIcon = Draw(reserve.transform, "Icon", 0, 0, 30, 30, Color.white);
        reserveIcon.preserveAspect = true;
        reserve.gameObject.SetActive(false);
        for (int i = 0; i < swordComboPips.Length; i++)
        {
            var pip = Draw(cells[0].root, "Combo " + (i + 1), (i - 1) * 12, 38, 7, 7, Mint);
            pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            pip.gameObject.SetActive(false);
            swordComboPips[i] = pip;
        }
        fury = Draw(cells[3].root, "Fury", -24, 36, 48, 4, Gold).rectTransform;
        fury.pivot = new Vector2(0,.5f);
        tipPlate = Draw(bar, "Detail", 0, 64, 390, 28, new Color(.045f,.07f,.16f,.94f));
        Draw(tipPlate.transform, "Edge", -193, 0, 4, 28, Gold);
        tooltip = Text(tipPlate.transform, "", 0, 0, 369, 25, 16);
        tipPlate.gameObject.SetActive(false);
        bar.gameObject.SetActive(false);
    }

    private Cell BindCell(int index)
    {
        var c = new Cell();
        c.root = (RectTransform)bar.Find("Slot " + (index + 1));
        c.backing = c.root.Find("Tile").GetComponent<Image>();
        c.icon = c.root.Find("Icon").GetComponent<Image>();
        c.outline = c.root.Find("Outline").GetComponent<Image>();
        c.keycap = c.root.Find("Binding").GetComponent<Image>();
        c.label = c.keycap.GetComponentInChildren<TMP_Text>(true);
        c.backing.sprite = null;
        c.icon.rectTransform.sizeDelta = index == 0 ? new Vector2(44,44) : new Vector2(49,49);
        Draw(c.root, "Rim", 0, 10, 60, 60, new Color32(106,132,164,255)).transform.SetAsFirstSibling();
        c.cover = Draw(c.root, "Recovery", 0, 10, 56, 56, new Color(.03f,.05f,.14f,.75f), c.backing.sprite);
        c.cover.transform.SetSiblingIndex(c.outline.transform.GetSiblingIndex());
        c.cover.type = Image.Type.Filled;
        c.cover.fillMethod = Image.FillMethod.Vertical;
        c.cover.fillOrigin = (int)Image.OriginVertical.Bottom;
        c.cover.fillAmount = 0;
        c.track = Draw(c.root, "Time left", -24, -14, 48, 3, Mint);
        c.track.rectTransform.pivot = new Vector2(0, .5f);
        if (index > 0)
        {
            var clock = Draw(c.root, "Seconds", -18, 30, 25, 18, Ink);
            clock.gameObject.SetActive(false);
            c.timer = Text(clock.transform, "", 0, 0, 24, 18, 15);
            c.timer.color = Gold;
            c.cover.color = new Color(.03f, .05f, .14f, .32f);
        }
        else c.timer = Text(c.root, "", 0, 10, 38, 32, 22);
        if (index == 0 || index >= 3)
        {
            var plate = Draw(c.root, "Amount", 19, -9, 29, 18, Ink);
            c.badge = Text(plate.transform, "", 0, 0, 27, 18, 15);
        }
        if (index >= 4)
        {
            int side = index == 4 ? -1 : 1;
            c.cycle = Draw(c.root, "Next item", side*29, 10, 17, 17, Ink);
            Draw(c.cycle.transform, "Direction", 0, 0, 11, 11, Gold, Arrow).rectTransform.localRotation =
                Quaternion.Euler(0, 0, -side*90);
        }
        return c;
    }

    void CountBadge(Cell cell, int count, string prefix)
    {
        if (cell.count == count) return;
        cell.count = count;
        cell.badge.text = prefix + count;
    }

    void Item(HarborGame game, int index, int kind, int hover, float since)
    {
        var cell = cells[index];
        if (cell.kind != kind)
        {
            cell.kind = kind;
            cell.icon.sprite = HarborArt.ItemIcon(kind);
            tipIndex = -1;
        }
        int count = game.Bag.Count(kind);
        CountBadge(cell, count, "x");
        bool drink = index == 4;
        bool pad = HarborSettings.UsingPad;
        cell.cycle.gameObject.SetActive(pad && (drink ? game.Bag.NextDrink != game.QuickDrink : game.Bag.NextBuff != game.QuickBuff));
        if (pad) SetLabel(cell, drink ? "Drink" : "Buff", symbol: Arrow, angle: drink ? 0 : 180);
        else if (drink) SetLabel(cell, HarborSettings.DrinkHint);
        else SetLabel(cell, HarborSettings.HasBuffKey ? "G" : "Use", HarborSettings.HasCycleKey ? "T" : null);
        if (drink && HeroDefense.Instance && HeroDefense.Instance.Drinking)
        {
            DrawState(index, true, hover == index, false, HeroDefense.Instance.DrinkRemaining, 0, since);
            return;
        }
        float left = drink ? game.DrinkCooldownLeft : kind == HarborMarket.Whetstone ? game.AttackBuffLeft :
            kind == HarborMarket.Ward ? game.GuardBuffLeft : game.SpeedBuffLeft;
        float duration = drink ? HarborMarket.DrinkCooldown : kind == HarborMarket.Draught ?
            HarborMarket.SpeedBuffDuration : kind == HarborMarket.Ward ? HarborMarket.GuardBuffDuration : HarborMarket.AttackBuffDuration;
        DrawState(index, !drink && left > 0, hover == index, count == 0, left / duration, left, since);
    }

    private void DrawReserve(Sprite sprite, bool hover, float since)
    {
        if (reserve.gameObject.activeSelf != (sprite != null)) reserve.gameObject.SetActive(sprite != null);
        if (!sprite) return;
        reserveIcon.sprite = sprite;
        // The incoming icon pops in DrawState. Let the outgoing one settle
        // into its smaller frame with a matching slide and a fading rim.
        float settle = 1 - Mathf.SmoothStep(0, 1, since / .19f);
        reserve.color = hover ? Gold : Color.Lerp(Quiet, Mint, settle);
        reserveIcon.rectTransform.anchoredPosition = new Vector2(9 * settle, 0);
        reserveIcon.rectTransform.localScale = Vector3.one * (1 + .25f * settle);
    }

    private void Update()
    {
        var player = PlayerController.Instance;
        var inventory = ActiveInventory.Instance;
        var active = ActiveWeapon.Instance;
        var game = HarborGame.Instance;
        bool show = !HarborWorld.Solo && player && inventory && active && PlayerHealth.Instance && !PlayerHealth.Instance.isDead &&
            game && !game.Busy && !game.InMenu && Time.timeScale > 0 &&
            !(game.Interface && game.Interface.ShowingFarewell);
        if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
        if (!show)
        {
            tipIndex = -1;
            changeTime = -10f;
            return;
        }
        if (owner != inventory || revision != inventory.Revision)
        {
            owner = inventory;
            revision = inventory.Revision;
            selected = tipIndex = -1;
            lastLife = PlayerHealth.Instance.Life;
            combatDisplayUntil = 0f;
            nextEncounterCheck = 0f;
        }
        if (!inventory.Info(inventory.SelectedSlot)) return;
        int hover = -1;
        bool hoverReserve = false;
        if (!HarborGame.Blocked && !HarborSettings.UsingPad && PointerOverBar)
        {
            hoverReserve = OverReserve(Input.mousePosition);
            if (hoverReserve) hover = 0;
            for (int i=0; i<Cells; i++)
            {
                var cell = cells[i];
                if (!cell.root.gameObject.activeSelf ||
                    !RectTransformUtility.RectangleContainsScreenPoint(cell.root, Input.mousePosition)) continue;
                hover = i;
                break;
            }
            if (hover == 5 && Input.GetMouseButtonDown(1)) game.CycleSupply(potion:false);
            if (hover >= 0 && Input.GetMouseButtonDown(0))
            {
                if (hover == 0) inventory.Cycle();
                else if (hover == 4) game.TryQuickDrink();
                else if (hover == 5) game.UseQuickBuff();
                else player.UseSkill(hover - Weapons);
            }
        }

        if (selected != inventory.SelectedSlot)
        {
            bool changed = selected >= 0;
            selected = inventory.SelectedSlot;
            changeTime = changed ? Time.time : -10f;
            tipIndex = -1;
            if (changed && tick && !HarborGame.Blocked) sound.PlayOneShot(tick, .14f);
        }
        int previous = 1 - selected;
        bool canSwap = inventory.Info(previous) && game.CanWield(inventory.IdAt(previous));
        bool pad = HarborSettings.UsingPad;
        bool cycle = pad && HarborSettings.CycleSpells;
        int spell = cycle ? player.SelectedSpellSlot : -1;
        int nextSpell = spell < 0 ? -1 : game.Progress.FindSpellSlot(spell+1, game.AllAccess);
        float since = Time.time - changeTime;
        DrawReserve(canSwap ? inventory.Icon(previous) : null, hoverReserve, since);
        int gold = EconomyManager.Instance ? EconomyManager.Instance.CurrentGold : 0;
        var info = inventory.Info(selected);
        cells[0].icon.sprite = inventory.Icon(selected);
        CountBadge(cells[0], info.Rank, "+");
        float remaining = active.Remaining(info, out float duration);
        var life = PlayerHealth.Instance;
        var defense = HeroDefense.Instance;
        bool abilityBusy = remaining > 0 || game.DrinkCooldownLeft > 0 ||
            defense && (defense.Rolling || defense.Guarding || defense.Drinking);
        bool ps = pad && HarborSettings.PlayStation;
        if (cycle && canSwap)
            SetLabel(cells[0], ps ? "Swap" : "Y Swap", symbol: ps ? Triangle : null);
        else
            SetLabel(cells[0], pad ? (canSwap ? HarborSettings.SwapHint : "") : Numbers[selected],
                !pad && canSwap ? HarborSettings.SwapHint : null);
        bool tired = !Stamina.Instance || Stamina.Instance.CurrentStamina < info.Energy;
        DrawState(0, true, hover == 0, tired || gold < info.Cost || game.Mana < info.Mana,
            duration > 0 ? remaining / duration : 0, remaining, since);
        int swordStep = active.SwordComboStep;
        for (int i = 0; i < swordComboPips.Length; i++)
        {
            var pip = swordComboPips[i];
            pip.gameObject.SetActive(swordStep > 0);
            pip.color = i >= swordStep ? Quiet : swordStep == 3 ? Gold : Mint;
        }
        Item(game, 4, defense && defense.Drinking ? defense.DrinkKind : game.QuickDrink, hover, since);
        Item(game, 5, game.QuickBuff, hover, since);
        for (int i=0; i<3; i++)
        {
            int index = Weapons + i;
            int id = player.SkillAt(i);
            bool blank = !game.CanUseSkill(id);
            if (blank) SetLabel(cells[index], "");
            else if (!cycle) SetLabel(cells[index], pad ? HarborSettings.PadSkill(i) : HarborSettings.KeyName(i+5));
            else if (i==spell) SetLabel(cells[index], ps ? "L1 Cast" : "LB Cast");
            else if (i==nextSpell) SetLabel(cells[index], ps ? "Next" : "X Next", symbol: ps ? Square : null);
            else SetLabel(cells[index], "");
            cells[index].icon.enabled = !blank;
            if (blank)
            {
                if (cells[index].kind != -1) tipIndex = -1;
                cells[index].kind = -1;
                cells[index].icon.sprite = null;
                DrawState(index, false, index==hover, false, 0, 0, since);
                if(i==2)
                {
                    fury.gameObject.SetActive(false);
                    cells[index].badge.transform.parent.gameObject.SetActive(false);
                }
                continue;
            }
            var entry = HarborSkills.All[id];
            if (cells[index].kind != id)
            {
                cells[index].kind = id;
                cells[index].icon.sprite = HarborArt.SkillIcon(id);
                tipIndex = -1;
            }
            bool empty = (id >= 7 ? player.Fury < 100 : entry.stamina ?
                !Stamina.Instance || Stamina.Instance.CurrentStamina < entry.cost : game.Mana < entry.cost);
            float skillRemaining = player.SkillRemaining(id);
            abilityBusy |= skillRemaining > 0;
            DrawState(index, cycle ? i==spell : id == 2 && life.IsShieldActive || id >= 7 && !empty, index == hover, empty,
                player.SkillProgress(id), skillRemaining, since);
            if (i == 2)
            {
                fury.gameObject.SetActive(id >= 7);
                cells[index].badge.transform.parent.gameObject.SetActive(id >= 7);
                if (id >= 7)
                {
                    cells[index].badge.color = Gold;
                    CountBadge(cells[index], player.Fury, "");
                    fury.sizeDelta = new Vector2(.48f * player.Fury, 4);
                }
            }
        }

        int nextTip = hoverReserve && canSwap ? Cells : hover >= 0 ? hover : spell >= 0 && Time.time < player.SpellHintUntil ?
            Weapons + spell : since < 1.25f ? 0 : -1;
        if (tipIndex != nextTip)
        {
            tipIndex = nextTip;
            if (tipIndex >= 0) tooltip.text = Describe(tipIndex);
        }
        tipPlate.gameObject.SetActive(tipIndex >= 0);
        if (abilityBusy || life.Life < lastLife) combatDisplayUntil = Time.time + 3f;
        lastLife = life.Life;
        if (Time.time >= nextEncounterCheck)
        {
            nearbyCombat = HarborEncounterSafety.InCombat(player.transform.position);
            nextEncounterCheck = Time.time + .24f;
        }
        var cam = Camera.main;
        bool obstructing = cam && Contains(cam.WorldToScreenPoint(player.transform.position));
        float opacity = nearbyCombat || tipIndex >= 0 || Time.time < combatDisplayUntil ? 1f : .68f;
        if (game.Interface && game.Interface.PracticingCombat && tipIndex < 0) opacity = .40f;
        if (obstructing && hover < 0) opacity = Mathf.Min(opacity,.35f);
        group.alpha = Mathf.MoveTowards(group.alpha, opacity, Time.deltaTime * 5);
    }

    private static void SetLabel(Cell cell, string key, string swap = null, Sprite symbol = null, float angle = 0)
    {
        if (cell.key == key && cell.swap == swap) return;
        cell.key = key;
        cell.swap = swap;
        cell.keycap.gameObject.SetActive(key.Length != 0);
        cell.label.text = swap == null ? key : key + " / " + swap;
        float inset = symbol ? 18 : 0;
        float width = Mathf.Clamp(cell.label.text.Length*8 + 10 + inset, 32, 68);
        cell.keycap.rectTransform.sizeDelta = new Vector2(width, 18);
        cell.label.rectTransform.sizeDelta = new Vector2(width-2-inset, 18);
        cell.label.rectTransform.anchoredPosition = new Vector2(inset*.5f, 0);
        if (symbol && !cell.symbol)
        {
            cell.symbol = Draw(cell.keycap.transform, "Button", -width*.5f+10, 0, 12, 12, Cream, symbol);
            cell.symbol.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }
        if (cell.symbol) cell.symbol.enabled = symbol;
    }

    private void DrawState(int index, bool equipped, bool hover, bool empty, float fraction, float remaining, float since)
    {
        var cell = cells[index];
        cell.outline.enabled = hover || equipped;
        cell.outline.color = equipped ? Mint : Cream;
        cell.backing.color = hover ? new Color32(55,82,118,255) : Ink;
        cell.icon.color = empty ? Quiet : Color.white;
        cell.keycap.color = equipped ? Mint : hover ? Gold : Ink;
        cell.label.color = equipped || hover ? Ink : Cream;
        if (cell.symbol) cell.symbol.color = cell.label.color;
        float size = equipped ? 1.04f : 1;
        if (equipped && index < Weapons && since < .19f) size += .08f * Mathf.Sin(since * 16.53f);
        cell.icon.rectTransform.localScale = Vector3.one * size;
        cell.cover.fillAmount = fraction;
        cell.track.enabled = fraction > 0;
        if (fraction > 0) cell.track.rectTransform.sizeDelta = new Vector2(48 * (1 - fraction), 3);
        int seconds = remaining >= 1 ? Mathf.CeilToInt(remaining) : 0;
        if (cell.seconds != seconds)
        {
            cell.seconds = seconds;
            if (index > 0) cell.timer.transform.parent.gameObject.SetActive(seconds > 0);
            else cell.icon.enabled = seconds == 0;
            cell.timer.text = seconds > 0 ? seconds.ToString() : "";
        }
    }

    private string Describe(int index)
    {
        if (index == Cells)
        {
            var backup = owner.Info(1 - selected);
            return "Swap to " + backup.Title + " +" + backup.Rank + "   /   " + backup.Damage + " DMG   /   " + backup.Energy + " STA";
        }
        if (index < Weapons)
        {
            var info = owner.Info(selected);
            return info.Title + " +" + info.Rank + "   /   " + info.Damage + " DMG   /   " + info.Energy + " STA"
                + (info.Mana > 0 ? " + " + info.Mana + " MP" : info.Cost > 0 ? " + 1 G" : "") +
                (HarborSettings.UsingPad ? "" : owner.Info(1-selected) && HarborGame.Instance.CanWield(owner.IdAt(1-selected))
                    ? "   /   Click to swap" : "   /   No second weapon");
        }
        if (index >= 4)
        {
            var item = HarborMarket.Items[cells[index].kind];
            return item.name + "   /   " + (index == 4 ? item.effect :
                item.shortTag + (HarborSettings.HasCycleKey ? "   /   T or right-click to cycle" : "   /   Right-click to cycle"));
        }
        int id = PlayerController.Instance.SkillAt(index - Weapons);
        if (!HarborGame.Instance.CanUseSkill(id)) return "Empty skill slot   /   Learn from side stories";
        var skill = HarborSkills.All[id];
        if (HarborSettings.UsingPad && HarborSettings.CycleSpells)
            return HarborSettings.CastHint+"   "+skill.name+"   /   "+skill.Cost+"   /   "+
                PlayerController.Instance.SkillDuration(id).ToString("0.##")+" s";
        return skill.name + "   /   " + skill.Cost + "   /   " + PlayerController.Instance.SkillDuration(id).ToString("0.##") + " s" +
            (HarborSettings.HasSkillKey ? "   /   K  Skills" : "");
    }

    private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = new Vector2(x,y);
        rect.sizeDelta = new Vector2(w,h);
        return rect;
    }

    private static Image Draw(Transform parent, string name, float x, float y, float w, float h, Color color, Sprite sprite=null)
    {
        var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(Transform parent, string text, float x, float y, float w, float h, float size)
    {
        var label = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset) label.font = TMP_Settings.defaultFontAsset;
        label.text = text;
        label.color = Cream;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.fontSize = label.fontSizeMax = size;
        label.fontSizeMin = 10;
        label.enableAutoSizing = true;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        return label;
    }
}
