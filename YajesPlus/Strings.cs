using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Newtonsoft.Json;
using YajesPlus.Model;
using YajesPlus.Models;
using WASender.Models;
using YajesPlus.Properties;
using WASender;

namespace YajesPlus;

public class Strings
{
	private static string languageJson = "";

	public static string AppName = Config.AppName;

	public static readonly Icon AppIcon = LoadAppIcon();

	/// <summary>The product name in the interface language: window titles, dialogs and the taskbar.</summary>
	public static string AppTitle => IsRTL() ? "ياجس بلس" : "Yajes Plus";

	private static Icon LoadAppIcon()
	{
		try
		{
			using Stream stream = typeof(Strings).Assembly.GetManifestResourceStream("YajesPlus.app.ico");
			if (stream != null)
			{
				return new Icon(stream);
			}
		}
		catch (Exception)
		{
		}
		try
		{
			string path = Path.Combine(Application.StartupPath, "app.ico");
			if (File.Exists(path))
			{
				return new Icon(path);
			}
		}
		catch (Exception)
		{
		}
		try
		{
			return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
		}
		catch (Exception)
		{
		}
		return Resources.LogoWA;
	}

	public static string selectedLanguage = getLanguage(LanguagesEnum.Arabic); // 1.0.21: Arabic first (a saved choice wins)

	public static bool EnableButtons = false;

	public static string Number = GetValue("Number");

	public static string DownloadSample = GetValue("DownloadSample");

	public static string UploadSampleExcel = GetValue("UploadSampleExcel");

	public static string ContectSender = GetValue("ContectSender");

	public static string GroupSender = GetValue("GroupSender");

	public static string Tools = GetValue("Tools");

	public static string Filedownloadedsuccessfully = GetValue("Filedownloadedsuccessfully");

	public static string SelectExcel = GetValue("SelectExcel");

	public static string PleaseselectExcelfilesformatonly = GetValue("PleaseselectExcelfilesformatonly");

	public static string AddNew = GetValue("AddNew");

	public static string KeyMarkers = GetValue("KeyMarkers");

	public static string AddKeyMarker = GetValue("AddKeyMarker");

	public static string SaveNClose = GetValue("SaveNClose");

	public static string KeyMarkerFormatinIncorrect = GetValue("KeyMarkerFormatinIncorrect");

	public static string OK = GetValue("OK");

	public static string SelectedKeyMarkeralreadyExist = GetValue("SelectedKeyMarkeralreadyExist");

	public static string Delete = GetValue("Delete");

	public static string WrongKey = GetValue("WrongKey");

	public static string Target = GetValue("Target");

	public static string Messages = GetValue("Messages");

	public static string MessageOne = GetValue("MessageOne");

	public static string MessageTwo = GetValue("MessageTwo");

	public static string MessageThree = GetValue("MessageThree");

	public static string MessageFour = GetValue("MessageFour");

	public static string MessageFive = GetValue("MessageFive");

	public static string Attachments = GetValue("Attachments");

	public static string Addfile = GetValue("Addfile");

	public static string Yourfirstmessage = GetValue("Yourfirstmessage");

	public static string YourSecondmessage = GetValue("YourSecondmessage");

	public static string YourThirdmessage = GetValue("YourThirdmessage");

	public static string YourFourthmessage = GetValue("YourFourthmessage");

	public static string YourFifthmessage = GetValue("YourFifthmessage");

	public static string DelaySettings = GetValue("DelaySettings");

	public static string Wait = GetValue("Wait");

	public static string secondsafterevery = GetValue("secondsafterevery");

	public static string to = GetValue("to");

	public static string Clear = GetValue("Clear");

	public static string StartCampaign = GetValue("StartCampaign");

	public static string secondsbeforeeverymessage = GetValue("secondsbeforeeverymessage");

	public static string AddKeyMarkers = GetValue("AddKeyMarkers");

	public static string RandomNumber = GetValue("RandomNumber");

	public static string RowNo = GetValue("RowNo");

	public static string Errors = GetValue("Errors");

	public static string WhatsAppBot = GetValue("WhatsAppBot");

	public static string Rules = GetValue("Rules");

	public static string AddRule = GetValue("AddRule");

