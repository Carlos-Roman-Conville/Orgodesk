using System.Runtime.CompilerServices;
using Crc.AppShell.Ui;
using Crc.AppShell.WinForms;

namespace Orgodesk.Commands.Tests;

/// <summary>Windows in tests are painted light with default UI preferences; no test reads the person's %APPDATA%\Orgo\ui.json.</summary>
internal static class SkinSource
{
    [ModuleInitializer]
    internal static void Init() => OrgoSkin.Source = () => (new UiPreferences(), OrgoTheme.Light);
}
