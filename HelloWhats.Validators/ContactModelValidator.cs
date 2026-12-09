using FluentValidation;
using HelloWhats.Models;
using WASender.Models;

namespace HelloWhats.Validators;

public class ContactModelValidator : AbstractValidator<ContactModel>
{
	public ContactModelValidator()
	{
		RuleFor((ContactModel x) => x.number).NotEmpty().WithMessage(Strings.ContactNumberShouldNotbeEmpty);
	}
}
