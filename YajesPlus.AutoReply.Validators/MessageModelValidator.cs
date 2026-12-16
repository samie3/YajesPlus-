using FluentValidation;
using YajesPlus;
using WaAutoReplyBot.Models;

namespace YajesPlus.AutoReply.Validators;

public class MessageModelValidator : AbstractValidator<MessageModel>
{
	public MessageModelValidator()
	{
		RuleFor((MessageModel x) => x.LongMessage).NotEmpty().WithMessage(Strings.MessageShouldNotbeEmpty);
	}
}
