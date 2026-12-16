using FluentValidation;
using YajesPlus.Models;
using WASender.Models;

namespace YajesPlus.Validators;

public class GroupModelValidator : AbstractValidator<GroupModel>
{
	public GroupModelValidator()
	{
		RuleFor((GroupModel x) => x.Name).NotEmpty().WithMessage(Strings.ContactNumberShouldNotbeEmpty);
	}
}
