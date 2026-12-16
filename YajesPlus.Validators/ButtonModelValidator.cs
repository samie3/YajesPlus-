using FluentValidation;
using YajesPlus.Models;
using WASender.Models;
using WASender.enums;

namespace YajesPlus.Validators;

public class ButtonModelValidator : AbstractValidator<ButtonsModel>
{
	public ButtonModelValidator()
	{
		RuleFor((ButtonsModel x) => x.phoneNumber).NotEmpty().When((ButtonsModel x) => x.buttonTypeEnum == ButtonTypeEnum.PHONE_NUMBER);
		RuleFor((ButtonsModel x) => x.url).NotEmpty().When((ButtonsModel x) => x.buttonTypeEnum == ButtonTypeEnum.URL);
		RuleFor((ButtonsModel x) => x.text).NotEmpty();
		RuleFor((ButtonsModel x) => x.buttonTypeEnum.ToString()).NotEmpty();
	}
}
