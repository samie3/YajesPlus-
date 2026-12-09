namespace HelloWhats;

public static class XPathStore
{
	public static string GMap_Result = "//div[contains(@class,'tIxNaf')]";

	public static string GMap_PopUpOP = "div[jsname = 'qUvFee']";

	public static string GMap_Heading = "//h2[contains(@data-attrid,'title')]";

	public static string GMap_Header = "//div[contains(@class,'kp-header')]";

	public static string GMap_MobileNumber = "//a[contains(@data-dtype,'d3ph')]";

	public static string GMap_MobileNumberSecond = "//*[@id=\"QA0Szd\"]/div/div/div[1]/div[3]/div/div[1]/div/div/div[2]/div[7]/div[4]/button/div[1]/div[2]/div[1]";

	public static string GMap_Address = "//span[@class='LrzXr'] | //div[contains(@class,'gqkR3b')]";

	public static string GMap_WebSite = "//a[@class='dHS6jb']";

	public static string GMap_PlusCode = "//*[@data-item-id='oloc' and (self::div or self::button)] | //span[contains(@class,'plus-code')]/../.. | //img[contains(@src,'plus_code')]/ancestor::*[contains(@class,'button')][1]";

	public static string GMap_Rating = "//span[contains(@class,'Aq14fc')] | //span[contains(@class,'yi40Hd')]";

	public static string GMap_RatingSecond = "//div[@class='kp-header']//span[contains(@class,'yi40Hd')]";

	public static string GMap_ReviewCount = "//span[@class='z5jxId']";

	public static string GMap_ReviewCountSecond = "//div[@class='kp-header']//span[contains(@class,'RDApEe')]";

	public static string GMap_Catagory = "//button[@jsaction='pane.rating.category'] | //span[contains(@class,'YhemCb')]";

	public static string GMap_ClosingHours = "//table[contains(@class,'WgFkxc')]";

	public static string GMap_Photos = "//div[class(@class,'vwrQge')]";

	public static string GMap_NextButton = "//a[@id='pnnext']";
}