	public static string Log = GetValue("Log");

	public static string Status = GetValue("Status");

	public static string Start = GetValue("Start");

	public static string Stop = GetValue("Stop");

	public static string IsActive = GetValue("IsActive");

	public static string UserInput = GetValue("UserInput");

	public static string Type = GetValue("Type");

	public static string Match = GetValue("Match");

	public static string ReplySend = GetValue("ReplySend");

	public static string NotMatch = GetValue("NotMatch");

	public static string Fallback = GetValue("Fallback");

	public static string PleaseaddRules = GetValue("PleaseaddRules");

	public static string Run = GetValue("Run");

	public static string InitiateWhatsAppScaneQRCodefromyourrmobile = GetValue("InitiateWhatsAppScaneQRCodefromyourrmobile");

	public static string ClicktoInitiate = GetValue("ClicktoInitiate");

	public static string ChatName = GetValue("ChatName");

	public static string ImportentNotes = GetValue("ImportentNotes");

	public static string Keepapplicationopenwhilesendingmessagesanduntilallmessagesaresentfromyourmobile = GetValue("Keepapplicationopenwhilesendingmessagesanduntilallmessagesaresentfromyourmobile");

	public static string ClearWhatsAppchathistoryafter5001000150020000messagesasperyourphoneconfiguration = GetValue("ClearWhatsAppchathistoryafter5001000150020000messagesasperyourphoneconfiguration");

	public static string SendToPhoneDisclaimer = GetValue("SendToPhoneDisclaimer");

	public static string Completed = GetValue("Completed");

	public static string PleasefollowStepNo1FirstInitialiseWhatsapp = GetValue("PleasefollowStepNo1FirstInitialiseWhatsapp");

	public static string Processisalreadyrunning = GetValue("Processisalreadyrunning");

	public static string RunGroup = GetValue("RunGroup");

	public static string KeyMarker = GetValue("KeyMarker");

	public static string Select = GetValue("Select");

	public static string GroupLink = GetValue("GroupLink");

	public static string PleaseFollowStepnoThree = GetValue("PleaseFollowStepnoThree");

	public static string StartGrabbing = GetValue("StartGrabbing");

	public static string InitiateWhatsAppScaneQRCodefromyourmobile = GetValue("InitiateWhatsAppScaneQRCodefromyourmobile");

	public static string GetGroupMember = GetValue("GetGroupMember");

	public static string OpenanyGroupchatClickbuttonbellow = GetValue("OpenanyGroupchatClickbuttonbellow");

	public static string fallback = GetValue("fallback");

	public static string Usefallback = GetValue("Usefallback");

	public static string If = GetValue("If");

	public static string UserSend = GetValue("UserSend");

	public static string Condition = GetValue("Condition");

	public static string Which = GetValue("Which");

	public static string ThenReplywith = GetValue("ThenReplywith");

	public static string AddMessage = GetValue("AddMessage");

	public static string Message = GetValue("Message");

	public static string Cancel = GetValue("Cancel");

	public static string Save = GetValue("Save");

	public static string Confirm = GetValue("Confirm");

	public static string AreyousuretodeletethisRule = GetValue("AreyousuretodeletethisRule");

	public static string ReplyMessage = GetValue("ReplyMessage");

	public static string TypeYourMessagehere = GetValue("TypeYourMessagehere");

	public static string ReplyMessageExample = GetValue("ReplyMessageExample");

	public static string VariableNameButton = GetValue("VariableNameButton");

	public static string VariableNameDescription = GetValue("VariableNameDescription");

	public static string Files = GetValue("Files");

	public static string Add = GetValue("Add");

	public static string GroupNames = GetValue("GroupNames");

	public static string ContactNumberShouldNotbeEmpty = GetValue("ContactNumberShouldNotbeEmpty");

	public static string MessageShouldNotbeEmpty = GetValue("MessageShouldNotbeEmpty");

	public static string delayAfterMessagesShouldNotbeEmpty = GetValue("delayAfterMessagesShouldNotbeEmpty");

	public static string delayAfterMessagesFromShouldNotbeEmpty = GetValue("delayAfterMessagesFromShouldNotbeEmpty");

