using CoreGraphics;
using Foundation;
using UIKit;

namespace DecisionMaker;

public sealed class HeroScenario
{
    public string Id { get; init; }
    public string Title { get; init; }
    public string Subtitle { get; init; }
}

public sealed class DecisionViewController : UIViewController
{
    private readonly DecisionViewModel viewModel = new();
    private readonly UIScrollView scrollView = new();
    private readonly UIStackView contentView = new()
    {
        Axis = UILayoutConstraintAxis.Vertical,
        Spacing = 18,
        Alignment = UIStackViewAlignment.Fill,
        LayoutMarginsRelativeArrangement = true,
    };

    private readonly UILabel latencyLabel = new();
    private readonly UILabel delegateLabel = new();
    private readonly UILabel offlineLabel = new();
    private readonly UILabel hudErrorLabel = new();
    private readonly UILabel scenarioSubtitleLabel = new();
    private readonly UIStackView scenarioButtonsStack = new();
    private readonly UIStackView samplePromptsStack = new();
    private readonly UITextView inputTextView = new();
    private readonly UIButton decideButton = new(UIButtonType.System);
    private readonly UIActivityIndicatorView activityIndicator =
        new(UIActivityIndicatorViewStyle.Medium);

    private readonly UIStackView verdictContainer = new()
    {
        Axis = UILayoutConstraintAxis.Vertical,
        Spacing = 8,
        Hidden = true,
    };
    private readonly UILabel verdictSubheaderLabel = new();
    private readonly UIButton summaryCardButton = new(UIButtonType.Custom);
    private readonly UILabel summaryFlagLabel = new();
    private readonly UILabel summaryPercentageLabel = new();
    private readonly UILabel summaryChevronLabel = new();
    private readonly UIStackView detailsStack = new()
    {
        Axis = UILayoutConstraintAxis.Vertical,
        Spacing = 10,
        Hidden = true,
    };

    private readonly HeroScenario[] heroScenarios =
    [
        new HeroScenario
        {
            Id = "phishing",
            Title = "Phishing Shield",
            Subtitle = "Detects scams, phishing vectors & risk score",
        },
        new HeroScenario
        {
            Id = "ticket_triage",
            Title = "Support Triage",
            Subtitle = "Routes customer tickets, urgency & severity",
        },
        new HeroScenario
        {
            Id = "llm_guardrails",
            Title = "AI Guardrails",
            Subtitle = "Screens prompt injection, jailbreaks & safety",
        },
    ];

    private readonly UIButton[] scenarioButtons = new UIButton[3];
    private bool isVerdictSectionExpanded;

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        SetupNavigationBar();
        SetupUi();
        SetupDismissKeyboardGesture();

