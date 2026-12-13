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
    private readonly UIImageView summaryIconView = new();
    private readonly UILabel summaryFlagLabel = new();
    private readonly UILabel summaryPercentageLabel = new();
    private readonly UIImageView summaryChevronView = new();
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

        viewModel.SettingsChanged += () =>
            BeginInvokeOnMainThread(UpdateUi);
        UpdateUi();
    }

    private void SetupNavigationBar()
    {
        Title = "Decision Maker";
        NavigationController?.NavigationBar.PrefersLargeTitles = false;

        var settingsItem = new UIBarButtonItem(
            UIImage.GetSystemImage("gearshape"),
            UIBarButtonItemStyle.Plain,
            (sender, args) =>
            {
                var settings = new DecisionSettingsViewController(viewModel);
                PresentViewController(
                    new UINavigationController(settings),
                    animated: true,
                    completionHandler: null);
            });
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

        var offlineStack = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Spacing = 3,
        };
        var airplaneIcon = new UIImageView
        {
            Image = UIImage.GetSystemImage("airplane"),
            TintColor = UIColor.SecondaryLabel,
            ContentMode = UIViewContentMode.ScaleAspectFit,
        };
        offlineStack.AddArrangedSubview(airplaneIcon);
        offlineStack.AddArrangedSubview(offlineLabel);

        row.AddArrangedSubview(latencyLabel);
        row.AddArrangedSubview(dot);
        row.AddArrangedSubview(delegateLabel);
        row.AddArrangedSubview(spacer);
        row.AddArrangedSubview(offlineStack);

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

        section.AddArrangedSubview(MakeHeader("SELECT SCENARIO"));

        scenarioButtonsStack.Axis = UILayoutConstraintAxis.Horizontal;
        scenarioButtonsStack.Spacing = 8;
        scenarioButtonsStack.Distribution = UIStackViewDistribution.FillEqually;

        for (var index = 0; index < heroScenarios.Length; index++)
        {
            var scenario = heroScenarios[index];
            var symbolName = scenario.Id switch
            {
                "phishing" => "shield.lefthalf.filled.badge.checkmark",
                "ticket_triage" => "wrench.and.screwdriver.fill",
                "llm_guardrails" => "lock.shield.fill",
                _ => "square.grid.2x2.fill",
            };
            var configuration = UIButtonConfiguration.GrayButtonConfiguration;
            configuration.Image = UIImage.GetSystemImage(symbolName);
            configuration.ImagePlacement = NSDirectionalRectEdge.Top;
            configuration.ImagePadding = 4;
            configuration.AttributedTitle = new NSAttributedString(
                scenario.Title,
                attributes: new UIStringAttributes
                {
                    Font = UIFont.BoldSystemFontOfSize(11),
                });
            configuration.CornerStyle = UIButtonConfigurationCornerStyle.Medium;
            var button = new UIButton(UIButtonType.System)
            {
                Configuration = configuration,
            };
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

        var decideConfiguration = UIButtonConfiguration.FilledButtonConfiguration;
        decideConfiguration.Image = UIImage.GetSystemImage("arrow.forward.circle.fill");
        decideConfiguration.ImagePlacement = NSDirectionalRectEdge.Top;
        decideConfiguration.ImagePadding = 2;
        decideConfiguration.AttributedTitle = new NSAttributedString(
            "Decide",
            attributes: new UIStringAttributes
            {
                Font = UIFont.BoldSystemFontOfSize(11),
            });
        decideConfiguration.CornerStyle = UIButtonConfigurationCornerStyle.Medium;
        decideButton.Configuration = decideConfiguration;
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
            summaryChevronView.Image = UIImage.GetSystemImage(
                isVerdictSectionExpanded ? "chevron.up" : "chevron.down");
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
            UserInteractionEnabled = false,
        };
        summaryStack.LayoutMargins = new UIEdgeInsets(12, 14, 12, 14);

        summaryIconView.ContentMode = UIViewContentMode.ScaleAspectFit;
        summaryIconView.SetContentHuggingPriority(
            1000f,
            UILayoutConstraintAxis.Horizontal);

        summaryFlagLabel.Font = UIFont.BoldSystemFontOfSize(16);
        summaryPercentageLabel.Font = UIFont.BoldSystemFontOfSize(18);
        summaryPercentageLabel.TextAlignment = UITextAlignment.Right;
        summaryChevronView.Image = UIImage.GetSystemImage("chevron.down");
        summaryChevronView.ContentMode = UIViewContentMode.ScaleAspectFit;
        summaryChevronView.SetContentHuggingPriority(
            1000f,
            UILayoutConstraintAxis.Horizontal);

        var summarySpacer = new UIView();
        summarySpacer.SetContentHuggingPriority(1, UILayoutConstraintAxis.Horizontal);
        summaryStack.AddArrangedSubview(summaryIconView);
        summaryStack.AddArrangedSubview(summaryFlagLabel);
        summaryStack.AddArrangedSubview(summarySpacer);
        summaryStack.AddArrangedSubview(summaryPercentageLabel);
        summaryStack.AddArrangedSubview(summaryChevronView);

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
            var configuration = button.Configuration;
            configuration.BaseBackgroundColor = selected
                ? UIColor.Label.ColorWithAlpha(0.18f)
                : UIColor.Label.ColorWithAlpha(0.05f);
            button.Configuration = configuration;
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
        var decideConfiguration = decideButton.Configuration;
        if (viewModel.ShowSlowInferenceIndicator)
        {
            activityIndicator.StartAnimating();
            decideConfiguration.Image = null;
        }
        else
        {
            activityIndicator.StopAnimating();
            decideConfiguration.Image = UIImage.GetSystemImage("arrow.forward.circle.fill");
        }
        decideButton.Configuration = decideConfiguration;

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
            var configuration = UIButtonConfiguration.PlainButtonConfiguration;
            configuration.Image = UIImage.GetSystemImage(QueryIcon(query));
            configuration.ImagePadding = 8;
            configuration.ImagePlacement = NSDirectionalRectEdge.Leading;
            configuration.AttributedTitle = new NSAttributedString(
                query,
                attributes: new UIStringAttributes
                {
                    Font = UIFont.SystemFontOfSize(12),
                    ForegroundColor = isCurrent
                        ? UIColor.Label
                        : UIColor.SecondaryLabel,
                });
            configuration.ContentInsets = new NSDirectionalEdgeInsets(
                top: 8,
                leading: 10,
                bottom: 8,
                trailing: 10);
            var button = new UIButton(UIButtonType.System)
            {
                Configuration = configuration,
                Enabled = !viewModel.IsEvaluating,
                HorizontalAlignment = UIControlContentHorizontalAlignment.Left,
            };
            button.BackgroundColor = isCurrent
                ? UIColor.Label.ColorWithAlpha(0.10f)
                : UIColor.Label.ColorWithAlpha(0.04f);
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

    private string QueryIcon(string query)
    {
        var lower = query.ToLowerInvariant();
        if (lower.Contains("password") || lower.Contains("auth") || lower.Contains("login"))
            return "key.fill";
        if (lower.Contains("gift card") || lower.Contains("charge") ||
            lower.Contains("invoice") || lower.Contains("paid"))
            return "creditcard.fill";
        if (lower.Contains("delivery") || lower.Contains("package") ||
            lower.Contains("usps"))
            return "shippingbox.fill";
        if (lower.Contains("database") || lower.Contains("segfault") ||
            lower.Contains("crash") || lower.Contains("error"))
            return "exclamationmark.octagon.fill";
        if (lower.Contains("ignore") || lower.Contains("malware") ||
            lower.Contains("keylogger"))
            return "nosign";
        if (lower.Contains("lunch") || lower.Contains("cafe") ||
            lower.Contains("meet"))
            return "cup.and.saucer.fill";
        if (lower.Contains("python") || lower.Contains("sql") ||
            lower.Contains("doc") || lower.Contains("slides"))
            return "checkmark.circle.fill";
        return "text.bubble";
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
        summaryIconView.Image = UIImage.GetSystemImage(summary.Icon);
        summaryIconView.TintColor = summary.Color;
        summaryFlagLabel.Text = summary.Flag;
        summaryFlagLabel.TextColor = summary.Color;
        summaryPercentageLabel.Text = summary.Percentage;
        summaryPercentageLabel.TextColor = summary.Color;
        summaryChevronView.Image = UIImage.GetSystemImage(
            isVerdictSectionExpanded ? "chevron.up" : "chevron.down");
        summaryChevronView.TintColor = summary.Color;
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
                $"{winningProbability * 100.0f:F1}%",
                isTrue ? "exclamationmark.triangle.fill" : "checkmark.shield.fill");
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
                $"{probability * 100.0f:F1}%",
                "tag.fill");
        }

        return new VerdictSummary(
            UIColor.SecondaryLabel,
            "UNKNOWN",
            "0.0%",
            "questionmark.circle");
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
        stack.AddArrangedSubview(MakeVerdictPromptRow(
            result.Prompt,
            result.Subheadline,
            color,
            isTrue ? "exclamationmark.triangle.fill" : "checkmark.shield.fill"));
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
            UIColor.SystemBlue,
            "tag.fill"));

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
            UIColor.SecondaryLabel,
            "gauge.with.dots.needle.bottom.50percent"));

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
        UIColor subheadlineColor,
        string symbolName)
    {
        var row = new UIStackView
        {
            Axis = UILayoutConstraintAxis.Horizontal,
            Spacing = 6,
            Alignment = UIStackViewAlignment.Center,
        };
        var icon = new UIImageView
        {
            Image = UIImage.GetSystemImage(symbolName),
            TintColor = subheadlineColor,
            ContentMode = UIViewContentMode.ScaleAspectFit,
        };
        icon.SetContentHuggingPriority(
            1000f,
            UILayoutConstraintAxis.Horizontal);
        row.AddArrangedSubview(icon);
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
        string Percentage,
        string Icon);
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

        viewModel.SettingsChanged += HandleSettingsChanged;
    }

    public override void ViewDidDisappear(bool animated)
    {
        base.ViewDidDisappear(animated);
        viewModel.SettingsChanged -= HandleSettingsChanged;
    }

    private void HandleSettingsChanged()
    {
        BeginInvokeOnMainThread(() => TableView.ReloadData());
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
                    var modelActions = Enum.GetValues<SupportedDecisionModel.RawValue>()
                        .Select(rawValue =>
                        {
                            var model = new SupportedDecisionModel(rawValue);
                            var action = UIAction.Create(
                                title: model.DisplayName,
                                image: null,
                                identifier: null,
                                handler: _ => viewModel.SelectAndLoadModel(model));
                            if (model.Id == viewModel.selectedModel.Id)
                                action.State = UIMenuElementState.On;
                            return action;
                        })
                        .ToArray();
                    var modelButton = new UIButton(UIButtonType.System)
                    {
                        Menu = UIMenu.Create(children: modelActions),
                        ShowsMenuAsPrimaryAction = true,
                        ChangesSelectionAsPrimaryAction = true,
                        Enabled = !viewModel.IsEvaluating,
                    };
                    modelButton.SetTitle(
                        viewModel.selectedModel.DisplayName,
                        UIControlState.Normal);
                    modelButton.SizeToFit();
                    cell.AccessoryView = modelButton;
                    break;
                case 1:
                    cell.TextLabel.Text = "Hardware Delegate";
                    var delegateControl = new UISegmentedControl(
                        ["GPU (Metal)", "CPU (XNNPACK)"])
                    {
                        SelectedSegment =
                            viewModel.selectedDelegate == MediaPipeTasksDecision.DecisionMakerDelegate.Gpu
                                ? 0
                                : 1,
                        Enabled = !viewModel.IsEvaluating,
                    };
                    delegateControl.ValueChanged += (_, _) =>
                    {
                        var selectedDelegate = delegateControl.SelectedSegment == 0
                            ? MediaPipeTasksDecision.DecisionMakerDelegate.Gpu
                            : MediaPipeTasksDecision.DecisionMakerDelegate.Cpu;
                        viewModel.SelectAndLoadDelegate(selectedDelegate);
                    };
                    cell.AccessoryView = delegateControl;
                    break;
                case 2:
                    cell.TextLabel.Text = "Status";
                    cell.DetailTextLabel.Text = viewModel.ModelStatusLabel;
                    cell.DetailTextLabel.Font = UIFont.SystemFontOfSize(12);
                    break;
                case 3:
                    var actionsStack = new UIStackView
                    {
                        Axis = UILayoutConstraintAxis.Horizontal,
                        Distribution = UIStackViewDistribution.EqualSpacing,
                        TranslatesAutoresizingMaskIntoConstraints = false,
                    };
                    var reloadButton = new UIButton(UIButtonType.System);
                    reloadButton.SetTitle(
                        viewModel.IsModelLoaded ? "Reload" : "Load Model",
                        UIControlState.Normal);
                    reloadButton.Enabled = !viewModel.IsEvaluating;
                    reloadButton.TouchUpInside += (_, _) => viewModel.LoadModel(null);

                    var prewarmButton = new UIButton(UIButtonType.System);
                    prewarmButton.SetTitle("Prewarm Schema", UIControlState.Normal);
                    prewarmButton.Enabled = viewModel.IsModelLoaded && !viewModel.IsEvaluating;
                    prewarmButton.TouchUpInside += (_, _) => viewModel.PrewarmSchema();

                    var unloadButton = new UIButton(UIButtonType.System);
                    unloadButton.SetTitle("Unload", UIControlState.Normal);
                    unloadButton.SetTitleColor(UIColor.SystemRed, UIControlState.Normal);
                    unloadButton.Enabled = viewModel.IsModelLoaded && !viewModel.IsEvaluating;
                    unloadButton.TouchUpInside += (_, _) => viewModel.UnloadModel();

                    actionsStack.AddArrangedSubview(reloadButton);
                    actionsStack.AddArrangedSubview(prewarmButton);
                    actionsStack.AddArrangedSubview(unloadButton);
                    cell.ContentView.AddSubview(actionsStack);
                    NSLayoutConstraint.ActivateConstraints(
                    [
                        actionsStack.TopAnchor.ConstraintEqualTo(cell.ContentView.TopAnchor, 8),
                        actionsStack.LeadingAnchor.ConstraintEqualTo(cell.ContentView.LeadingAnchor, 16),
                        actionsStack.TrailingAnchor.ConstraintEqualTo(cell.ContentView.TrailingAnchor, -16),
                        actionsStack.BottomAnchor.ConstraintEqualTo(cell.ContentView.BottomAnchor, -8),
                    ]);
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
                var presetActions = DecisionViewModel.DefaultPresets
                    .Select(preset =>
                    {
                        var action = UIAction.Create(
                            title: preset.title,
                            image: null,
                            identifier: null,
                            handler: _ => viewModel.SelectPreset(preset.id));
                        if (viewModel.SelectedPresetId == preset.id)
                            action.State = UIMenuElementState.On;
                        return action;
                    })
                    .ToArray();
                var presetButton = new UIButton(UIButtonType.System)
                {
                    Menu = UIMenu.Create(children: presetActions),
                    ShowsMenuAsPrimaryAction = true,
                    ChangesSelectionAsPrimaryAction = true,
                    Enabled = !viewModel.IsEvaluating,
                };
                presetButton.SetTitle(viewModel.ScenarioTitle, UIControlState.Normal);
                presetButton.SizeToFit();
                cell.AccessoryView = presetButton;
            }
            else
            {
                cell.TextLabel.Text = viewModel.ScenarioSubtitle;
                cell.TextLabel.Lines = 0;
                cell.TextLabel.TextColor = UIColor.SecondaryLabel;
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
