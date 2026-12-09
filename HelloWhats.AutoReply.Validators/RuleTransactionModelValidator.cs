using FluentValidation;
using HelloWhats;
using WaAutoReplyBot.Models;

namespace HelloWhats.AutoReply.Validators;

public class RuleTransactionModelValidator : AbstractValidator<RuleTransactionModel>
{
	public RuleTransactionModelValidator()
	{
		RuleFor((RuleTransactionModel x) => x.userInput).NotEmpty().When((RuleTransactionModel x) => !x.IsFallBack).WithMessage(Strings.UsermessageMustEmptyincaseoffallback);
		RuleFor((RuleTransactionModel x) => x.messages.Count).GreaterThan(0).WithMessage(Strings.PleaseAddatleastoneMessage);
	}
}
