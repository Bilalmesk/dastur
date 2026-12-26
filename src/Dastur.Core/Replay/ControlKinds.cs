using System.Text;

namespace Dastur.Core.Replay;

/// <summary>
/// The kinds of control the window can name in its own language.
///
/// Windows describes a control by a type - Document, Edit, Button - and that word is ours, not the target's: the target
/// gave us the control's name and the program's name, and nothing else. So the record carries this token and the
/// window's own table turns it into a word, the same way it turns a reason code into a sentence. The list is the
/// contract the strings sweep reads: every token here must have a word in both tables, and a control type this list
/// does not know is said as a generic element rather than in English.
/// </summary>
public static class ControlKinds
{
    /// <summary>Every control type the window has a word for, as tokens.</summary>
    public static readonly string[] All =
    {
        "document", "edit", "button", "window", "pane", "menu", "menu-item", "list", "list-item", "text",
        "check-box", "combo-box", "hyperlink", "tab", "tab-item", "tree", "tree-item", "slider", "image",
        "group", "table", "data-item", "tool-bar", "scroll-bar", "split-button", "title-bar", "header",
        "header-item", "progress-bar", "custom",
    };

    /// <summary>The token for a Windows control type: "Document" becomes "document", "MenuItem" becomes "menu-item".</summary>
    public static string Token(string? controlType)
    {
        var raw = (controlType ?? "").Trim();
        if (raw.Length == 0) return "";
        var token = new StringBuilder();
        foreach (var c in raw)
        {
            if (char.IsUpper(c) && token.Length > 0) token.Append('-');
            token.Append(char.ToLowerInvariant(c));
        }
        var made = token.ToString();
        return Array.IndexOf(All, made) >= 0 ? made : "custom";
    }
}
