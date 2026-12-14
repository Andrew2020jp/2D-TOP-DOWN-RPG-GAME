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
    private const int Weapons = ActiveInventory.SlotCount;
    private const int Cells = Weapons + 3;
    private const float Step = 74, Gap = 20;
    private static readonly Color Ink = new Color32(16, 21, 45, 255);
    private static readonly Color Cream = new Color32(255, 240, 205, 255);
    private static readonly Color Mint = new Color32(121, 229, 207, 255);
    private static readonly Color Gold = new Color32(255, 204, 110, 255);
    private static readonly Color Quiet = new Color32(124, 134, 158, 255);
    private static readonly Color Tile = new Color(.98f, .98f, .82f);
    private static readonly string[] Numbers = { "1", "2", "3", "4", "5" };
    internal static string PadHint(int id) => id==4 ? HarborSettings.FifthHint : PadHints[id];
    private static readonly string[] PadHints = { "Up", "Right", "Down", "Left", "LT", "Y", "RB", "LB" };
    private static readonly string[] SkillNames = { "Heal", "Lightning", "Shield" };
    private static SkillCooldownUI instance;
    private sealed class Cell
    {
        internal RectTransform root;
        internal Image backing, icon, cover, outline, keycap, track;
        internal TMP_Text label, timer;
        internal int seconds, cost;
        internal string key, swap;
    }

    private readonly Cell[] cells = new Cell[Cells];
    private RectTransform bar;
    private TMP_Text tooltip;
    private Image tipPlate;
    internal static bool TipShown => instance && instance.tipPlate && instance.tipPlate.gameObject.activeInHierarchy;
    private CanvasGroup group;
    private int selected = -1, tipIndex = -1;
    private float changeTime;
    private ActiveInventory owner;
    private int revision;
    private AudioClip tick;
    private AudioSource sound;

    public static bool PointerOverBar => Contains(Input.mousePosition);
    public static bool Contains(Vector2 point) => instance && instance.bar && instance.bar.gameObject.activeInHierarchy &&
        RectTransformUtility.RectangleContainsScreenPoint(instance.bar, point);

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
        bar = Box(canvas.transform, "Loadout", 0, 54, Cells * Step + Gap, 92);
        bar.anchorMin = bar.anchorMax = new Vector2(.5f, 0);
        var box = Resources.Load<Sprite>("SkillIcons/slot_box");
        var outline = Resources.Load<Sprite>("SkillIcons/slot_outline");
        string[] iconNames = { "SkillIcons/icon_heal", "SkillIcons/icon_lightning", "SkillIcons/icon_shield" };
        for (int i = 0; i < Cells; i++)
        {
            float x = (i - (Cells-1)*.5f)*Step + (i < Weapons ? -Gap : Gap)*.5f;
            var slot = Box(bar, "Slot " + (i+1), x, 0, 70, 88);
            Draw(slot, "Tile", 0, 10, 56, 56, Tile, box);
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
        for (int i = 0; i < Cells; i++) cells[i] = BindCell(i);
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
        c.cover = Draw(c.root, "Recovery", 0, 10, 56, 56, new Color(.03f,.05f,.14f,.75f), c.backing.sprite);
        c.cover.transform.SetSiblingIndex(c.outline.transform.GetSiblingIndex());
        c.cover.type = Image.Type.Filled;
        c.cover.fillMethod = Image.FillMethod.Vertical;
        c.cover.fillOrigin = (int)Image.OriginVertical.Bottom;
        c.cover.fillAmount = 0;
        c.track = Draw(c.root, "Time left", -24, -14, 48, 3, Mint);
        c.track.rectTransform.pivot = new Vector2(0, .5f);
        c.timer = Text(c.root, "", 0, 10, 38, 32, 22);
        return c;
    }

    private void Layout(ActiveInventory inventory)
    {
        owner = inventory;
        revision = inventory.Revision;
        int count = inventory.Count + 3;
        if (count != Cells) bar.sizeDelta = new Vector2(count * Step + Gap, 92);
        int position = 0;
        for (int i=0; i<Cells; i++)
        {
            var cell = cells[i];
            bool visible = i >= Weapons || inventory.Info(i);
            cell.root.gameObject.SetActive(visible);
            if (!visible) continue;
            if (i < Weapons)
            {
                cell.icon.sprite = inventory.Icon(i);
                cell.cost = inventory.Info(i).Cost;
            }
            float x = (position++ - (count-1)*.5f)*Step + (i < Weapons ? -Gap : Gap)*.5f;
            if (count != Cells) cell.root.anchoredPosition = new Vector2(x, 0);
        }
        selected = tipIndex = -1;
    }

    private void Update()
    {
        var player = PlayerController.Instance;
        var inventory = ActiveInventory.Instance;
        var active = ActiveWeapon.Instance;
        var game = HarborGame.Instance;
        bool show = player && inventory && active && PlayerHealth.Instance && !PlayerHealth.Instance.isDead &&
            game && !game.Busy && !game.InMenu && Time.timeScale > 0;
        if (bar.gameObject.activeSelf != show) bar.gameObject.SetActive(show);
        if (!show) { tipIndex = -1; changeTime = -10f; return; }
        if (owner != inventory || revision != inventory.Revision) Layout(inventory);
        int hover = -1;
        if (!HarborGame.Blocked && !HarborSettings.UsingPad && PointerOverBar)
        {
            for (int i=0; i<Cells; i++)
            {
                var cell = cells[i];
                if (!cell.root.gameObject.activeSelf ||
                    !RectTransformUtility.RectangleContainsScreenPoint(cell.root, Input.mousePosition)) continue;
                hover = i;
                break;
            }
            if (hover >= 0 && Input.GetMouseButtonDown(0))
            {
                if (hover < Weapons) inventory.Equip(hover);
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
        int previous = inventory.PreviousSlot;
        bool canSwap = previous != selected && inventory.Info(previous);
        string swap = canSwap ? (HarborSettings.UsingPad ? "RS" : HarborSettings.KeyName(9)) : null;
        float since = Time.time - changeTime;
        int gold = EconomyManager.Instance ? EconomyManager.Instance.CurrentGold : 0;
        for (int i=0; i<Weapons; i++)
        {
            var info = inventory.Info(i);
            if (!info) continue;
            float remaining = active.Remaining(info, out float duration);
            SetLabel(cells[i], HarborSettings.UsingPad ? PadHint(i) : Numbers[i], i == previous ? swap : null);
            DrawState(i, i == selected, hover == i, gold < cells[i].cost,
                duration > 0 ? remaining / duration : 0, remaining, since);
        }
        for (int i=0; i<3; i++)
        {
            int index = Weapons + i;
            SetLabel(cells[index], HarborSettings.UsingPad ? PadHints[index] : HarborSettings.KeyName(i+5));
            bool empty = i == 0 ? !Stamina.Instance || Stamina.Instance.CurrentStamina == 0 :
                game.Mana < (i == 1 ? HeroGrowth.LightningCost : HeroGrowth.ShieldCost);
            DrawState(index, i == 2 && PlayerHealth.Instance.IsShieldActive, index == hover, empty,
                player.SkillProgress(i), player.SkillRemaining(i), since);
        }

        int nextTip = hover >= 0 ? hover : since < 1.25f ? selected : -1;
        if (tipIndex != nextTip)
        {
            tipIndex = nextTip;
            if (tipIndex >= 0) tooltip.text = Describe(tipIndex);
        }
        tipPlate.gameObject.SetActive(tipIndex >= 0);
        // Keep the player readable when walking behind the HUD.
        var cam = Camera.main;
        bool obstructing = cam && RectTransformUtility.RectangleContainsScreenPoint(
            bar, cam.WorldToScreenPoint(player.transform.position));
        group.alpha = Mathf.MoveTowards(group.alpha, obstructing && hover < 0 ? .35f : 1, Time.deltaTime * 5);
    }

    private static void SetLabel(Cell cell, string key, string swap = null)
    {
        if (cell.key == key && cell.swap == swap) return;
        cell.key = key;
        cell.swap = swap;
        cell.label.text = swap == null ? key : key + " / " + swap;
        float width = Mathf.Clamp(cell.label.text.Length*8 + 10, 32, 68);
        cell.keycap.rectTransform.sizeDelta = new Vector2(width, 18);
        cell.label.rectTransform.sizeDelta = new Vector2(width-2, 18);
    }

    private void DrawState(int index, bool equipped, bool hover, bool empty, float fraction, float remaining, float since)
    {
        var cell = cells[index];
        cell.outline.enabled = hover || equipped;
        cell.outline.color = equipped ? Mint : Cream;
        cell.backing.color = empty ? Quiet : hover ? Color.white : Tile;
        cell.icon.color = empty ? Quiet : index == Weapons+2 ? new Color(.54f,.91f,1f) : Color.white;
        cell.keycap.color = equipped ? Mint : hover ? Gold : Ink;
        cell.label.color = equipped || hover ? Ink : Cream;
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
            cell.icon.enabled = seconds == 0;
            cell.timer.text = seconds > 0 ? seconds.ToString() : "";
        }
    }

    private string Describe(int index)
    {
        if (index < Weapons)
        {
            var info = owner.Info(index);
            return info.Title + "    /    " + info.Damage + " DMG    /    " + info.Cooldown.ToString("0.##") + " s"
                + (info.Cost > 0 ? "    /    " + info.Cost + " gold per shot" : "");
        }
        int skill = index - Weapons;
        string cost = skill == 0 ? "1 STA" : (skill == 1 ? HeroGrowth.LightningCost : HeroGrowth.ShieldCost) + " MP";
        return SkillNames[skill] + "    /    " + cost + "    /    " + PlayerController.Instance.SkillDuration(skill).ToString("0.##") + " s";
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
