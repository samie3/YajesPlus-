using System.Linq;
using FluentValidation;
using HelloWhats.Models;
using WASender.Models;

namespace HelloWhats.Validators;

public class WASenderSingleTransModelValidator : AbstractValidator<WASenderSingleTransModel>
{
	public WASenderSingleTransModelValidator()
	{
		RuleFor((WASenderSingleTransModel x) => x.contactList.Count).GreaterThan(0).WithMessage(Strings.PleaseaddatleastoneContactinlist);
		RuleFor((WASenderSingleTransModel x) => x.messages.Where((MesageModel a) => a != null).Count()).GreaterThan(0).WithMessage(Strings.PleaseEnterAmessage);
	}
}
