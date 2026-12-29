using AllHeroesAreVisibleInBattle.Core;
using AllHeroesAreVisibleInBattle.Data;
using TaleWorlds.InputSystem;

namespace AllHeroesAreVisibleInBattle.Mcm;

// Created by McmBridge.Load. Reads the live values, players change them in the middle of a game.
internal sealed class McmSettingsReader : McmBridge
{
    internal override bool HasSettings() => MCMSettings.Instance != null;

    internal override HighlightModeType? HighlightMode() => MCMSettings.Instance?.HighlightMode?.SelectedValue?.Mode;

    internal override InputKey? KeyboardKey() => MCMSettings.Instance?.KeyboardKey?.SelectedValue?.Key;

    internal override InputKey? ControllerKey() => MCMSettings.Instance?.ControllerKey?.SelectedValue?.Key;

    internal override int HighlightDistance() => MCMSettings.Instance?.HighlightDistance ?? ModConfiguration.HighlightDistanceDefault;

    internal override bool ShowNames() => MCMSettings.Instance?.ShowNames ?? ModConfiguration.ShowNamesDefault;

    internal override bool LoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;
}
