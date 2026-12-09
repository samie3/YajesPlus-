using FluentValidation;
using HelloWhats.Models;
using WASender.Models;

namespace HelloWhats.Validators;

public class SingleSettingModelValidator : AbstractValidator<SingleSettingModel>
{
	public SingleSettingModelValidator()
	{
		RuleFor((SingleSettingModel x) => x.delayAfterMessages).NotEmpty().WithMessage(Strings.delayAfterMessagesShouldNotbeEmpty);
		RuleFor((SingleSettingModel x) => x.delayAfterMessagesFrom).NotEmpty().WithMessage(Strings.delayAfterMessagesFromShouldNotbeEmpty);
		RuleFor((SingleSettingModel x) => x.delayAfterMessagesTo).NotEmpty().WithMessage(Strings.delayAfterMessagesTOShouldNotbeEmpty);
		RuleFor((SingleSettingModel x) => x.delayAfterEveryMessageFrom).NotEmpty().WithMessage(Strings.delayAfterEveryMessageFromShouldNotbeEmpty);
		RuleFor((SingleSettingModel x) => x.delayAfterEveryMessageTo).NotEmpty().WithMessage(Strings.delayAfterEveryMessageToShouldNotbeEmpty);
		RuleFor((SingleSettingModel x) => x.delayAfterMessages).GreaterThanOrEqualTo(0).WithMessage(Strings.delayAfterMessages_ShouldGraterthenoero);
		RuleFor((SingleSettingModel x) => x.delayAfterMessagesFrom).GreaterThanOrEqualTo(0).WithMessage(Strings.delayAfterMessagesFrom_ShouldGraterthenoero);
		RuleFor((SingleSettingModel x) => x.delayAfterMessagesTo).GreaterThanOrEqualTo(0).WithMessage(Strings.delayAfterMessagesTo_ShouldGraterthenoero);
		RuleFor((SingleSettingModel x) => x.delayAfterEveryMessageFrom).GreaterThanOrEqualTo(0).WithMessage(Strings.delayAfterEveryMessageFrom_ShouldGraterthenoero);
		RuleFor((SingleSettingModel x) => x.delayAfterEveryMessageTo).GreaterThanOrEqualTo(0).WithMessage(Strings.delayAfterEveryMessageTo_ShouldGraterthenoero);
		RuleFor((SingleSettingModel x) => x.delayAfterEveryMessageFrom).LessThanOrEqualTo((SingleSettingModel x) => x.delayAfterEveryMessageTo).WithMessage(Strings.thetoamountismustbegraterthenstartingamount);
		RuleFor((SingleSettingModel x) => x.delayAfterMessagesFrom).LessThanOrEqualTo((SingleSettingModel x) => x.delayAfterMessagesTo).WithMessage(Strings.thetoamountismustbegraterthenstartingamount);
	}
}
