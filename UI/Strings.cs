using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Markup;
using static GameSync.Core.Lang;

namespace GameSync.UI;

sealed class Strings : INotifyPropertyChanged
{
    public static Strings Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));

    public string Libraries => T("BIBLIOTECAS", "LIBRARIES");
    public string SyncShortcuts => T("Sincronizar accesos", "Sync shortcuts");
    public string Settings => T("Ajustes", "Settings");
    public string SearchPlaceholder => T("Buscar juego  (Ctrl+F)", "Search games  (Ctrl+F)");
    public string Search => T("Buscar juego", "Search games");
    public string RescanTooltip => T("Volver a buscar juegos (F5)", "Search for games again (F5)");
    public string Rescan => T("Volver a buscar juegos", "Search for games again");
    public string Play => T("Jugar", "Play");
    public string OpenInstallFolder => T("Abrir carpeta de instalación", "Open install folder");
    public string Running => T("Abierto", "Open");
    public string CloseTooltip => T("Cerrar (Esc)", "Close (Esc)");
    public string CloseSettings => T("Cerrar ajustes", "Close settings");
    public string Cancel => T("Cancelar", "Cancel");
    public string Save => T("Guardar", "Save");
    public string ShortcutsFolder => T("CARPETA DE ACCESOS DIRECTOS", "SHORTCUTS FOLDER");
    public string ShortcutsFolderExample => T(@"Ej.: C:\Users\vos\Escritorio\Juegos", @"E.g. C:\Users\you\Desktop\Games");
    public string Browse => T("Explorar", "Browse");
    public string ShortcutsHint => T(
        "Se crea un acceso por juego. GameSync solo modifica o borra los accesos que generó él; lo demás que tengas en la carpeta no se toca.",
        "One shortcut per game. GameSync only changes or removes the shortcuts it created; anything else in the folder is left alone.");
    public string SteamLibraries => T("BIBLIOTECAS DE STEAM", "STEAM LIBRARIES");
    public string SteamLibrariesHint => T(
        "Se detectan solas desde la configuración de Steam. Agregá otras solo si alguna no aparece.",
        "They're found automatically from Steam's settings. Only add one if it's missing.");
    public string Remove => T("Quitar", "Remove");
    public string RemoveLibrary => T("Quitar biblioteca", "Remove library");
    public string AddLibrary => T("Agregar biblioteca", "Add library");
    public string LanguageTitle => T("IDIOMA", "LANGUAGE");
    public string StartupTitle => T("INICIO DE WINDOWS", "WINDOWS STARTUP");
    public string StartWithWindows => T("Iniciar GameSync en la bandeja al encender la PC", "Start GameSync in the tray when the PC starts");
    public string StartWithWindowsHint => T(
        "Arranca sin abrir la ventana y, si elegiste una carpeta, sincroniza los accesos directos.",
        "It starts without opening the window and, if you chose a folder, syncs the shortcuts.");
}

sealed class TrExtension(string key) : MarkupExtension
{
    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding(key) { Source = Strings.Instance, Mode = BindingMode.OneWay }.ProvideValue(serviceProvider);
}