        viewModel.OnSettingsChanged = () =>
            BeginInvokeOnMainThread(UpdateUi);
        UpdateUi();
    }

    private void SetupNavigationBar()
    {
        Title = "Decision Maker";
        NavigationController?.NavigationBar.PrefersLargeTitles = false;

        var settingsItem = new UIBarButtonItem(
            UIBarButtonSystemItem.Action,
            (sender, args) =>
            {
                var settings = new DecisionSettingsViewController(viewModel);
                PresentViewController(
                    new UINavigationController(settings),
                    animated: true,
                    completionHandler: null);
            });
        settingsItem.Title = "Settings";
        NavigationItem.RightBarButtonItem = settingsItem;
    }

    private void SetupUi()
    {
        View.BackgroundColor = UIColor.SystemBackground;

        scrollView.TranslatesAutoresizingMaskIntoConstraints = false;
        scrollView.KeyboardDismissMode = UIScrollViewKeyboardDismissMode.Interactive;
        View.AddSubview(scrollView);

        contentView.TranslatesAutoresizingMaskIntoConstraints = false;
        contentView.LayoutMargins = new UIEdgeInsets(8, 16, 24, 16);
        scrollView.AddSubview(contentView);

        NSLayoutConstraint.ActivateConstraints(
        [
            scrollView.TopAnchor.ConstraintEqualTo(View.SafeAreaLayoutGuide.TopAnchor),
            scrollView.LeadingAnchor.ConstraintEqualTo(View.LeadingAnchor),
            scrollView.TrailingAnchor.ConstraintEqualTo(View.TrailingAnchor),
            scrollView.BottomAnchor.ConstraintEqualTo(View.BottomAnchor),

            contentView.TopAnchor.ConstraintEqualTo(scrollView.TopAnchor),
            contentView.LeadingAnchor.ConstraintEqualTo(scrollView.LeadingAnchor),
            contentView.TrailingAnchor.ConstraintEqualTo(scrollView.TrailingAnchor),
            contentView.BottomAnchor.ConstraintEqualTo(scrollView.BottomAnchor),
            contentView.WidthAnchor.ConstraintEqualTo(scrollView.WidthAnchor),
        ]);

        SetupHud();
        SetupScenarioPicker();
        SetupSamplePrompts();
        SetupInputSection();
        SetupVerdictSection();
    }

    private void SetupHud()
    {
        var container = new UIView
        {
            TranslatesAutoresizingMaskIntoConstraints = false,
            BackgroundColor = UIColor.SecondarySystemBackground,
        };
        container.Layer.CornerRadius = 8;

        var innerStack = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Vertical,
            Spacing = 4,
            TranslatesAutoresizingMaskIntoConstraints = false,
        };

        var row = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Spacing = 6,
            Alignment = UIStackViewAlignment.Center,
        };

        latencyLabel.Font = UIFont.BoldSystemFontOfSize(12);
        latencyLabel.TextColor = UIColor.SystemGreen;

        var dot = new UILabel
        {
            Text = "•",
            Font = UIFont.SystemFontOfSize(12),
            TextColor = UIColor.SecondaryLabel,
        };

        delegateLabel.Font = UIFont.SystemFontOfSize(12, UIFontWeight.Medium);
        delegateLabel.TextColor = UIColor.SecondaryLabel;

        var spacer = new UIView();
        spacer.SetContentHuggingPriority(1, UILayoutConstraintAxis.Horizontal);

        offlineLabel.Text = "100% Offline";
        offlineLabel.Font = UIFont.SystemFontOfSize(12, UIFontWeight.Medium);
        offlineLabel.TextColor = UIColor.SecondaryLabel;

        row.AddArrangedSubview(latencyLabel);
        row.AddArrangedSubview(dot);
        row.AddArrangedSubview(delegateLabel);
        row.AddArrangedSubview(spacer);
        row.AddArrangedSubview(offlineLabel);

        hudErrorLabel.Font = UIFont.SystemFontOfSize(12);
        hudErrorLabel.TextColor = UIColor.SystemRed;
        hudErrorLabel.Lines = 0;
        hudErrorLabel.Hidden = true;

        innerStack.AddArrangedSubview(row);
        innerStack.AddArrangedSubview(hudErrorLabel);
        container.AddSubview(innerStack);

        NSLayoutConstraint.ActivateConstraints(
        [
            innerStack.TopAnchor.ConstraintEqualTo(container.TopAnchor, 8),
            innerStack.LeadingAnchor.ConstraintEqualTo(container.LeadingAnchor, 12),
            innerStack.TrailingAnchor.ConstraintEqualTo(container.TrailingAnchor, -12),
            innerStack.BottomAnchor.ConstraintEqualTo(container.BottomAnchor, -8),
        ]);

        contentView.AddArrangedSubview(container);
    }

    private void SetupScenarioPicker()
    {
        var section = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Vertical,
            Spacing = 8,
        };

        var header = MakeHeader("SELECT SCENARIO");
        section.AddArrangedSubview(header);

        scenarioButtonsStack.Axis = UILayoutConstraintAxis.Horizontal;
        scenarioButtonsStack.Spacing = 8;
        scenarioButtonsStack.Distribution = UIStackViewDistribution.FillEqually;

        for (var index = 0; index < heroScenarios.Length; index++)
        {
            var scenario = heroScenarios[index];
            var button = new UIButton(UIButtonType.System);
            button.SetTitle(scenario.Title, UIControlState.Normal);
            button.TitleLabel.Font = UIFont.BoldSystemFontOfSize(11);
            button.Tag = index;
            button.TouchUpInside += DidSelectScenario;
            scenarioButtons[index] = button;
            scenarioButtonsStack.AddArrangedSubview(button);
        }

        section.AddArrangedSubview(scenarioButtonsStack);

        scenarioSubtitleLabel.Font = UIFont.SystemFontOfSize(12);
        scenarioSubtitleLabel.TextColor = UIColor.SecondaryLabel;
        scenarioSubtitleLabel.Lines = 0;
        section.AddArrangedSubview(scenarioSubtitleLabel);
        contentView.AddArrangedSubview(section);
    }

    private void SetupSamplePrompts()
    {
        var section = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Vertical,
            Spacing = 8,
        };
        section.AddArrangedSubview(MakeHeader("SAMPLE PROMPTS (TAP TO PREFILL)"));

        samplePromptsStack.Axis = UILayoutConstraintAxis.Vertical;
        samplePromptsStack.Spacing = 6;
        section.AddArrangedSubview(samplePromptsStack);
        contentView.AddArrangedSubview(section);
    }

    private void SetupInputSection()
    {
        var section = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Vertical,
            Spacing = 6,
        };
        section.AddArrangedSubview(MakeHeader("INPUT TEXT"));

        var row = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Spacing = 8,
            Alignment = UIStackViewAlignment.Bottom,
        };

        inputTextView.Font = UIFont.SystemFontOfSize(14);
        inputTextView.Layer.CornerRadius = 8;
        inputTextView.Layer.BorderWidth = 1;
        inputTextView.Layer.BorderColor = UIColor.Separator.CGColor;
        inputTextView.BackgroundColor = UIColor.SecondarySystemBackground;
        inputTextView.TextContainerInset = new UIEdgeInsets(8, 8, 8, 8);
        inputTextView.ScrollEnabled = false;
        inputTextView.TranslatesAutoresizingMaskIntoConstraints = false;
        inputTextView.Changed += (_, _) => viewModel.InputText = inputTextView.Text;
        inputTextView.HeightAnchor.ConstraintGreaterThanOrEqualTo(58).Active = true;

        decideButton.SetTitle("Decide", UIControlState.Normal);
        decideButton.TitleLabel.Font = UIFont.BoldSystemFontOfSize(11);
        decideButton.TranslatesAutoresizingMaskIntoConstraints = false;
        decideButton.WidthAnchor.ConstraintEqualTo(72).Active = true;
        decideButton.HeightAnchor.ConstraintEqualTo(58).Active = true;
        decideButton.TouchUpInside += async (_, _) =>
        {
            inputTextView.ResignFirstResponder();
            await viewModel.EvaluateScenario();
        };

        activityIndicator.HidesWhenStopped = true;
        activityIndicator.TranslatesAutoresizingMaskIntoConstraints = false;
        decideButton.AddSubview(activityIndicator);
        NSLayoutConstraint.ActivateConstraints(
        [
            activityIndicator.CenterXAnchor.ConstraintEqualTo(decideButton.CenterXAnchor),
            activityIndicator.CenterYAnchor.ConstraintEqualTo(decideButton.CenterYAnchor),
        ]);

        row.AddArrangedSubview(inputTextView);
        row.AddArrangedSubview(decideButton);
        section.AddArrangedSubview(row);
        contentView.AddArrangedSubview(section);
    }

    private void SetupVerdictSection()
    {
        verdictContainer.Hidden = true;

        var header = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Distribution = UIStackViewDistribution.EqualSpacing,
        };
        header.AddArrangedSubview(MakeHeader("INSTANT VERDICTS"));

        verdictSubheaderLabel.Text = "Single Forward Pass";
        verdictSubheaderLabel.Font = UIFont.SystemFontOfSize(11);
        verdictSubheaderLabel.TextColor = UIColor.SecondaryLabel;
        header.AddArrangedSubview(verdictSubheaderLabel);
        verdictContainer.AddArrangedSubview(header);

        summaryCardButton.Layer.CornerRadius = 12;
        summaryCardButton.Layer.BorderWidth = 1.5f;
        summaryCardButton.ClipsToBounds = true;
        summaryCardButton.TouchUpInside += (_, _) =>
        {
            isVerdictSectionExpanded = !isVerdictSectionExpanded;
            detailsStack.Hidden = !isVerdictSectionExpanded;
            summaryChevronLabel.Text = isVerdictSectionExpanded ? "⌃" : "⌄";
            verdictSubheaderLabel.Text =
                isVerdictSectionExpanded ? "Hide Details" : "Single Forward Pass";
        };

        var summaryStack = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Spacing = 12,
            Alignment = UIStackViewAlignment.Center,
            TranslatesAutoresizingMaskIntoConstraints = false,
            LayoutMarginsRelativeArrangement = true,
        };
        summaryStack.LayoutMargins = new UIEdgeInsets(12, 14, 12, 14);

        summaryFlagLabel.Font = UIFont.BoldSystemFontOfSize(16);
        summaryPercentageLabel.Font = UIFont.BoldSystemFontOfSize(18);
        summaryPercentageLabel.TextAlignment = UITextAlignment.Right;
        summaryChevronLabel.Font = UIFont.SystemFontOfSize(16);

        var summarySpacer = new UIView();
        summarySpacer.SetContentHuggingPriority(1, UILayoutConstraintAxis.Horizontal);
        summaryStack.AddArrangedSubview(summaryFlagLabel);
        summaryStack.AddArrangedSubview(summarySpacer);
        summaryStack.AddArrangedSubview(summaryPercentageLabel);
        summaryStack.AddArrangedSubview(summaryChevronLabel);

        summaryCardButton.AddSubview(summaryStack);
        NSLayoutConstraint.ActivateConstraints(
        [
            summaryStack.TopAnchor.ConstraintEqualTo(summaryCardButton.TopAnchor),
            summaryStack.LeadingAnchor.ConstraintEqualTo(summaryCardButton.LeadingAnchor),
            summaryStack.TrailingAnchor.ConstraintEqualTo(summaryCardButton.TrailingAnchor),
            summaryStack.BottomAnchor.ConstraintEqualTo(summaryCardButton.BottomAnchor),
        ]);

        verdictContainer.AddArrangedSubview(summaryCardButton);
        verdictContainer.AddArrangedSubview(detailsStack);
        contentView.AddArrangedSubview(verdictContainer);
    }

    private void SetupDismissKeyboardGesture()
    {
        var tap = new UITapGestureRecognizer(() => View.EndEditing(true))
        {
            CancelsTouchesInView = false,
        };
        View.AddGestureRecognizer(tap);
    }

    private void DidSelectScenario(object sender, EventArgs args)
    {
        if (sender is not UIButton button ||
            button.Tag < 0 ||
            button.Tag >= heroScenarios.Length)
            return;

        isVerdictSectionExpanded = false;
        viewModel.SelectPreset(heroScenarios[button.Tag].Id);
        scrollView.SetContentOffset(CGPoint.Empty, animated: true);
    }

    private UILabel MakeHeader(string text)
    {
        return new UILabel
        {
            Text = text,
            Font = UIFont.BoldSystemFontOfSize(12),
            TextColor = UIColor.SecondaryLabel,
        };
    }

    private void UpdateUi()
    {
        if (viewModel.EvalLatencyMs > 0)
            latencyLabel.Text = $"⚡ {viewModel.EvalLatencyMs:F1} ms";
        else
            latencyLabel.Text = null;

        delegateLabel.Text =
            viewModel.selectedDelegate == MediaPipeTasksDecision.DecisionMakerDelegate.Gpu
                ? "Metal (GPU)"
                : "XNNPACK (CPU)";

        hudErrorLabel.Text = viewModel.ErrorMessage;
        hudErrorLabel.Hidden = string.IsNullOrEmpty(viewModel.ErrorMessage);

        for (var index = 0; index < scenarioButtons.Length; index++)
        {
            var button = scenarioButtons[index];
            var selected = viewModel.SelectedPresetId == heroScenarios[index].Id;
            button.BackgroundColor = selected
                ? UIColor.Label.ColorWithAlpha(0.18f)
                : UIColor.Label.ColorWithAlpha(0.05f);
            button.Layer.CornerRadius = 10;
            button.Layer.BorderWidth = selected ? 1.5f : 0;
            button.Layer.BorderColor = selected
                ? UIColor.Label.ColorWithAlpha(0.3f).CGColor
                : UIColor.Clear.CGColor;
            button.Enabled = !viewModel.IsEvaluating;
        }

        var scenario = Array.Find(
            heroScenarios,
            item => item.Id == viewModel.SelectedPresetId);
        scenarioSubtitleLabel.Text = scenario?.Subtitle;

        RebuildSamplePrompts();

        if (inputTextView.Text != viewModel.InputText)
            inputTextView.Text = viewModel.InputText;

        decideButton.Enabled = !viewModel.IsEvaluating && viewModel.IsModelLoaded;
        if (viewModel.ShowSlowInferenceIndicator)
            activityIndicator.StartAnimating();
        else
            activityIndicator.StopAnimating();

        RebuildVerdictSection();
    }

    private void RebuildSamplePrompts()
    {
        while (samplePromptsStack.ArrangedSubviews.Length > 0)
        {
            var subview = samplePromptsStack.ArrangedSubviews[0];
            samplePromptsStack.RemoveArrangedSubview(subview);
            subview.RemoveFromSuperview();
        }

        foreach (var query in viewModel.CandidateQueries)
        {
            var isCurrent = viewModel.InputText == query;
            var button = new UIButton(UIButtonType.System)
            {
                BackgroundColor = isCurrent
                    ? UIColor.Label.ColorWithAlpha(0.10f)
                    : UIColor.Label.ColorWithAlpha(0.04f),
                Enabled = !viewModel.IsEvaluating,
                HorizontalAlignment = UIControlContentHorizontalAlignment.Left,
            };
            button.SetTitle(query, UIControlState.Normal);
            button.SetTitleColor(
                isCurrent ? UIColor.Label : UIColor.SecondaryLabel,
                UIControlState.Normal);
            button.TitleLabel.Font = UIFont.SystemFontOfSize(12);
            button.TitleLabel.Lines = 0;
            button.Layer.CornerRadius = 8;
            button.Layer.BorderWidth = isCurrent ? 1 : 0;
            button.Layer.BorderColor = isCurrent
                ? UIColor.Label.ColorWithAlpha(0.25f).CGColor
                : UIColor.Clear.CGColor;
            button.TouchUpInside += (_, _) =>
            {
                isVerdictSectionExpanded = false;
                viewModel.ApplyCandidateQuery(query);
            };
            samplePromptsStack.AddArrangedSubview(button);
        }
    }

    private void RebuildVerdictSection()
    {
        if (viewModel.QuestionResults.Length == 0)
        {
            verdictContainer.Hidden = true;
            return;
        }

        verdictContainer.Hidden = false;
        var summary = PrimaryVerdictSummary();
        summaryFlagLabel.Text = summary.Flag;
        summaryFlagLabel.TextColor = summary.Color;
        summaryPercentageLabel.Text = summary.Percentage;
        summaryPercentageLabel.TextColor = summary.Color;
        summaryChevronLabel.TextColor = summary.Color;
        summaryCardButton.BackgroundColor = summary.Color.ColorWithAlpha(0.12f);
        summaryCardButton.Layer.BorderColor =
            summary.Color.ColorWithAlpha(0.35f).CGColor;

        while (detailsStack.ArrangedSubviews.Length > 0)
        {
            var subview = detailsStack.ArrangedSubviews[0];
            detailsStack.RemoveArrangedSubview(subview);
            subview.RemoveFromSuperview();
        }

        foreach (var result in viewModel.QuestionResults)
        {
            var card = result.Type.rawValue switch
            {
                PolymorphicQuestionType.RawValue.boolean =>
                    MakeBooleanVerdictCard(result),
                PolymorphicQuestionType.RawValue.choice =>
                    MakeChoiceVerdictCard(result),
                PolymorphicQuestionType.RawValue.score =>
                    MakeScoreVerdictCard(result),
                _ => new UIView(),
            };
            detailsStack.AddArrangedSubview(card);
        }

        detailsStack.Hidden = !isVerdictSectionExpanded;
        summaryChevronLabel.Text = isVerdictSectionExpanded ? "⌃" : "⌄";
        verdictSubheaderLabel.Text =
            isVerdictSectionExpanded ? "Hide Details" : "Single Forward Pass";
    }

    private VerdictSummary PrimaryVerdictSummary()
    {
        var booleanResult = Array.Find(
            viewModel.QuestionResults,
            result => result.Type.rawValue == PolymorphicQuestionType.RawValue.boolean);

        if (booleanResult.Bars != null)
        {
            var headline = booleanResult.Headline?.ToUpperInvariant() ?? "";
            var isTrue = headline.Contains("YES") || headline.Contains("TRUE");
            var trueBar = Array.Find(
                booleanResult.Bars,
                bar => bar.Label?.Contains("True", StringComparison.OrdinalIgnoreCase) == true);
            var trueProbability = trueBar.Probability > 0 ? trueBar.Probability : 0.5f;
            var winningProbability = isTrue ? trueProbability : 1.0f - trueProbability;
            var color = isTrue ? UIColor.SystemRed : UIColor.SystemGreen;
            return new VerdictSummary(
                color,
                isTrue ? "FLAGGED: POSITIVE" : "CLEARED: NEGATIVE",
                $"{winningProbability * 100.0f:F1}%");
        }

        if (viewModel.QuestionResults.Length > 0)
        {
            var first = viewModel.QuestionResults[0];
            var top = first.Bars?.OrderByDescending(bar => bar.Probability).FirstOrDefault();
            var probability = top?.Probability > 0 ? top?.Probability : first.Confidence;
            var headline = first.Headline?.Replace("_", " ") ?? "UNKNOWN";
            headline = char.ToUpper(headline[0]) + headline.Substring(1).ToLowerInvariant();
            return new VerdictSummary(
                UIColor.SystemBlue,
                headline,
                $"{probability * 100.0f:F1}%");
        }

        return new VerdictSummary(
            UIColor.SecondaryLabel,
            "UNKNOWN",
            "0.0%");
    }

    private UIView MakeBooleanVerdictCard(PolymorphicQuestionResult result)
    {
        var headline = result.Headline?.ToUpperInvariant() ?? "";
        var isTrue = headline.Contains("YES") || headline.Contains("TRUE");
        var color = isTrue ? UIColor.SystemRed : UIColor.SystemGreen;
        var trueBar = Array.Find(
            result.Bars,
            bar => bar.Label?.Contains("True", StringComparison.OrdinalIgnoreCase) == true);
        var trueProbability = trueBar.Probability > 0 ? trueBar.Probability : 0.5f;
        var winningProbability = isTrue ? trueProbability : 1.0f - trueProbability;

        var card = MakeCard(color.ColorWithAlpha(0.08f), color);
        var stack = card.Subviews[0] as UIStackView;
        stack.AddArrangedSubview(MakeVerdictPromptRow(result.Prompt, result.Subheadline, color));
        stack.AddArrangedSubview(MakeVerdictBottomRow(
            isTrue ? "FLAGGED: POSITIVE" : "CLEARED: NEGATIVE",
            $"P({(isTrue ? "True" : "False")}) = {winningProbability * 100.0f:F1}%",
            color));
        return card;
    }

    private UIView MakeChoiceVerdictCard(PolymorphicQuestionResult result)
    {
        var card = MakeCard(UIColor.SecondarySystemBackground.ColorWithAlpha(0.6f), null);
        var stack = card.Subviews[0] as UIStackView;
        stack.AddArrangedSubview(MakeVerdictPromptRow(
            result.Prompt,
            $"Confidence: {result.Confidence * 100.0f:F0}%",
            UIColor.SystemBlue));

        var headline = new UILabel
        {
            Text = result.Headline?.Replace("_", " "),
            Font = UIFont.BoldSystemFontOfSize(18),
            TextColor = UIColor.Label,
        };
        if (headline.Text.Length > 0)
            headline.Text = char.ToUpper(headline.Text[0]) + headline.Text.Substring(1).ToLowerInvariant();
        stack.AddArrangedSubview(headline);

        foreach (var bar in result.Bars.Take(3))
            stack.AddArrangedSubview(MakeProbabilityRow(
                bar.Label.Replace("_", " "),
                bar.Probability,
                UIColor.SystemBlue,
                120));
        return card;
    }

    private UIView MakeScoreVerdictCard(PolymorphicQuestionResult result)
    {
        var card = MakeCard(UIColor.SystemOrange.ColorWithAlpha(0.06f), null);
        var stack = card.Subviews[0] as UIStackView;
        stack.AddArrangedSubview(MakeVerdictPromptRow(
            result.Prompt,
            result.Subheadline,
            UIColor.SecondaryLabel));

        stack.AddArrangedSubview(new UILabel
        {
            Text = result.Headline,
            Font = UIFont.BoldSystemFontOfSize(16),
            TextColor = UIColor.Label,
        });

        foreach (var bar in result.Bars.Take(5))
            stack.AddArrangedSubview(MakeProbabilityRow(
                bar.Label,
                bar.Probability,
                UIColor.SystemOrange,
                80));
        return card;
    }

    private UIView MakeCard(UIColor background, UIColor borderColor)
    {
        var container = new UIView
        {
            BackgroundColor = background,
        };
        container.Layer.CornerRadius = 10;
        container.Layer.BorderWidth = borderColor == null ? 0 : 1;
        if (borderColor != null)
            container.Layer.BorderColor =
                borderColor.ColorWithAlpha(0.3f).CGColor;

        var stack = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Vertical,
            Spacing = 8,
            TranslatesAutoresizingMaskIntoConstraints = false,
        };
        container.AddSubview(stack);
        NSLayoutConstraint.ActivateConstraints(
        [
            stack.TopAnchor.ConstraintEqualTo(container.TopAnchor, 12),
            stack.LeadingAnchor.ConstraintEqualTo(container.LeadingAnchor, 12),
            stack.TrailingAnchor.ConstraintEqualTo(container.TrailingAnchor, -12),
            stack.BottomAnchor.ConstraintEqualTo(container.BottomAnchor, -12),
        ]);
        return container;
    }

    private UIStackView MakeVerdictPromptRow(
        string prompt,
        string subheadline,
        UIColor subheadlineColor)
    {
        var row = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Spacing = 6,
            Alignment = UIStackViewAlignment.Center,
        };
        row.AddArrangedSubview(new UILabel
        {
            Text = prompt,
            Font = UIFont.SystemFontOfSize(12, UIFontWeight.Medium),
            TextColor = UIColor.SecondaryLabel,
        });
        var spacer = new UIView();
        spacer.SetContentHuggingPriority(1, UILayoutConstraintAxis.Horizontal);
        row.AddArrangedSubview(spacer);
        row.AddArrangedSubview(new UILabel
        {
            Text = subheadline,
            Font = UIFont.BoldSystemFontOfSize(11),
            TextColor = subheadlineColor,
        });
        return row;
    }

    private UIStackView MakeVerdictBottomRow(
        string flag,
        string probability,
        UIColor color)
    {
        var row = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Alignment = UIStackViewAlignment.Center,
        };
        row.AddArrangedSubview(new UILabel
        {
            Text = flag,
            Font = UIFont.BoldSystemFontOfSize(16),
            TextColor = color,
        });
        var spacer = new UIView();
        spacer.SetContentHuggingPriority(1, UILayoutConstraintAxis.Horizontal);
        row.AddArrangedSubview(spacer);
        row.AddArrangedSubview(new UILabel
        {
            Text = probability,
            Font = UIFont.BoldSystemFontOfSize(12),
            TextColor = color,
            TextAlignment = UITextAlignment.Center,
            BackgroundColor = color.ColorWithAlpha(0.15f),
        });
        return row;
    }

    private UIStackView MakeProbabilityRow(
        string label,
        float probability,
        UIColor color,
        nfloat labelWidth)
    {
        var row = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Spacing = 6,
            Alignment = UIStackViewAlignment.Center,
        };
        var labelView = new UILabel
        {
            Text = label,
            Font = UIFont.SystemFontOfSize(11),
            TextColor = UIColor.SecondaryLabel,
            TranslatesAutoresizingMaskIntoConstraints = false,
        };
        labelView.WidthAnchor.ConstraintEqualTo(labelWidth).Active = true;

        var progress = new UIProgressView(UIProgressViewStyle.Default)
        {
            Progress = Math.Clamp(probability, 0, 1),
            ProgressTintColor = color,
        };
        var percentage = new UILabel
        {
            Text = $"{probability * 100.0f:F1}%",
            Font = UIFont.SystemFontOfSize(11),
            TextAlignment = UITextAlignment.Right,
            TranslatesAutoresizingMaskIntoConstraints = false,
        };
        percentage.WidthAnchor.ConstraintEqualTo(45).Active = true;

        row.AddArrangedSubview(labelView);
        row.AddArrangedSubview(progress);
        row.AddArrangedSubview(percentage);
        return row;
    }

    private readonly record struct VerdictSummary(
        UIColor Color,
        string Flag,
        string Percentage);
}

