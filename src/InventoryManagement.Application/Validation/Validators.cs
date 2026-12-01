using FluentValidation;
using InventoryManagement.Application.Services;

namespace InventoryManagement.Application.Validation;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UsernameOrEmail).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(256);
    }
}

public class SetupRequestValidator : AbstractValidator<SetupRequest>
{
    public SetupRequestValidator()
    {
        RuleFor(x => x.SetupToken).NotEmpty();
        RuleFor(x => x.Username).NotEmpty().MinimumLength(3).MaximumLength(64).Matches("^[A-Za-z0-9._@-]+$").WithMessage("Username may contain letters, digits, '.', '_', '-' and '@'.");
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.ConfirmPassword).Equal(x => x.Password).WithMessage("Passwords do not match.");
        RuleFor(x => x.ApplicationUrl).Must(u => string.IsNullOrWhiteSpace(u) || Uri.TryCreate(u, UriKind.Absolute, out _)).WithMessage("Enter a valid URL.");
    }
}

public class CreateOrganisationValidator : AbstractValidator<CreateOrganisationRequest>
{
    public CreateOrganisationValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Admin.Email).NotEmpty().EmailAddress().OverridePropertyName("admin.email");
        RuleFor(x => x.Admin.Username).NotEmpty().MinimumLength(3).Matches("^[A-Za-z0-9._@-]+$").OverridePropertyName("admin.username");
        RuleFor(x => x.Admin.FullName).NotEmpty().OverridePropertyName("admin.fullName");
        RuleFor(x => x.Website).Must(u => string.IsNullOrWhiteSpace(u) || Uri.TryCreate(u, UriKind.Absolute, out _)).WithMessage("Enter a valid website URL.");
    }
}

public class TaskInputValidator : AbstractValidator<TaskService.TaskInput>
{
    public TaskInputValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300);
        RuleFor(x => x.AssigneeIds).NotEmpty().WithMessage("Assign the task to at least one person.");
    }
}

public class PaymentInputValidator : AbstractValidator<PaymentService.PaymentInput>
{
    public PaymentInputValidator()
    {
        RuleFor(x => x.PartyId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Mode).NotEmpty();
    }
}

public class DocumentInputValidator : AbstractValidator<DocumentInput>
{
    public DocumentInputValidator()
    {
        RuleFor(x => x.Items).NotEmpty().WithMessage("Add at least one item.");
        RuleForEach(x => x.Items).ChildRules(l =>
        {
            l.RuleFor(i => i.ProductId).NotEmpty().WithMessage("Select a product.");
            l.RuleFor(i => i.Quantity).GreaterThanOrEqualTo(0);
            l.RuleFor(i => i.DiscountPercent).InclusiveBetween(0, 100);
        });
    }
}
