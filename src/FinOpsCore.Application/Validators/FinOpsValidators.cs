using FinOpsCore.Application.DTOs;
using FinOpsCore.Domain.Enums;
using FluentValidation;

namespace FinOpsCore.Application.Validators;

public sealed class BillingImportRequestValidator : AbstractValidator<BillingImportRequest>
{
    public BillingImportRequestValidator()
    {
        RuleFor(x => x.IdempotencyKey)
            .NotEmpty().WithMessage("IdempotencyKey is required.")
            .MaximumLength(128);

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.FocusCsvContent) || (x.Records is { Count: > 0 }))
            .WithMessage("Provide either FocusCsvContent or at least one FOCUS billing record.");

        When(x => x.Records is { Count: > 0 }, () =>
        {
            RuleForEach(x => x.Records!).SetValidator(new FocusBillingRecordInputValidator());
        });
    }
}

public sealed class FocusBillingRecordInputValidator : AbstractValidator<FocusBillingRecordInput>
{
    public FocusBillingRecordInputValidator()
    {
        RuleFor(x => x.Provider)
            .Must(p => CloudProviderExtensions.TryParseCanonical(p, out _))
            .WithMessage("Provider must be AWS, Azure, or GCP.");

        RuleFor(x => x.CostCenterCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.ServiceName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ResourceId).NotEmpty().MaximumLength(256);
        RuleFor(x => x.BilledCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EffectiveCost).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateBudgetRequestValidator : AbstractValidator<CreateBudgetRequest>
{
    public CreateBudgetRequestValidator()
    {
        RuleFor(x => x.CostCenterCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.PeriodYear).InclusiveBetween(2020, 2100);
        RuleFor(x => x.PeriodMonth).InclusiveBetween(1, 12);
        RuleFor(x => x.MonthlyLimitUsd).GreaterThan(0);
        RuleFor(x => x.WarningThresholdPct).InclusiveBetween(1, 100);
        RuleFor(x => x.BreachThresholdPct).GreaterThanOrEqualTo(x => x.WarningThresholdPct);
    }
}

public sealed class ApplyRecommendationRequestValidator : AbstractValidator<ApplyRecommendationRequest>
{
    public ApplyRecommendationRequestValidator()
    {
        RuleFor(x => x.AppliedBy).NotEmpty().MaximumLength(120);
    }
}
