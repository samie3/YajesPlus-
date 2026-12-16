using System.Linq;
using FluentValidation;
using YajesPlus.Models;
using WASender.Models;

namespace YajesPlus.Validators;

public class WASenderGroupTransModelValidator : AbstractValidator<WASenderGroupTransModel>
{
	public WASenderGroupTransModelValidator(bool IsGrouJoiner = false)
	{
		RuleFor((WASenderGroupTransModel x) => x.groupList).NotNull().WithMessage(Strings.PleaseEnterAmessage);
		RuleFor((WASenderGroupTransModel x) => x.groupList.Count).GreaterThan(0).WithMessage(Strings.PleaseaddatleastoneGroupinlist);
		if (IsGrouJoiner)
		{
			return;
		}
		RuleFor((WASenderGroupTransModel x) => x.messages.Where((MesageModel a) => a != null).Count()).GreaterThan(0).WithMessage(Strings.PleaseEnterAmessage);
	}
}