	public static string delayAfterMessagesTOShouldNotbeEmpty = GetValue("delayAfterMessagesTOShouldNotbeEmpty");

	public static string delayAfterEveryMessageFromShouldNotbeEmpty = GetValue("delayAfterEveryMessageFromShouldNotbeEmpty");

	public static string delayAfterEveryMessageToShouldNotbeEmpty = GetValue("delayAfterEveryMessageToShouldNotbeEmpty");

	public static string delayAfterMessages_ShouldGraterthenoero = GetValue("delayAfterMessages_ShouldGraterthenoero");

	public static string delayAfterMessagesFrom_ShouldGraterthenoero = GetValue("delayAfterMessagesFrom_ShouldGraterthenoero");

	public static string delayAfterMessagesTo_ShouldGraterthenoero = GetValue("delayAfterMessagesTo_ShouldGraterthenoero");

	public static string delayAfterEveryMessageFrom_ShouldGraterthenoero = GetValue("delayAfterEveryMessageFrom_ShouldGraterthenoero");

	public static string delayAfterEveryMessageTo_ShouldGraterthenoero = GetValue("delayAfterEveryMessageTo_ShouldGraterthenoero");

	public static string thetoamountismustbegraterthenstartingamount = GetValue("thetoamountismustbegraterthenstartingamount");

	public static string UsermessageMustEmptyincaseoffallback = GetValue("UsermessageMustEmptyincaseoffallback");

	public static string PleaseAddatleastoneMessage = GetValue("PleaseAddatleastoneMessage");

	public static string PleaseEnterAmessage = GetValue("PleaseEnterAmessage");

	public static string PleaseaddatleastoneGroupinlist = GetValue("PleaseaddatleastoneGroupinlist");

	public static string PleaseaddatleastoneContactinlist = GetValue("PleaseaddatleastoneContactinlist");

	public static string Name = GetValue("Name");

	public static string WhatsAppNumberFilter = GetValue("WhatsAppNumberFilter");

	public static string NumberCheck = GetValue("NumberCheck");

	public static string secondsbeforeeveryNumberCheck = GetValue("secondsbeforeeveryNumberCheck");

	public static string GrabActiveGroupMembers = GetValue("GrabActiveGroupMembers");

	public static string TotalFound = GetValue("TotalFound");

	public static string Export = GetValue("Export");

	public static string Nothingtoexport = GetValue("Nothingtoexport");

	public static string EnterCountryCode = GetValue("EnterCountryCode");

	public static string Catagory = GetValue("Catagory");

	public static string MobileNumber = GetValue("MobileNumber");

	public static string Website = GetValue("Website");

	public static string AddCountryCode = GetValue("AddCountryCode");

	public static string AddButtons = GetValue("AddButtons");

	public static string Buttons = GetValue("Buttons");

	public static string ButtonText = GetValue("ButtonText");

	public static string ButtonType = GetValue("ButtonType");

	public static string NormalButton = GetValue("NormalButton");

	public static string Link = GetValue("Link");

	public static string PhoneNumber = GetValue("PhoneNumber");

	public static string EnterURL = GetValue("EnterURL");

	public static string EnterPhoneNumber = GetValue("EnterPhoneNumber");

	public static string AddButton = GetValue("AddButton");

	public static string GrabAllGroups = GetValue("GrabAllGroups");

	public static string ChooseGroup = GetValue("GrabAllGroups");

	public static string PleaseSelectGroup = GetValue("PleaseSelectGroup");

	public static string CopyPasteNumber = GetValue("CopyPasteNumber");

	public static string Import = GetValue("Import");

	public static string AddCaption = GetValue("AddCaption");

	public static string Caption = GetValue("Caption");

	public static string _File = GetValue("File");

#if !STORE_EDITION
	public static string BulkAddGroupMembers = GetValue("BulkAddGroupMembers");
#endif

	public static string NumberAdd = GetValue("NumberAdd");

	public static string Search = GetValue("Search");

	public static string GroupName = GetValue("GroupName");

	public static string Pause = GetValue("Pause");

	public static string AttachWithMainMessage = GetValue("AttachWithMainMessage");

	public static string EmailId = GetValue("EmailId");

	public static string GenerateNumbers = GetValue("GenerateNumbers");

