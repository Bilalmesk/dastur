using Dastur.Core.Ask;
using Dastur.Core.Healing;
using Dastur.Core.Policy;

namespace Dastur.Windows;

/// <summary>
/// The model, as the policy's consultant. It answers one question about one step, choosing from the controls that
/// are actually on the screen, and everything it says is a proposal: the policy judges it, and a destructive step
/// or a control that is not on the list is refused whatever the model thinks.
/// </summary>
public sealed class ModelPolicyConsultant : IPolicyConsultant
{
    private readonly ModelHealer _healer;
    private readonly string _model;

    public ModelPolicyConsultant(HealOptions options)
    {
        _healer = new ModelHealer(options);
        _model = options.Model;
    }

    public string Name => $"the model ({_model})";

    /// <summary>The consultant the environment describes, or null when no model is configured.</summary>
    public static ModelPolicyConsultant? FromEnvironment()
    {
        var ask = AskModelOptions.FromEnvironment();
        if (!ask.IsConfigured) return null;

        return new ModelPolicyConsultant(new HealOptions
        {
            BaseUrl = ask.BaseUrl,
            Model = ask.Model,
            ApiKey = ask.ApiKey,
            TimeoutSeconds = Math.Max(ask.TimeoutSeconds, 60),
        });
    }

    public PolicyAnswer Ask(PolicyQuestion question)
    {
        var proposal = _healer.Propose(new HealRequest
        {
            Skill = question.Skill,
            Step = question.Step,
            Wanted = question.Wanted,
            Intent = Intent.For(question.Skill, question.Step),
            Candidates = question.Candidates,
            WindowTitle = question.WindowTitle,
            ScreenshotPng = question.ScreenshotPng,
            WhyItFailed = question.WhyItFailed,
        });

        return proposal is null
            ? new PolicyAnswer(null, 0, "the model gave no answer", _model)
            : new PolicyAnswer(proposal.Target, proposal.Confidence, proposal.Rationale, proposal.Model.Length > 0 ? proposal.Model : _model);
    }
}
