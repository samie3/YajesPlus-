using FluentValidation;
using HelloWhats;
using WaAutoReplyBot.Models;

namespace HelloWhats.AutoReply.Validators;

public class MessageModelValidator : AbstractValidator<MessageModel>
{
	public MessageModelValidator()
	{
		RuleFor((MessageModel x) => x.LongMessage).NotEmpty().WithMessage(Strings.MessageShouldNotbeEmpty);
	}
}