	public static string Increment = GetValue("Increment");

	public static string Quentity = GetValue("Quentity");

	public static string Generate = GetValue("Generate");

	public static string CountryCode = GetValue("CountryCode");

	public static string SendGroupInvitationcodeiffail = GetValue("SendGroupInvitationcodeiffail");

	public static string Loding = GetValue("Loding");

	public static string Yes = GetValue("Yes");

	public static string AccountName = GetValue("AccountName");

	public static string AreYouSuretodeletethisAccount = GetValue("AreYouSuretodeletethisAccount");

	public static string AccountDeleted = GetValue("AccountDeleted");

	public static string SameNameAlreadyExists = GetValue("SameNameAlreadyExists");

	public static string AccountAddedSuccessfully = GetValue("AccountAddedSuccessfully");

	public static string CantDeleteDefaultAccount = GetValue("CantDeleteDefaultAccount");

	public static string Accounts = GetValue("Accounts");

	public static string YouhaventaddedanyaccountyetToaddnewaccountpleaseuseACCOUNTSbutton = GetValue("YouhaventaddedanyaccountyetToaddnewaccountpleaseuseACCOUNTSbutton");

	public static string AddPoll = GetValue("AddPoll");

	public static string PollName = GetValue("PollName");

	public static string Options = GetValue("Options");

	public static string Polls = GetValue("Polls");

	public static string selectableCount = GetValue("selectableCount");

	public static string DuplicateValue = GetValue("DuplicateValue");

	public static string Loading = GetValue("Loading");

	public static string PleaseWait = GetValue("PleaseWait");

	public static string WhatsAppWarmer = GetValue("WhatsAppWarmer");

	public static string SelectAccounts = GetValue("SelectAccounts");

	public static string Prepare = GetValue("Prepare");

	public static string Conversessions = GetValue("Conversessions");

	public static string Refresh = GetValue("Refresh");

	public static string Selecttextfile = GetValue("Selecttextfile");

	public static string Delaybetween = GetValue("Delaybetween");

	public static string and = GetValue("and");

	public static string Seconds = GetValue("Seconds");

	public static string Finish = GetValue("Finish");

	public static string Next = GetValue("Next");

	public static string PleaseSelectTWOormoreaccounts = GetValue("PleaseSelectTWOormoreaccounts");

	public static string PleaseselctyourInputfile = GetValue("PleaseselctyourInputfile");

	public static string PleaseenteryourDelaysettings = GetValue("PleaseenteryourDelaysettings");

	public static string Returnstoapreviouspage = GetValue("Returnstoapreviouspage");

	public static string Running = GetValue("Running");

	public static string Stopped = GetValue("Stopped");

	public static string Warmer = GetValue("Warmer");

	public static string NotStarted = GetValue("NotStarted");

	public static string From = GetValue("From");

	public static string Time = GetValue("Time");

	public static string Error = GetValue("Error");

	public static string RemoveDuplicateNumbers = GetValue("RemoveDuplicateNumbers");

	public static string SingleSelect = GetValue("SingleSelect");

	public static string MultiSelect = GetValue("MultiSelect");

	public static string ProductIsNotActivated = GetValue("ProductIsNotActivated");

	public static string Note = GetValue("Note");

	public static string MarkAllchatasread = GetValue("MarkAllchatasread");

	public static string GetPollResults = GetValue("GetPollResults");

	public static string Result = GetValue("Result");

	public static string PollOptions = GetValue("PollOptions");

	public static string NonReactedNumbers = GetValue("NonReactedNumbers");

	public static string Option = GetValue("Option");

	public static string VotedNumbers = GetValue("VotedNumbers");

	public static string BusinessProfileExtractor = GetValue("BusinessProfileExtractor");

	public static string TotalBusinessProfilestoExtract = GetValue("TotalBusinessProfilestoExtract");

	public static string BusinessInstruction_1 = GetValue("BusinessInstruction_1");

	public static string BusinessName = GetValue("BusinessName");

	public static string Description = GetValue("Description");

	public static string PrimaryInstruction = GetValue("PrimaryInstruction");

	public static string Title = GetValue("Title");

	public static string MSEdgeDriversarenotDownloadedProperly = GetValue("MSEdgeDriversarenotDownloadedProperly");

