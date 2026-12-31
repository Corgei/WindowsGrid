using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace WindowsGrid.Core;

/// <summary>
/// The texts of the user interface. English is in Strings.resx, and each translation is in
/// Strings.&lt;language&gt;.resx. A text that has no translation appears in English.
/// </summary>
public static class Strings
{
    /// <summary>The setting that follows the display language of Windows.</summary>
    public const string Automatic = "auto";

    /// <summary>The languages of the interface, each with its own name for itself.</summary>
    public static IReadOnlyList<(string Code, string Name)> Languages { get; } =
        [("en", "English"), ("vi", "Tiếng Việt")];

    public static ResourceManager Resources { get; } = new("WindowsGrid.Core.Strings", typeof(Strings).Assembly);

    private static CultureInfo? _culture;

    /// <summary>Selects the language of all texts that are read from now on.</summary>
    /// <param name="language">A code from <see cref="Languages"/>, or <see cref="Automatic"/>.</param>
    public static void Use(string language) =>
        _culture = language == Automatic ? null : CultureInfo.GetCultureInfo(language);

    public static string Settings_Title => Get();
    public static string Settings_Install => Get();
    public static string Settings_InstallTip => Get();
    public static string Settings_Save => Get();
    public static string Settings_Cancel => Get();
    public static string Settings_GridTab => Get();
    public static string Settings_Size => Get();
    public static string Settings_Columns => Get();
    public static string Settings_Rows => Get();
    public static string Settings_Transpose => Get();
    public static string Settings_Overlay => Get();
    public static string Settings_LinesColor => Get();
    public static string Settings_BackgroundColor => Get();
    public static string Settings_SelectionColor => Get();
    public static string Settings_Opacity => Get();
    public static string Settings_Blur => Get();
    public static string Settings_Cover => Get();
    public static string Settings_InputTab => Get();
    public static string Settings_InputHint => Get();
    public static string Settings_ResizeInputs => Get();
    public static string Settings_MoveInputs => Get();
    public static string Settings_Add => Get();
    public static string Settings_Remove => Get();
    public static string Settings_GeneralTab => Get();
    public static string Settings_Language => Get();
    public static string Settings_LanguageAuto => Get();
    public static string Settings_Startup => Get();
    public static string Settings_Splash => Get();
    public static string Settings_Updates => Get();
    public static string Settings_WindowsSettings => Get();
    public static string Settings_DragContents => Get();
    public static string Settings_Shake => Get();
    public static string Install_Question => Get();
    public static string Input_Title => Get();
    public static string Input_Prompt => Get();
    public static string Input_Conflict => Get();
    public static string Input_ResizeRequired => Get();
    public static string Input_Key => Get();
    public static string Input_MouseRight => Get();
    public static string Input_MouseMiddle => Get();
    public static string Input_MouseX1 => Get();
    public static string Input_MouseX2 => Get();
    public static string Tray_Settings => Get();
    public static string Tray_Enabled => Get();
    public static string Tray_CheckForUpdates => Get();
    public static string Tray_GetUpdate => Get();
    public static string Tray_About => Get();
    public static string Tray_Exit => Get();
    public static string About_Title => Get();
    public static string About_Description => Get();
    public static string Update_Title => Get();
    public static string Update_Available => Get();
    public static string Update_UpToDate => Get();
    public static string Update_NoRelease => Get();
    public static string Update_Failed => Get();
    public static string App_AlreadyRunning => Get();
    public static string App_InputFailed => Get();
    public static string App_SettingsUnreadable => Get();
    public static string Uninstall_Question => Get();
    public static string Uninstall_CloseFirst => Get();
    public static string Uninstall_Done => Get();
    public static string Settings_ResetHotkey => Get();
    public static string Settings_Change => Get();
    public static string Settings_HotkeyOff => Get();
    public static string Input_HotkeyPrompt => Get();
    public static string Tray_Reset => Get();
    public static string Tray_SetOriginal => Get();
    public static string Tray_NoWindows => Get();
    public static string Tray_ActiveWindow => Get();
    public static string Reset_Title => Get();
    public static string Reset_Approximate => Get();
    public static string Reset_Unknown => Get();
    public static string Reset_Denied => Get();
    public static string Reset_NotAWindow => Get();
    public static string Reset_Set => Get();
    public static string Reset_HotkeyTaken => Get();
    public static string Update_Question => Get();
    public static string Update_Details => Get();
    public static string Update_Manual => Get();
    public static string Update_Now => Get();
    public static string Update_Later => Get();
    public static string Update_Notes => Get();
    public static string Update_OpenPage => Get();
    public static string Update_Downloading => Get();
    public static string Update_Starting => Get();
    public static string Update_InstallFailed => Get();
    public static string Update_WrongVersion => Get();
    public static string Update_NotStarted => Get();
    public static string Update_Done => Get();
    public static string Update_RolledBack => Get();
    public static string Settings_LayoutHotkey => Get();
    public static string Tray_Layouts => Get();
    public static string Tray_NoLayouts => Get();
    public static string Tray_UndoLayout => Get();
    public static string Tray_SaveLayout => Get();
    public static string Tray_LayoutHotkey => Get();
    public static string Tray_DeleteLayout => Get();
    public static string Layout_Title => Get();
    public static string Layout_SaveTitle => Get();
    public static string Layout_Name => Get();
    public static string Layout_DefaultName => Get();
    public static string Layout_Windows => Get();
    public static string Layout_Replace => Get();
    public static string Layout_Delete => Get();
    public static string Layout_WriteFailed => Get();
    public static string Layout_Saved => Get();
    public static string Layout_SavedMenu => Get();
    public static string Layout_Done => Get();
    public static string Layout_NothingMoved => Get();
    public static string Layout_Missing => Get();
    public static string Layout_Failed => Get();
    public static string Layout_NoMonitor => Get();

    private static string Get([CallerMemberName] string name = "") =>
        Resources.GetString(name, _culture ?? CultureInfo.CurrentUICulture) ?? name;
}
