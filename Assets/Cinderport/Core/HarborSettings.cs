using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cinderport
{
    internal static class HarborSettings
    {
        const string Prefix = "Cinderport.settings.";
        public static readonly string[] Labels =
            { "Move up", "Move down", "Move left", "Move right", "Roll", "Spell 1", "Spell 2", "Spell 3", "Interact", "Switch weapon", "Armory", "Guard", "Map", "Drink potion", "Lock target" };
        static readonly Key[] Defaults = { Key.W, Key.S, Key.A, Key.D, Key.Space, Key.Q, Key.E, Key.R, Key.F, Key.X, Key.I, Key.V, Key.M, Key.H, Key.Z };
        static readonly List<PlayerControls> Actors = new List<PlayerControls>();
        static readonly Key[] Keys = (Key[])Defaults.Clone();
        public static float Volume { get; private set; } = 1;
        public static float Music { get; private set; } = 1;
        public static bool Shake { get; private set; } = true;
        public static bool RightAttack { get; private set; }
        public static bool DirectSpells { get; private set; }
        // Solo stories have two fixed actions and no weapon inventory.
        public static bool CycleSpells => !DirectSpells && !HarborWorld.Solo;
        public static bool Flashes { get; private set; } = true;
        public static bool ShowHints { get; private set; } = true;
        public static bool AutoLock { get; private set; } = true;
        public static int Resolution { get; private set; }
        public static bool Fullscreen { get; private set; }
        public static readonly Vector2Int[] Sizes = {
            new Vector2Int(960,540), new Vector2Int(1280,720), new Vector2Int(1600,900),
            new Vector2Int(1920,1080), new Vector2Int(2560,1440), new Vector2Int(3840,2160)
        };
        public static string KeyName(int index) => Keys[index] == Key.Space ? "Space" : Keys[index].ToString();
        // The character shortcut gives way to any remapped action.
        public static bool CanShortcut => Array.IndexOf(Keys, Key.C) < 0;
        public static bool LevelShortcut => CanShortcut && Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame;
        public static bool HasSkillKey => Array.IndexOf(Keys, Key.K) < 0;
        public static bool SkillShortcut => HasSkillKey && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame;
        public static bool HasBagKey => Array.IndexOf(Keys, Key.B) < 0;
        public static bool BagShortcut => HasBagKey && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame;
        public static bool HasBuffKey => Array.IndexOf(Keys, Key.G) < 0;
        public static bool BuffShortcut => HasBuffKey && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
        public static bool HasCycleKey => Array.IndexOf(Keys, Key.T) < 0;
        public static bool CycleShortcut => HasCycleKey && Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
        const int DrinkIndex = 13;
        public static string DrinkHint => UsingPad ? "D-pad Up" : KeyName(DrinkIndex);
        public static int LoadoutShortcut()
        {
            var keys = Keyboard.current;
            if (keys == null) return -1;
            for (int i = 0; i < 3; i++)
                if (keys[Keys[5+i]].wasPressedThisFrame) return i;
            return DrinkShortcut ? 3 : -1;
        }
        public static bool DrinkShortcut => Keyboard.current != null && Keyboard.current[Keys[DrinkIndex]].wasPressedThisFrame;
        public static bool QuickSwap => Keyboard.current != null && Keyboard.current[Keys[9]].wasPressedThisFrame;
        public static bool Equipment => Keyboard.current != null && Keyboard.current[Keys[10]].wasPressedThisFrame;
        public static bool Atlas => (Keyboard.current != null && Keyboard.current[Keys[12]].wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame);
        static UnityEngine.InputSystem.Controls.ButtonControl GuardMouse => Mouse.current == null ? null :
            RightAttack ? Mouse.current.leftButton : Mouse.current.rightButton;
        public static bool TriggerGuard { get; private set; } = true;
        public static string PadGuardHint => TriggerGuard ? (PlayStation?"L2":"LT") : "L3";
        public static string AlternateGuardHint => TriggerGuard ? "L3" : (PlayStation?"L2":"LT");
        static UnityEngine.InputSystem.Controls.ButtonControl PadGuard => Gamepad.current==null ? null :
            TriggerGuard ? Gamepad.current.leftTrigger : Gamepad.current.leftStickButton;
        public static bool GuardHeld =>
            (Keyboard.current != null && Keyboard.current[Keys[11]].isPressed) ||
            (PadGuard != null && PadGuard.isPressed) ||
            (GuardMouse != null && GuardMouse.isPressed && !SkillCooldownUI.PointerOverBar);
        public static bool GuardPressed =>
            (Keyboard.current != null && Keyboard.current[Keys[11]].wasPressedThisFrame) ||
            (PadGuard != null && PadGuard.wasPressedThisFrame) ||
            (GuardMouse != null && GuardMouse.wasPressedThisFrame && !SkillCooldownUI.PointerOverBar);
        public static string GuardHint => UsingPad ? PadGuardHint : RightAttack ? "Left click" : "Right click";
        public static string AttackHint => UsingPad ? (PlayStation?"R1":"RB") : RightAttack ? "Right click" : "Left click";
        public static string MoveHint => UsingPad ? "Left stick" :
            KeyName(0)+" "+KeyName(2)+" "+KeyName(1)+" "+KeyName(3);
        public static string GuardButtons => UsingPad ? GuardHint : GuardHint+" or "+KeyName(11);
        public static bool PlayStation => Gamepad.current is UnityEngine.InputSystem.DualShock.DualShockGamepad;
        internal static string MoonHint => UsingPad ? HeavyHint : "Shift + " + AttackHint;
        public static string HeavyHint => PlayStation ? "R2" : "RT";
        public static string PadTabs => PlayStation ? "L1 / R1" : "LB / RB";
        public static string PadSkill(int i) => PlayStation ? (i==0?"Triangle":i==1?"Square":"L1") : (i==0?"Y":i==1?"X":"LB");
        public static string PadSwapHint => !DirectSpells ? PadSkill(0) :
            TriggerGuard && !PlayStation ? "LS click" : AlternateGuardHint;
        public static string SwapHint => UsingPad ? PadSwapHint : KeyName(9);
        public static string PadLockHint => PlayStation ? "R3" : "RS click";
        public static Key LockKey => Keys[14];
        public static string LockHint => UsingPad ? PadLockHint : KeyName(14);
        public static bool LockPressed => (Keyboard.current != null && Keyboard.current[Keys[14]].wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame);
        public static bool SwapPressed(Gamepad pad) => pad != null &&
            (!DirectSpells ? pad.buttonNorth : TriggerGuard ? pad.leftStickButton : pad.leftTrigger).wasPressedThisFrame;
        public static string CastHint => PadSkill(2);
        public static string NextSpellHint => PadSkill(1);
        public static string ConfirmPad => PlayStation ? "×" : "A";
        public static string CancelPad => PlayStation ? "O" : "B";
        public static Vector2 CampMove()
        {
            var keys=Keyboard.current;
            var pad=Gamepad.current;
            bool Down(int i)=>keys!=null && keys[Keys[i]].isPressed;
            var v=new Vector2((Down(3)?1:0)-(Down(2)?1:0),(Down(0)?1:0)-(Down(1)?1:0));
            if(pad!=null) v+=pad.leftStick.ReadValue()+pad.dpad.ReadValue();
            return Vector2.ClampMagnitude(v,1);
        }
        public static string RollHint => UsingPad ? CancelPad : KeyName(4);
        public static string UseHint => UsingPad ? ConfirmPad : KeyName(8);
        public static string MapHint => UsingPad ? (PlayStation?"Share":"View") : KeyName(12);
        internal static bool UseHeld =>
            (Keyboard.current != null && Keyboard.current[Keys[8]].isPressed) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);
        public static bool Interact =>
            (Keyboard.current != null && Keyboard.current[Keys[8]].wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool UsingPad { get; private set; }
        public static int HintDevice => !UsingPad ? 0 : PlayStation ? 2 : 1;
        private static Vector3 lastPointer;
        public static void UpdateDevice()
        {
            var pad = Gamepad.current;
            var pointer = Input.mousePosition;
            if (pad == null || Input.anyKeyDown || Input.mouseScrollDelta.y != 0 ||
                (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                (pointer - lastPointer).sqrMagnitude > 4)
                UsingPad = false;
            // A button may also appear in the legacy input stream, so check the pad last.
            if (pad != null && (pad.dpad.IsPressed() || pad.leftStick.ReadValue().sqrMagnitude > .25f ||
                pad.rightStick.ReadValue().sqrMagnitude > .25f || pad.leftTrigger.wasPressedThisFrame ||
                pad.rightTrigger.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame || pad.leftStickButton.wasPressedThisFrame ||
                pad.rightShoulder.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame ||
                pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
                pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
                pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame)) UsingPad = true;
            if (Cursor.visible == UsingPad) Cursor.visible = !UsingPad;
            lastPointer = pointer;
        }

        public static void Load()
        {
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "volume", 0.8f));
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "music", 0.7f));
            Shake = Get("shake", true);
            Flashes = Get("flashes", true);
            ShowHints = Get("hints", true);
            AutoLock = Get("autoLock", true);
            RightAttack = Get("right", false);
            DirectSpells = Get("directSpells", false);
            // Preserve existing guard bindings. New profiles put guard on LT.
            TriggerGuard = Get("triggerGuard", !PlayerPrefs.HasKey(Prefix+"0"));
            for (int i = 0; i < Keys.Length; i++)
            {
                var key = (Key)PlayerPrefs.GetInt(Prefix + i, (int)Defaults[i]);
                if (!Allowed(key) || Array.IndexOf(Keys, key, 0, i) >= 0)
                {
                    // Existing saves may already use X or I. Keep the older
                    // binding and choose a free key for the new action.
                    key = Defaults[i];
                    if (Array.IndexOf(Keys, key, 0, i) >= 0)
                    {
                        key = Key.Z;
                        while (Array.IndexOf(Keys, key, 0, i) >= 0) key--;
                    }
                }
                Keys[i] = key;
            }
            int nearest = 0;
            for (int i = 0; i < Sizes.Length; i++)
                if (Math.Abs(Sizes[i].x - Screen.width) < Math.Abs(Sizes[nearest].x - Screen.width)) nearest = i;
            Resolution = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "size", nearest), 0, Sizes.Length - 1);
            Fullscreen = Get("fullscreen", Screen.fullScreen);
            if (PlayerPrefs.HasKey(Prefix + "size")) Display(Resolution, Fullscreen);
            AudioListener.volume = Volume;
            Refresh();
        }

        static bool Get(string name, bool fallback) =>
            PlayerPrefs.GetInt(Prefix + name, fallback ? 1 : 0) != 0;

        public static void Display(int size, bool full)
        {
            Resolution = size;
            Fullscreen = full;
            var target = Sizes[size];
            if (!Application.isEditor)
                Screen.SetResolution(target.x, target.y, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        public static void Save(bool saveDisplay = false)
        {
            PlayerPrefs.SetFloat(Prefix + "volume", Volume);
            PlayerPrefs.SetFloat(Prefix + "music", Music);
            PlayerPrefs.SetInt(Prefix + "shake", Shake ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "flashes", Flashes ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "hints", ShowHints ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "autoLock", AutoLock ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "right", RightAttack ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "directSpells", DirectSpells ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "triggerGuard", TriggerGuard ? 1 : 0);
            if (saveDisplay)
            {
                PlayerPrefs.SetInt(Prefix + "size", Resolution);
                PlayerPrefs.SetInt(Prefix + "fullscreen", Fullscreen ? 1 : 0);
            }
            for (int i = 0; i < Keys.Length; i++) PlayerPrefs.SetInt(Prefix + i, (int)Keys[i]);
            PlayerPrefs.Save();
        }

        public static void SetVolume(float value, bool music)
        {
            if (music)
            {
                Music = Mathf.Clamp01(value);
                if (MusicManager.Instance != null) MusicManager.Instance.ApplyVolume();
            }
            else AudioListener.volume = Volume = Mathf.Clamp01(value);
        }

        public static void ToggleShake() => Shake = !Shake;
        public static void ToggleFlashes() => Flashes = !Flashes;
        public static void ToggleHints() => ShowHints = !ShowHints;
        public static void ToggleAutoLock() => AutoLock = !AutoLock;
        public static void ToggleAttack() { RightAttack = !RightAttack; Refresh(); }
        public static void SwapPadGuard() => TriggerGuard = !TriggerGuard;
        public static void ToggleDirectSpells() => DirectSpells = !DirectSpells;
        public static void ResetKeys()
        {
            RightAttack = false;
            DirectSpells = false;
            TriggerGuard = true;
            Array.Copy(Defaults, Keys, Keys.Length);
            Refresh();
        }

        public static bool Allowed(Key key) =>
            (key >= Key.A && key <= Key.Z) || key == Key.Space ||
            key == Key.LeftShift || key == Key.RightShift || key == Key.LeftCtrl || key == Key.RightCtrl ||
            key == Key.UpArrow || key == Key.DownArrow || key == Key.LeftArrow || key == Key.RightArrow;

        public static void Assign(int index, Key key)
        {
            if (!Allowed(key)) return;
            int other = Array.IndexOf(Keys, key);
            if (other >= 0) Keys[other] = Keys[index];
            Keys[index] = key;
            Refresh();
        }

        // The project creates independent generated input maps for player and weapon.
        // Apply overrides to those instances instead of editing the generated .cs file.
        public static void Register(PlayerControls controls)
        {
            if (!Actors.Contains(controls)) Actors.Add(controls);
            Apply(controls);
        }
        public static void Unregister(PlayerControls controls) => Actors.Remove(controls);
        internal static int BindingVersion { get; private set; }
        static void Refresh()
        {
            BindingVersion++;
            foreach (var actor in Actors) Apply(actor);
        }
        static void Apply(PlayerControls controls)
        {
            bool enabled = controls.asset.enabled;
            controls.Disable();
            var combat = controls.Combat;
            for (int i = 0; i < 4; i++)
                controls.Movement.Move.ApplyBindingOverride(i + 1, Path(Keys[i]));
            combat.Dash.ApplyBindingOverride(0, Path(Keys[4]));
            combat.Heal.ApplyBindingOverride(0, Path(Keys[5]));
            combat.SpinAttack.ApplyBindingOverride(0, Path(Keys[6]));
            combat.Shield.ApplyBindingOverride(0, Path(Keys[7]));
            combat.Attack.ApplyBindingOverride(0, RightAttack ? "<Mouse>/rightButton" : "<Mouse>/leftButton");
            if (enabled) controls.Enable();
        }

        static string Path(Key key) => "<Keyboard>/" + key;
    }
}
