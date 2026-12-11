using System;
using System.Collections.Generic;
using HarmonyLib;
using UI.Builder;
using UI.CompanyWindow;

namespace Brakeman
{
    // Adds a "Brakeman" section to the end of the game's Company > Settings > Features page,
    // built with the game's own controls. Everything saves to Brakeman.json as it changes.
    [HarmonyPatch(typeof(SettingsPanelBuilder), "BuildFeatures")]
    internal static class SettingsPage
    {
        private static void Postfix(UIPanelBuilder builder)
        {
            try
            {
                Build(builder);
            }
            catch (Exception e)
            {
                ModEntry.Log?.Error("Brakeman: settings page: " + e);
            }
        }

        private static Settings S => Settings.Current;

        private static void Build(UIPanelBuilder builder)
        {
            builder.AddSection("Brakeman", b =>
            {
                b.AddField("Brakeman on the radio", b.AddToggle(() => S.Enabled, v => Set(() => S.Enabled = v)))
                    .Tooltip("Brakeman", "Talks you in when you shove toward cars or the end of the track. Ctrl+Shift+B also turns him on and off.");
                b.AddField("Voice", b.AddToggle(() => S.Sound, v => Set(() => S.Sound = v)))
                    .Tooltip("Voice", "Hear the brakeman over the radio.");
                b.AddField("Volume", b.AddSlider(() => S.Volume, () => $"{S.Volume * 100f:0}%",
                    v => S.Volume = v, 0f, 1f, false, _ => Settings.Save()));
                b.AddField("", b.AddButtonCompact("Radio check", () => Radio.Shared?.RadioCheck()));

                b.Spacer(6f);
                b.AddLabel("<b>Talk when…</b>");
                b.AddField("You're driving", b.AddToggle(() => S.CallManual, v => Set(() => S.CallManual = v)));
                b.AddField("AI engineer: yard mode", b.AddToggle(() => S.CallYard, v => Set(() => S.CallYard = v)));
                b.AddField("AI engineer: coupling waypoint", b.AddToggle(() => S.CallWaypointCouple, v => Set(() => S.CallWaypointCouple = v)))
                    .Tooltip("Coupling waypoint", "A waypoint placed on a car, so the engineer will couple to it.");
                b.AddField("AI engineer: other waypoints", b.AddToggle(() => S.CallWaypoint, v => Set(() => S.CallWaypoint = v)))
                    .Tooltip("Other waypoints", "The engineer stops short of cars on its own for these, so the calls are usually noise.");
                b.AddField("AI engineer: road mode", b.AddToggle(() => S.CallRoad, v => Set(() => S.CallRoad = v)));

                b.Spacer(6f);
                b.AddLabel("<b>Calls</b>");
                b.AddField("Car length", b.AddSlider(() => S.CarLengthFeet, () => $"{S.CarLengthFeet:0} ft",
                    v => S.CarLengthFeet = v, 30f, 90f, true, _ => Settings.Save()))
                    .Tooltip("Car length", "How long one “car” is when he counts them down.");
                b.AddField("Start calling at", b.AddSlider(() => S.MaxCars, () => $"{S.MaxCars} cars",
                    v => S.MaxCars = (int)v, 3f, 10f, true, _ => Settings.Save()));

                b.Spacer(6f);
                b.AddLabel("<b>On-screen panel</b>");
                b.AddField("Show panel", b.AddToggle(() => S.ShowPanel, v => Set(() => S.ShowPanel = v)))
                    .Tooltip("Panel", "Shows the call, a car-length gauge, the distance and your speed, as well as the voice.");
                b.AddField("Position", b.AddDropdown(new List<string> { "Top", "Bottom" }, S.ShowAtTop ? 0 : 1,
                    i => Set(() => S.ShowAtTop = i == 0)));
                b.AddField("Units", b.AddDropdown(new List<string> { "Feet", "Metres" }, S.Metric ? 1 : 0,
                    i => Set(() => S.Metric = i == 1)));
            });
        }

        private static void Set(Action change)
        {
            change();
            Settings.Save();
        }
    }
}
