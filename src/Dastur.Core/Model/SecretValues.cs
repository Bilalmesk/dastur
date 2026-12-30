namespace Dastur.Core.Model;

/// <summary>
/// Whether a value a step typed is one a window must never print.
///
/// The window is about to show, for every step of a run that stopped, the control it resolved and the value it used - so a
/// person can see for themselves that it typed into the wrong field. That is worth having, and it is worth nothing next to
/// printing a password. Two signals, and neither is a guess: the control's own description (a field called "Password",
/// "PIN", "API key", "token") and the platform's own answer for a field that masks what is typed into it, which the Windows
/// resolver reads from UI Automation and carries on the element it found.
///
/// What this deliberately does not do: look at the value and decide it looks random. A long string is not a secret and a
/// short one can be, and a rule that guesses would hide ordinary text and miss the thing it was written for.
/// </summary>
public static class SecretValues
{
    /// <summary>The words a field's own description uses when it takes a secret.</summary>
    private static readonly string[] Words =
    {
        "password", "passwd", "passphrase", "passcode", "pin", "secret", "token", "api key", "apikey", "api-key",
        "private key", "credential", "recovery code", "one-time code", "otp",
    };

    /// <summary>Whether the control's own description says it takes a secret.</summary>
    public static bool LooksSecret(ElementTarget? target)
    {
        if (target is null) return false;
        foreach (var said in new[] { target.Name, target.AutomationId })
        {
            if (string.IsNullOrWhiteSpace(said)) continue;
            var lower = said.ToLowerInvariant();
            foreach (var word in Words)
            {
                if (lower.Contains(word, StringComparison.Ordinal)) return true;
            }
        }
        return false;
    }

    /// <summary>
    /// What a person is told instead of the value: that something was typed, and how much of it. The count is there because
    /// "typed nothing" and "typed nine characters" are different diagnoses of the same wrong field.
    ///
    /// The count is itself a little information: a reader learns how long the secret is. That is the trade, made on
    /// purpose. The length is what lets a person see "it typed 20 characters into a field that takes 8", which is the
    /// diagnosis this line exists for; the value is the secret and the count is the evidence. So the count stays, and
    /// whoever next wonders whether it should be hidden too has the answer here rather than having to work it out again.
    /// </summary>
    public static string Said(int characters) => characters <= 0
        ? "typed (hidden)"
        : characters == 1 ? "typed (hidden, 1 character)" : $"typed (hidden, {characters} characters)";
}