public sealed class DecisionSettingsViewController : UITableViewController
{
    private readonly DecisionViewModel viewModel;

    public DecisionSettingsViewController(DecisionViewModel viewModel)
        : base(UITableViewStyle.InsetGrouped)
    {
        this.viewModel = viewModel;
    }

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        Title = "Engine Settings";
        TableView.Source = new DecisionSettingsSource(viewModel);
        NavigationItem.RightBarButtonItem = new UIBarButtonItem(
            UIBarButtonSystemItem.Done,
            (_, _) => DismissViewController(true, null));

        viewModel.OnSettingsChanged = () =>
            BeginInvokeOnMainThread(() =>
            {
                TableView.ReloadData();
            });
    }
}

internal sealed class DecisionSettingsSource : UITableViewSource
{
    private readonly DecisionViewModel viewModel;

    public DecisionSettingsSource(DecisionViewModel viewModel)
    {
        this.viewModel = viewModel;
    }

    public override nint NumberOfSections(UITableView tableView) => 4;

    public override nint RowsInSection(UITableView tableview, nint section) =>
        section switch
        {
            0 => 4,
            1 => 3,
            2 => 2,
            3 => viewModel.RawJsonResult != null ? 2 : 1,
            _ => 0,
        };

    public override string TitleForHeader(UITableView tableView, nint section) =>
        section switch
        {
            0 => "Model & Acceleration",
            1 => "Benchmark Timings",
            2 => "All Presets",
            3 => "Advanced: Raw JSON Schema",
            _ => null,
        };