	public static string ChromeDriversarenotDownloadedProperly = GetValue("ChromeDriversarenotDownloadedProperly");

	public static string YourComputerdonthaveCompatiblewebviewinstallation = GetValue("YourComputerdonthaveCompatiblewebviewinstallation");

	public static string Paused = GetValue("Paused");

	public static string NotInitialised = GetValue("NotInitialised");

	public static string Initialising = GetValue("Initialising");

	public static string initialised = GetValue("initialised");

	public static string Warning = GetValue("Warning");

	public static string YouraretryingtosendLargefile = GetValue("YouraretryingtosendLargefile");

	public static string WaitingforyourWhatsappAccountReadiness = GetValue("WaitingforyourWhatsappAccountReadiness");

	public static string fetchingdata = GetValue("fetchingdata");

	public static string Success = GetValue("Success");

	public static string Clone = GetValue("Clone");

	public static string Group = GetValue("Group");

	public static string FriendlyNumber = GetValue("FriendlyNumber");

	public static string WhatIs = GetValue("WhatIs");

	public static string Failed = GetValue("Failed");

	public static string Fallbackmessagemeansifanyincommingmessage = GetValue("Fallbackmessagemeansifanyincommingmessage");

	public static string forexampleIdontunderstandthat = GetValue("forexampleIdontunderstandthat");

	public static string IfincomingmessagematchEXACTwithyourrulemessage = GetValue("IfincomingmessagematchEXACTwithyourrulemessage");

	public static string RuleMessagehi = GetValue("RuleMessagehi");

	public static string Usersnedhi = GetValue("Usersnedhi");

	public static string IfincomingmessageCONTAINSwithanyspecificword = GetValue("IfincomingmessageCONTAINSwithanyspecificword");

	public static string ieRuleMessagenotworking = GetValue("ieRuleMessagenotworking");

	public static string UserSendheythereproductisnotworking = GetValue("UserSendheythereproductisnotworking");

	public static string IfincomingmessageStartwithanyspecificword = GetValue("IfincomingmessageStartwithanyspecificword");

	public static string ieRuleMessageSameError = GetValue("ieRuleMessageSameError");

	public static string UserSendSameerrorafterthesameprocess = GetValue("UserSendSameerrorafterthesameprocess");

	public static string IfincomingmessageEndswithanyspecificword = GetValue("IfincomingmessageEndswithanyspecificword");

	public static string ieRuleMessageThankYou = GetValue("ieRuleMessageThankYou");

	public static string UserSendHaveagoodaybrothankyou = GetValue("UserSendHaveagoodaybrothankyou");

	public static string Summery = GetValue("Summery");

	public static string TotalSuccess = GetValue("TotalSuccess");

	public static string TotalFail = GetValue("TotalFail");

	public static string DownloadReport = GetValue("DownloadReport");

#if !STORE_EDITION
	public static string DontuseyourAccountforbulkSendingifitsbrandnew = GetValue("DontuseyourAccountforbulkSendingifitsbrandnew");
#endif

	public static string Toeditaruledoubleclickonit = GetValue("Toeditaruledoubleclickonit");

	public static string ToeditaMessagedoubleclickonit = GetValue("ToeditaMessagedoubleclickonit");

	public static string WarmingMethod = GetValue("WarmingMethod");

	public static string OnetoOne = GetValue("OnetoOne");

	public static string OnetoMany = GetValue("OnetoMany");

	public static string Onetoonemeans = GetValue("Onetoonemeans");

	public static string RecommendedIfyouhavenewwhatsappaccounts = GetValue("RecommendedIfyouhavenewwhatsappaccounts");

	public static string OnetoManymeans = GetValue("OnetoManymeans");

	public static string RecommendedifyouhaveOldWhatsAppAccounts = GetValue("RecommendedifyouhaveOldWhatsAppAccounts");

	public static string Browser = GetValue("Browser");

	public static string BuiltInVariable = GetValue("BuiltInVariable");

	public static string Spoiler = GetValue("Spoiler");

	public static string Info = GetValue("Info");

	public static string Close = GetValue("Close");

