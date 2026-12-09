using FluentValidation;
using HelloWhats.Models;
using WASender.Models;

namespace HelloWhats.Validators;

public class GroupModelValidator : AbstractValidator<GroupModel>
{
	public GroupModelValidator()
	{
		RuleFor((GroupModel x) => x.Name).NotEmpty().WithMessage(Strings.ContactNumberShouldNotbeEmpty);
	}
}
