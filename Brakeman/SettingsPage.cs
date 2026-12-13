using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UI.Builder;
using UI.CompanyWindow;
using UI.PreferencesWindow;
using UnityEngine;

namespace Brakeman
{
    // The Brakeman page in Company > Settings (its own entry in the list, under "Mods"), built
    // with the game's own controls. Everything saves to Brakeman.json as it changes.
    //
    // SettingsPanelBuilder.Build makes its page list and hands it to AddListDetail in one go, and
    // its page type is private, so the transpiler swaps that one call for AddListDetailHook below,
    // which adds our entry to the list and builds our page when it's picked.
    [HarmonyPatch(typeof(SettingsPanelBuilder), nameof(SettingsPanelBuilder.Build))]
    public static class SettingsPage
    {
        internal const string ItemId = "brakeman";
        private static object _page;   // our SettingsPanelBuilder.Page
        private static MethodInfo _next;   // the call we replaced

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool done = false;
            foreach (CodeInstruction ins in instructions)
            {
                // The game's AddListDetail call, or another mod's hook that replaced it (Cruisin' does the
                // same): we wrap whichever is there and pass everything on to it.
                if (!done && (ins.opcode == OpCodes.Call || ins.opcode == OpCodes.Callvirt) && ins.operand is MethodInfo m
                    && m.IsGenericMethod && m.Name.StartsWith(nameof(UIPanelBuilder.AddListDetail), StringComparison.Ordinal)
                    && (m.DeclaringType == typeof(UIPanelBuilder) || m.IsStatic))
                {
                    Type pageType = m.GetGenericArguments()[0];
                    _next = m.GetGenericMethodDefinition();
                    ins.opcode = OpCodes.Call;
                    ins.operand = AccessTools.Method(typeof(SettingsPage), nameof(AddListDetailHook)).MakeGenericMethod(pageType);
                    done = true;
                }
                yield return ins;
            }
            if (!done)
                ModEntry.Log?.Warning("Brakeman: couldn't find the settings page list; no Brakeman page in Company > Settings.");
        }

        public static RectTransform AddListDetailHook<T>(ref UIPanelBuilder builder, IEnumerable<UIPanelBuilder.ListItem<T>> data,
            UIState<string> selectedItem, Action<UIPanelBuilder, T> builderClosure, float? listWidth, Action<UIPanelBuilder> listFooter)
            where T : class
        {
            List<UIPanelBuilder.ListItem<T>> items = data.ToList();
            T ours = null;
            try
            {
                if (_page == null || _page.GetType() != typeof(T))
                {
                    // Page(PageId id): any id the game doesn't use; we never let it see this page.
                    Type idType = typeof(T).GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)[0]
                        .GetParameters()[0].ParameterType;
                    _page = Activator.CreateInstance(typeof(T), BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                        null, new[] { Enum.ToObject(idType, 900) }, null);
                }
                ours = (T)_page;
                items.Add(new UIPanelBuilder.ListItem<T>(ItemId, ours, "Mods", "Brakeman"));
            }
            catch (Exception e)
            {
                ModEntry.Log?.Warning("Brakeman: couldn't add the settings page: " + e.Message);
            }