	public static string NAMEvariableinsertsausersnameintoamessageautomaticallywhilesendingmessages = GetValue("NAMEvariableinsertsausersnameintoamessageautomaticallywhilesendingmessages");

	public static string Donottranslatethisvariableintoanyotherlanguage = GetValue("Donottranslatethisvariableintoanyotherlanguage");

	public static string ImportantNotethisvariableonlyworksforthosenumberswho = GetValue("ImportantNotethisvariableonlyworksforthosenumberswho");

	public static string SPOILERthisvariableSendWhatsAppmessageswithspoilertags = GetValue("SPOILERthisvariableSendWhatsAppmessageswithspoilertags");

	public static string NoteSpoilerswillnotworkforiOS = GetValue("NoteSpoilerswillnotworkforiOS");

	public static string CountryShortCode = GetValue("CountryShortCode");

	public static string Starting = GetValue("Starting");

	public static string ExportAll = GetValue("ExportAll");

	public static string ExportAvailable = GetValue("ExportAvailable");

	public static string DeleteAllRows = GetValue("DeleteAllRows");

	public static string CalltoActionButton = GetValue("CalltoActionButton");

	public static string ReplyButtons = GetValue("ReplyButtons");

	public static string title = GetValue("title");

	public static string FooterText = GetValue("FooterText");

	public static string PleaseSelectButtonType = GetValue("PleaseSelectButtonType");

	public static string PleaseaddOneorMoreButtons = GetValue("PleaseaddOneorMoreButtons");

	public static string PleaseEnterTitle = GetValue("PleaseEnterTitle");

	public static string WhatsAppGroupWarmer = GetValue("WhatsAppGroupWarmer");

	public static string SelectedAccountsDonthaveanyGroupInCommon = GetValue("SelectedAccountsDonthaveanyGroupInCommon");

	public static string CommonGroups = GetValue("CommonGroups");

	public static string GettingyourGroups = GetValue("GettingyourGroups");

	public static string SelectGrouptowarmingup = GetValue("SelectGrouptowarmingup");

	public static string GettignEmailIds = GetValue("GettignEmailIds");

	public static string Pleaseproviderequiredinputs = GetValue("Pleaseproviderequiredinputs");

	public static string Connecting = GetValue("Connecting");

	public static string ProxySettingsaresavedSuccessfully = GetValue("ProxySettingsaresavedSuccessfully");

	public static string MembersCount = GetValue("MembersCount");

	public static string Participants = GetValue("Participants");

	public static string IsAnnouncementGroup = GetValue("IsAnnouncementGroup");

	public static string Media = GetValue("Media");

	public static string Location = GetValue("Location");

	public static string Contact = GetValue("Contact");

	public static string AudioRecording = GetValue("AudioRecording");

	public static string Sticker = GetValue("Sticker");

	public static string VideoNote = GetValue("VideoNote");

	public static string Audio = GetValue("Audio");

	public static string AtachLocation = GetValue("AtachLocation");

	public static string Latitute = GetValue("Latitute");

	public static string Longitude = GetValue("Longitude");

	public static string NameofLocationoptional = GetValue("NameofLocationoptional");

	public static string Addressoptional = GetValue("Addressoptional");

	public static string URLoptional = GetValue("URLoptional");

	public static string Pleaseprovidemandatorydetails = GetValue("Pleaseprovidemandatorydetails");

	public static string AddAtachment = GetValue("AddAtachment");

	public static string Cantsetcaptionorcantatachitwithmainmessagetononmediatypeofatachments = GetValue("Cantsetcaptionorcantatachitwithmainmessagetononmediatypeofatachments");

	public static string AttachContact = GetValue("AttachContact");

	public static string ContactName = GetValue("ContactName");

	public static string ContactNumberwithcountrycode = GetValue("ContactNumberwithcountrycode");

	public static string ErrorClickonStartButtonagain = GetValue("ErrorClickonStartButtonagain");

	public static string NoPollsfound = GetValue("NoPollsfound");

	public static string PurchaseCode = Config.PurchaseCode;

	public static List<LanguageModel> dict;

	private static Dictionary<string, string> languageValues;

	public static readonly int CurrentInternalUpdateVersion = 4;

	public static string getLanguage(LanguagesEnum enumLang)
	{
		return enumLang switch
		{
			LanguagesEnum.Arabic => "Arabic",
			_ => "English",
		};
	}

