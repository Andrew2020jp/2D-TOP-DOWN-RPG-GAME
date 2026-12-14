using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Cinderport
{
    // Unity -batchmode -projectPath ... -executeMethod Cinderport.CinderportSceneCheck.Run -quit
    // Run in a dedicated batch process, one scene at a time.
    public static class CinderportSceneCheck
    {
        public static void Run()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Run the scene check in a dedicated Unity batch process.");
            int count = 0;
            var roster = new HashSet<int>();
            var entries = EditorBuildSettings.scenes.Where(entry => entry.enabled).ToArray();
            var levels = new HashSet<string>(entries.Select(entry => Path.GetFileNameWithoutExtension(entry.path)));
            if (levels.Count != entries.Length) throw new InvalidOperationException("Duplicate scene name");
            foreach (var entry in entries)
            {
                var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                Check(scene, roster, levels);
                Debug.Log("Cinderport scene OK " + scene.name);
                count++;
            }
            if (count == 0) throw new InvalidOperationException("No enabled scenes");
            if (roster.Count != HarborProgress.FolkCount)
                throw new InvalidOperationException("Missing residents in enabled scenes");
            Debug.Log("Cinderport scenes checked " + count);
        }

        static void Check(Scene scene, HashSet<int> roster, HashSet<string> levels)
        {
            var roots = scene.GetRootGameObjects();
            T[] Find<T>() where T : Component =>
                roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
            void Require(bool ok, string why)
            {
                if (!ok) throw new InvalidOperationException(scene.name + " - " + why);
            }
            foreach (var exit in Find<AreaExit>())
            {
                var destination = new SerializedObject(exit).FindProperty("sceneToLoad").stringValue;
                Require(levels.Contains(destination), "missing exit destination on " + exit.name + " -> " + destination);
            }
            foreach (var maze in Find<ToRandomScene>())
            {
                var choices = new SerializedObject(maze).FindProperty("scenesToLoad");
                Require(choices.arraySize > 0, "empty random exit");
                for (int i = 0; i < choices.arraySize; i++)
                    Require(levels.Contains(choices.GetArrayElementAtIndex(i).stringValue), "missing maze destination");
            }
            var rows = Find<SkillCooldownUI>();
            if (scene.name == "Main Menu")
            {
                var title = Find<HarborTitle>().Single();
                Require(rows.Length == 0 && title.resume && title.story && title.roam &&
                    title.settings && title.quit && title.choices && title.status, "title references");
                return;
            }
            var inventory = Find<ActiveInventory>().Single();
            var canvas = Find<UIFade>().Single().transform;
            foreach (string name in new[] { "Heart Container", "Stamina Container", "Gold Coin Container" })
            {
                var panel = canvas.Find(name);
                Require(!panel || !panel.gameObject.activeSelf, "legacy HUD still active: " + name);
            }
            var residents = Find<HarborResident>();
            if (scene.name == HarborPlaces.LanternWood || scene.name == HarborPlaces.Eastwatch)
            {
                var expected = scene.name == HarborPlaces.LanternWood ? new[] { "Linn", "Orin", "Moss" } : new[] { "Nessa", "Ada", "Bryn" };
                Require(expected.All(name => residents.Any(n => n.Valid && n.Character == name)), "opening residents");
            }
            if (residents.Length > 0)
            {
                var world = Find<HarborWorld>().Single();
                var group = new SerializedObject(world).FindProperty("residents").objectReferenceValue as Transform;
                Require(group && group.name == "NPCs" && !group.parent, "missing NPCs root");
                Require(residents.Select(n => n.Id).Distinct().Count() == residents.Length, "duplicate NPC");
                foreach (var npc in residents)
                {
                    var sprite = npc.GetComponent<SpriteRenderer>();
                    Require(npc.Valid && npc.isActiveAndEnabled && npc.transform.IsChildOf(group) &&
                        sprite && sprite.enabled && sprite.sprite, "missing NPC link or sprite on " + npc.name);
                    roster.Add(npc.Id);
                }
            }
            Require(rows.Length == 1 && rows[0].isActiveAndEnabled && rows[0].gameObject == inventory.gameObject,
                "one bar per inventory");
            var row = inventory.transform.Find("Loadout");
            Require(row && row.gameObject.activeInHierarchy && row.childCount == 8, "visible equipment row");
            Require(Find<InventorySlot>().Length == ActiveInventory.SlotCount, "stale equipment slots");
            float right = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                var cell = (RectTransform)row.Find("Slot " + (i + 1));
                Require(cell && cell.anchoredPosition.y == 0 && cell.anchoredPosition.x + cell.rect.xMin >= right,
                    "misaligned cell " + (i + 1));
                right = cell.anchoredPosition.x + cell.rect.xMax;
                Require(cell.Find("Icon").GetComponent<Image>().sprite &&
                    cell.Find("Binding").GetComponentInChildren<TMPro.TMP_Text>(true), "icon or key missing");
                if (i < ActiveInventory.SlotCount)
                    Require(cell.GetComponent<InventorySlot>().GetWeaponInfo(), "empty equipment slot");
            }
        }
    }
}
