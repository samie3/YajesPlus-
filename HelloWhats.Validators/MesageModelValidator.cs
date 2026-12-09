using System.Linq;
using FluentValidation;
using HelloWhats.Models;
using WASender.Models;

namespace HelloWhats.Validators;

public class MesageModelValidator : AbstractValidator<MesageModel>
{
	public MesageModelValidator()
	{
		RuleFor((MesageModel x) => x.longMessage).NotEmpty().When((MesageModel x) => x.buttons != null && x.buttons.Count() > 0).WithMessage(Strings.MessageShouldNotbeEmpty);
	}
}