    public override UITableViewCell GetCell(
        UITableView tableView,
        NSIndexPath indexPath)
    {
        var cell = new UITableViewCell(
            UITableViewCellStyle.Value1,
            $"DecisionSettings-{indexPath.Section}-{indexPath.Row}");
        cell.SelectionStyle = UITableViewCellSelectionStyle.None;

        if (indexPath.Section == 0)
        {
            switch (indexPath.Row)
            {
                case 0:
                    cell.TextLabel.Text = "Model Architecture";
                    cell.DetailTextLabel.Text = viewModel.selectedModel.DisplayName;
                    break;
                case 1:
                    cell.TextLabel.Text = "Hardware Delegate";
                    cell.DetailTextLabel.Text =
                        viewModel.selectedDelegate == MediaPipeTasksDecision.DecisionMakerDelegate.Gpu
                            ? "GPU (Metal)"
                            : "CPU (XNNPACK)";
                    break;
                case 2:
                    cell.TextLabel.Text = "Status";
                    cell.DetailTextLabel.Text = viewModel.ModelStatusLabel;
                    break;
                case 3:
                    cell.TextLabel.Text =
                        viewModel.IsModelLoaded ? "Reload / Prewarm / Unload" : "Load Model";
                    break;
            }
        }
        else if (indexPath.Section == 1)
        {
            var timing = indexPath.Row switch
            {
                0 => ("Model Load", viewModel.LoadLatencyMs),
                1 => ("Schema Prewarm", viewModel.PrewarmLatencyMs),
                _ => ("Query Evaluation", viewModel.EvalLatencyMs),
            };
            cell.TextLabel.Text = timing.Item1;
            cell.DetailTextLabel.Text =
                timing.Item2 > 0 ? $"{timing.Item2:F1} ms" : "—";
        }
        else if (indexPath.Section == 2)
        {
            if (indexPath.Row == 0)
            {
                cell.TextLabel.Text = "Active Preset";
                cell.DetailTextLabel.Text = viewModel.ScenarioTitle;
            }
            else
            {
                cell.TextLabel.Text = viewModel.ScenarioSubtitle;
                cell.TextLabel.Lines = 0;
            }
        }
        else
        {
            if (indexPath.Row == 0)
            {
                cell.TextLabel.Text =
                    $"Custom Prompts ({viewModel.questions.Length} Questions)";
                cell.DetailTextLabel.Text =
                    $"{viewModel.TotalOptionCount} Total Options";
            }
            else
            {
                cell.TextLabel.Text = "Raw Response JSON";
                cell.DetailTextLabel.Text =
                    viewModel.RawJsonResult != null ? "Available" : "None";
            }
        }

        return cell;
    }
}
