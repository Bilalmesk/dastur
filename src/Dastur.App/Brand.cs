namespace Dastur.App;

/// <summary>
/// The program's name, in the language the window is in. One place, because the rule is that the language decides: Arabic
/// mode says دستور and English mode says Dastur, and no surface may say one while another says the other. A name typed
/// into a window title, a tray menu and a message one at a time is how a program ends up half-named.
/// </summary>
public static class Brand
{
    public static string Name(bool arabic) => arabic ? "دستور" : "Dastur";
}
