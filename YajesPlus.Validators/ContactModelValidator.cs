using FluentValidation;
using YajesPlus.Models;
using WASender.Models;

namespace YajesPlus.Validators;

public class ContactModelValidator : AbstractValidator<ContactModel>
{
	public ContactModelValidator()
	{
		RuleFor((ContactModel x) => x.number).NotEmpty().WithMessage(Strings.ContactNumberShouldNotbeEmpty);
	}
}