	public static string NormalizeLanguage(string languageName)
	{
		return languageName == "Arabic" ? "Arabic" : "English";
	}

	public static bool IsRTL(string languageName = null)
	{
		languageName ??= selectedLanguage;
		return languageName switch
		{
			"Arabic" => true,
			_ => false
		};
	}

	public static void ApplyRTL(Form form)
	{
		if (IsRTL())
		{
			form.RightToLeft = RightToLeft.Yes;
			form.RightToLeftLayout = true;
		}
		else
		{
			form.RightToLeft = RightToLeft.No;
			form.RightToLeftLayout = false;
		}
	}

	public static void ReloadLanguage(string languageName)
	{
		selectedLanguage = NormalizeLanguage(languageName);
		languageJson = "";
		dict = null;
		languageValues = null;
		LoadLanguageJson();
		if (dict == null)
		{
			dict = JsonConvert.DeserializeObject<List<LanguageModel>>(languageJson);
		}
		if (dict == null)
		{
			return;
		}
		Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (LanguageModel item in dict)
		{
			if (item != null && !string.IsNullOrWhiteSpace(item.name))
			{
				values[item.name.Trim()] = item.value;
			}
		}
		string[] fixedFields = { "AppName", "PurchaseCode", "SoftwareVersion", "selectedLanguage" };
		foreach (FieldInfo field in typeof(Strings).GetFields(BindingFlags.Public | BindingFlags.Static))
		{
			if (field.FieldType != typeof(string) || field.IsLiteral)
			{
				continue;
			}
			if (Array.IndexOf(fixedFields, field.Name) >= 0 || !values.TryGetValue(field.Name, out string value))
			{
				continue;
			}
			try
			{
				field.SetValue(null, value);
			}
			catch (Exception)
			{
			}
		}
	}

	public static string GetValue(string name)
	{
		if (languageJson == "")
		{
			LoadLanguageJson();
		}
		if (dict == null)
		{
			dict = JsonConvert.DeserializeObject<List<LanguageModel>>(languageJson);
			languageValues = null;
		}
		if (name == null)
		{
			return "";
		}
		if (languageValues == null)
		{
			Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
			if (dict != null)
			{
				foreach (LanguageModel item in dict)
				{
					if (item == null || item.name == null)
					{
						continue;
					}
					string key = item.name.Trim();
					if (!values.ContainsKey(key))
					{
						values[key] = item.value;
					}
				}
			}
			languageValues = values;
		}
		if (languageValues.TryGetValue(name.Trim(), out string value))
		{
			return value;
		}
		return "";
	}

	private static void LoadLanguageJson()
	{
		string text = "English.json";
		if (selectedLanguage != "" && selectedLanguage != null)
		{
			text = selectedLanguage;
		}
		try
		{
			string generalSettingsFilePath = Config.GetGeneralSettingsFilePath();
			if (!File.Exists(generalSettingsFilePath))
			{
				File.Create(generalSettingsFilePath).Close();
			}
			GeneralSettingsModel generalSettingsModel = new GeneralSettingsModel();
			generalSettingsModel.selectedLanguage = selectedLanguage;
			string value = "";
			using (StreamReader streamReader = new StreamReader(generalSettingsFilePath))
			{
				value = streamReader.ReadToEnd();
			}
			GeneralSettingsModel generalSettingsModel2 = JsonConvert.DeserializeObject<GeneralSettingsModel>(value);
			if (generalSettingsModel2 != null)
			{
				generalSettingsModel = generalSettingsModel2;
			}
			if (generalSettingsModel.selectedLanguage == null || generalSettingsModel.selectedLanguage == "")
			{
				generalSettingsModel.selectedLanguage = selectedLanguage;
			}
			selectedLanguage = generalSettingsModel.selectedLanguage;
		}
		catch (Exception)
		{
		}
		selectedLanguage = NormalizeLanguage(selectedLanguage);
		text = selectedLanguage + ".json";
		string appDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		string langPath = Path.Combine(appDir, "languages", text);
		using StreamReader streamReader2 = new StreamReader(langPath);
		languageJson = streamReader2.ReadToEnd();
	}
}