            Action<UIPanelBuilder, T> closure = (b, page) =>
            {
                if (ours != null && ReferenceEquals(page, ours))
                {
                    b.VScrollView(inner =>
                    {
                        inner.ConfigureLayout(null, new RectOffset(0, 4, 0, 0));
                        SafeBuild(inner);
                    });
                }
                else
                    builderClosure(b, page);
            };
            if (_next == null || (_next.DeclaringType == typeof(UIPanelBuilder) && !_next.IsStatic))
                return builder.AddListDetail(items, selectedItem, closure, listWidth, listFooter);
            object[] args = { builder, items, selectedItem, closure, listWidth, listFooter };
            var result = (RectTransform)_next.MakeGenericMethod(typeof(T)).Invoke(null, args);
            builder = (UIPanelBuilder)args[0];
            return result;
        }

        private static Settings S => Settings.Current;

        private static void SafeBuild(UIPanelBuilder b)
        {
            try
            {
                Build(b);
            }
            catch (Exception e)
            {
                ModEntry.Log?.Error("Brakeman: settings page: " + e);
                b.AddLabel("Couldn't build the Brakeman settings; edit Brakeman.json in the mod folder instead.");
            }
        }

        private static void Build(UIPanelBuilder b)
        {
            b.AddSection("Brakeman", s =>
            {
                s.AddField("Brakeman on the radio", s.AddToggle(() => S.Enabled, v => Set(() => S.Enabled = v)))
                    .Tooltip("Brakeman", "Talks you in when you shove toward cars or the end of the track. Ctrl+Shift+B also turns him on and off.");
                s.AddField("Voice", s.AddToggle(() => S.Sound, v => Set(() => S.Sound = v)))
                    .Tooltip("Voice", "Hear the brakeman over the radio. His volume is under Preferences > Sound.");
                s.AddField("", s.AddButtonCompact("Radio check", () => Radio.Shared?.RadioCheck()));
            });

            b.AddSection("Talk When…", s =>
            {
                s.AddField("You're driving", s.AddToggle(() => S.CallManual, v => Set(() => S.CallManual = v)));
                s.AddField("AE: Yard mode", s.AddToggle(() => S.CallYard, v => Set(() => S.CallYard = v)));
                s.AddField("AE: Coupling waypoint", s.AddToggle(() => S.CallWaypointCouple, v => Set(() => S.CallWaypointCouple = v)))
                    .Tooltip("Coupling waypoint", "A waypoint placed on a car, so the engineer will couple to it.");
                s.AddField("AE: Other waypoints", s.AddToggle(() => S.CallWaypoint, v => Set(() => S.CallWaypoint = v)))
                    .Tooltip("Other waypoints", "The engineer stops short of cars on its own for these, so the calls are usually noise.");
                s.AddField("AE: Road mode", s.AddToggle(() => S.CallRoad, v => Set(() => S.CallRoad = v)));
            });

            b.AddSection("Calls", s =>
            {
                s.AddField("Car length", s.AddSlider(() => S.CarLengthFeet, () => $"{S.CarLengthFeet:0} ft",
                    v => S.CarLengthFeet = v, 30f, 90f, true, _ => Settings.Save()))
                    .Tooltip("Car length", "How long one “car” is when he counts them down.");
                s.AddField("Start calling at", s.AddSlider(() => S.MaxCars, () => $"{S.MaxCars} cars",
                    v => S.MaxCars = (int)v, 3f, 10f, true, _ => Settings.Save()));
            });

            b.AddSection("On-Screen Panel", s =>
            {
                s.AddField("Show panel", s.AddToggle(() => S.ShowPanel, v => Set(() => S.ShowPanel = v)))
                    .Tooltip("Panel", "Shows the call, a car-length gauge, the distance and your speed, as well as the voice.");
                s.AddField("Position", s.AddDropdown(new List<string> { "Top", "Bottom" }, S.ShowAtTop ? 0 : 1,
                    i => Set(() => S.ShowAtTop = i == 0)));
                s.AddField("Units", s.AddDropdown(new List<string> { "Feet", "Metres" }, S.Metric ? 1 : 0,
                    i => Set(() => S.Metric = i == 1)));
            });

            b.AddLabel("<size=90%>Find other great mods at RailroaderMods.com</size>");
        }

        private static void Set(Action change)
        {
            change();
            Settings.Save();
        }
    }

    // A "Brakeman" volume slider on Preferences > Sound, styled like the game's own and placed
    // after them (before the tab's bottom spacer). 100 = normal, up to 200 like the others.
    [HarmonyPatch(typeof(PreferencesBuilder), "BuildTabSound")]
    public static class SoundTab
    {
        // Swap the tab's last AddExpandingVerticalSpacer() for SpacerHook, which adds our row first.
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo spacer = AccessTools.Method(typeof(UIPanelBuilder), nameof(UIPanelBuilder.AddExpandingVerticalSpacer));
            List<CodeInstruction> list = instructions.ToList();
            int at = list.FindLastIndex(i => i.Calls(spacer));
            if (at >= 0)
            {
                list[at].opcode = OpCodes.Call;
                list[at].operand = AccessTools.Method(typeof(SoundTab), nameof(SpacerHook));
            }
            else
                ModEntry.Log?.Warning("Brakeman: couldn't place the volume slider on Preferences > Sound.");
            return list;
        }

        public static void SpacerHook(ref UIPanelBuilder builder)
        {
            AddSlider(ref builder);
            builder.AddExpandingVerticalSpacer();
        }

        private static void AddSlider(ref UIPanelBuilder builder)
        {
            try
            {
                builder.HStack(row =>
                {
                    row.AddLabel("Brakeman").Width(140f);
                    row.AddSlider(() => Settings.Current.Volume, () => Mathf.RoundToInt(Settings.Current.Volume * 100f).ToString(),
                        v => Settings.Current.Volume = v, 0f, 2f, false, _ =>
                        {
                            Settings.Save();
                            Radio.Shared?.RadioCheck();
                        }).FlexibleWidth();
                }).Height(32f);
            }
            catch (Exception e)
            {
                ModEntry.Log?.Error("Brakeman: volume slider: " + e);
            }
        }
    }
}
