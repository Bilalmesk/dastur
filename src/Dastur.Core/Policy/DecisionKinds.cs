namespace Dastur.Core.Policy;

/// <summary>
/// Every way a step can be decided, and every rule that can decide it, as closed lists.
///
/// A window says a decision in its own language by looking the kind up in its table. When the lookup misses, the honest
/// thing is not to print the engine's English sentence or the raw id: it is to say that this window has no words for this
/// decision, and to let the log carry the rest. That only works if a kind cannot be invented at a call site, so the policy
/// names them from here, the strings sweep reads these lists, and a kind with no sentence in either table fails the sweep
/// rather than reaching a screen.
/// </summary>
public static class DecisionKinds
{
    /// <summary>The rules that can decide a step, as the ids the window has words for.</summary>
    public static readonly string[] Rules =
    {
        "geometry", "description", "window", "shape", "model",
    };

    /// <summary>Why a step went where it went, as the ids the window has words for.</summary>
    public static readonly string[] Whys =
    {
        "where-recorded", "window-moved", "screen-moved", "by-id", "by-name", "window-right", "learned-before",
    };
}
