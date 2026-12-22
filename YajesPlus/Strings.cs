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

	public static readonly bool Get_Group_Member = true;

	public static readonly bool Grab_WhatsApp_Group_Links_from_web = true;

	public static readonly bool WhatsApp_Auto_Responder_Bot = true;

	public static readonly bool Contact_List_Grabber = true;

	public static readonly bool Google_Map_Data_Extractor = true;

	public static readonly bool Auto_Group_Joiner = true;

	public static readonly bool WhatsApp_Number_Filter = true;

	public static readonly bool Grab_Active_Group_Members = true;

	public static readonly bool Grab_Chat_List = true;

	public static readonly bool Bulk_Add_Group_Members = true;

	public static readonly bool Group_Finder = true;

	public static readonly bool Bulk_Group_Generator = true;

	public static readonly bool Google_Contact_CSV_Generator = true;

	public static readonly bool Website_Email_Mobile_Extractor = true;

	public static readonly bool WhatsApp_Warmer = true;

	public static readonly bool Poll_Report = true;

	public static readonly bool Social_Media_Data_Extractor = true;

	public static readonly bool All_Schedules = true;

	public static readonly bool Group_Warmer = true;

	public static readonly bool Bulk_Group_Links_Verify = true;

	public static readonly bool Blink_Version_Number_after_new_Version_available = true;

	public static string Column1 = GetValue("Column1");

	public static string Number = GetValue("Number");

	public static string Column2 = GetValue("Column2");

	public static string DownloadSample = GetValue("DownloadSample");

	public static string UploadSampleExcel = GetValue("UploadSampleExcel");

	public static string ContectSender = GetValue("ContectSender");

	public static string GroupSender = GetValue("GroupSender");

	public static string Tools = GetValue("Tools");

	public static string Filedownloadedsuccessfully = GetValue("Filedownloadedsuccessfully");

	public static string WABulkSender = GetValue("WABulkSender");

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

	public static string PleaseEnterCampaignName = GetValue("PleaseEnterCampaignName");

	public static string CampaignName = GetValue("CampaignName");

	public static string UntitledGroupCampaign = GetValue("UntitledGroupCampaign");

	public static string UntitledCampaign = GetValue("UntitledCampaign");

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

	public static string GroupsJoiner = GetValue("GroupsJoiner");

	public static string GroupJoin = GetValue("GroupJoin");

	public static string secondsbeforeeveryGroupJoin = GetValue("secondsbeforeeveryGroupJoin");

	public static string StartJoining = GetValue("StartJoining");

	public static string GroupLink = GetValue("GroupLink");

	public static string PleaseFollowStepnoThree = GetValue("PleaseFollowStepnoThree");

	public static string GrabGroupLinks = GetValue("GrabGroupLinks");

	public static string OpenBrowser = GetValue("OpenBrowser");

	public static string Clickbellowbuttontoopenbrowser = GetValue("Clickbellowbuttontoopenbrowser");

	public static string Navigatetoanywebsitewherelistedgrouplinkstheclickbellowbellowbuton = GetValue("Navigatetoanywebsitewherelistedgrouplinkstheclickbellowbellowbuton");

	public static string StartGrabbing = GetValue("StartGrabbing");

	public static string NoGroupLinkfoundincurrentPage = GetValue("NoGroupLinkfoundincurrentPage");

	public static string GrabChatList = GetValue("GrabChatList");

	public static string InitiateWhatsAppScaneQRCodefromyourmobile = GetValue("InitiateWhatsAppScaneQRCodefromyourmobile");

	public static string GetGroupMember = GetValue("GetGroupMember");

	public static string OpenanyGroupchatClickbuttonbellow = GetValue("OpenanyGroupchatClickbuttonbellow");

	public static string PleaseGotoanygroupchat = GetValue("PleaseGotoanygroupchat");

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

	public static string PleaseCheckMobileNumberyouhaveadded = GetValue("PleaseCheckMobileNumberyouhaveadded");

	public static string ShouldNotbeempty = GetValue("ShouldNotbeempty");

	public static string ContactNumberShouldNotbeEmpty = GetValue("ContactNumberShouldNotbeEmpty");

	public static string MessageShouldNotbeEmpty = GetValue("MessageShouldNotbeEmpty");

	public static string delayAfterMessagesShouldNotbeEmpty = GetValue("delayAfterMessagesShouldNotbeEmpty");

	public static string delayAfterMessagesFromShouldNotbeEmpty = GetValue("delayAfterMessagesFromShouldNotbeEmpty");

	public static string delayAfterMessagesTOShouldNotbeEmpty = GetValue("delayAfterMessagesTOShouldNotbeEmpty");

	public static string delayAfterEveryMessageFromShouldNotbeEmpty = GetValue("delayAfterEveryMessageFromShouldNotbeEmpty");

	public static string delayAfterEveryMessageToShouldNotbeEmpty = GetValue("delayAfterEveryMessageToShouldNotbeEmpty");

	public static string ShouldGraterthenoero = GetValue("ShouldGraterthenoero");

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

	public static string ClickbellowButton = GetValue("ClickbellowButton");

	public static string ScanQRCode = GetValue("ScanQRCode");

	public static string WaitfortheExcel = GetValue("WaitfortheExcel");

	public static string Now = GetValue("Now");

	public static string GrabNow = GetValue("GrabNow");

	public static string GrabGroupMembers = GetValue("GrabGroupMembers");

	public static string ClickbellowButtonScanQRCode = GetValue("ClickbellowButtonScanQRCode");

	public static string OpenAnyGroup = GetValue("OpenAnyGroup");

	public static string GrabWhatsAppGroupLinksfromwebpage = GetValue("GrabWhatsAppGroupLinksfromwebpage");

	public static string OpenAnywebpagewheregivengrouplinks = GetValue("OpenAnywebpagewheregivengrouplinks");

	public static string ThenClickonSTARTButton = GetValue("ThenClickonSTARTButton");

	public static string AutoGroupJoiner = GetValue("AutoGroupJoiner");

	public static string AddUploadGroupLinks = GetValue("AddUploadGroupLinks");

	public static string ScanWAQRCode = GetValue("ScanWAQRCode");

	public static string StartNow = GetValue("StartNow");

	public static string WhatsAppAutoResponderBot = GetValue("WhatsAppAutoResponderBot");

	public static string SetRules = GetValue("SetRules");

	public static string AddReplyMessages = GetValue("AddReplyMessages");

	public static string GeneralSettings = GetValue("GeneralSettings");

	public static string ChromeProfilePath = GetValue("ChromeProfilePath");

	public static string InputPathisnotCorrectfolderpath = GetValue("InputPathisnotCorrectfolderpath");

	public static string SettingsSavedSuccessfully = GetValue("SettingsSavedSuccessfully");

	public static string MessageSendingType = GetValue("MessageSendingType");

	public static string CopyPaste = GetValue("CopyPaste");

	public static string Typeamessage = GetValue("Typeamessage");

	public static string Activate = GetValue("Activate");

	public static string ActivateAppName = GetValue("ActivateAppName");

	public static string YourActivationCodeis = GetValue("YourActivationCodeis");

	public static string ProvideYourActivationKeyHere = GetValue("ProvideYourActivationKeyHere");

	public static string ActivateNow = GetValue("ActivateNow");

	public static string Exit = GetValue("Exit");

	public static string ActivationSuccessfull = GetValue("ActivationSuccessfull");

	public static string InvalidActivationKey = GetValue("InvalidActivationKey");

	public static string LanguageIsSet = GetValue("LanguageIsSet");

	public static string Name = GetValue("Name");

	public static string WhatsAppNumberFilter = GetValue("WhatsAppNumberFilter");

	public static string AddUploadNumbers = GetValue("AddUploadNumbers");

	public static string NumberCheck = GetValue("NumberCheck");

	public static string secondsbeforeeveryNumberCheck = GetValue("secondsbeforeeveryNumberCheck");

	public static string StartChecking = GetValue("StartChecking");

	public static string ContactListGrabber = GetValue("ContactListGrabber");

	public static string HitGrabNowButton = GetValue("HitGrabNowButton");

	public static string GrabActiveGroupMembers = GetValue("GrabActiveGroupMembers");

	public static string TotalFound = GetValue("TotalFound");

	public static string Export = GetValue("Export");

	public static string Nothingtoexport = GetValue("Nothingtoexport");

	public static string GoogleMapDataEExtractor = GetValue("GoogleMapDataEExtractor");

	public static string Usethatwindowtosearchforbusinessesandwhensearchresultsareshown = GetValue("Usethatwindowtosearchforbusinessesandwhensearchresultsareshown");

	public static string PleaseSearchsomething = GetValue("PleaseSearchsomething");

	public static string ImportNumbersLabel = GetValue("ImportNumbersLabel");

	public static string EnterCountryCode = GetValue("EnterCountryCode");

	public static string SearchYourQUeryonGMap = GetValue("SearchYourQUeryonGMap");

	public static string HitStart = GetValue("HitStart");

	public static string Count = GetValue("Count");

	public static string ReviewCount = GetValue("ReviewCount");

	public static string Catagory = GetValue("Catagory");

	public static string MobileNumber = GetValue("MobileNumber");

	public static string Address = GetValue("Address");

	public static string Website = GetValue("Website");

	public static string PlusCode = GetValue("PlusCode");

	public static string AddCountryCode = GetValue("AddCountryCode");

	public static string One = GetValue("One");

	public static string Two = GetValue("Two");

	public static string Three = GetValue("Three");

	public static string AddButtons = GetValue("AddButtons");

	public static string Buttons = GetValue("Buttons");

	public static string ButtonMessage = GetValue("ButtonMessage");

	public static string ButtonText = GetValue("ButtonText");

	public static string ButtonType = GetValue("ButtonType");

	public static string NormalButton = GetValue("NormalButton");

	public static string Link = GetValue("Link");

	public static string PhoneNumber = GetValue("PhoneNumber");

	public static string EnterURL = GetValue("EnterURL");

	public static string EnterPhoneNumber = GetValue("EnterPhoneNumber");

	public static string AddButton = GetValue("AddButton");

	public static string GrabAllSavedContacts = GetValue("GrabAllSavedContacts");

	public static string GrabAllGroups = GetValue("GrabAllGroups");

	public static string ChooseGroup = GetValue("GrabAllGroups");

	public static string PleaseSelectGroup = GetValue("PleaseSelectGroup");

	public static string CopyPasteNumber = GetValue("CopyPasteNumber");

	public static string Import = GetValue("Import");

	public static string YourSearchterm = GetValue("YourSearchterm");

	public static string Softwarecompaniesintexas = "Software companies in texas";

	public static string AddCaption = GetValue("AddCaption");

	public static string Caption = GetValue("Caption");

	public static string _File = GetValue("File");

	public static string BulkAddGroupMembers = GetValue("BulkAddGroupMembers");

	public static string NumberAdd = GetValue("NumberAdd");

	public static string secondsbeforeeveryNumberAdd = GetValue("secondsbeforeeveryNumberAdd");

	public static string StartAdding = GetValue("StartAdding");

	public static string ClickButtonbellow = GetValue("ClickButtonbellow");

	public static string UploadNumbersExcel = GetValue("UploadNumbersExcel");

	public static string SelectGroupandGo = GetValue("SelectGroupandGo");

	public static string GroupFinder = GetValue("GroupFinder");

	public static string GroupSubject = GetValue("GroupSubject");

	public static string Search = GetValue("Search");

	public static string ImportInGroupJoiner = GetValue("ImportInGroupJoiner");

	public static string EnterYourSubject = GetValue("EnterYourSubject");

	public static string StartFinding = GetValue("StartFinding");

	public static string GroupName = GetValue("GroupName");

	public static string Pause = GetValue("Pause");

	public static string RatingCount = GetValue("RatingCount");

	public static string AttachWithMainMessage = GetValue("AttachWithMainMessage");

	public static string clossinghour = GetValue("clossinghour");

	public static string latitude = GetValue("latitude");

	public static string longitude = GetValue("longitude");

	public static string instagramprofile = GetValue("instagramprofile");

	public static string facebookprofile = GetValue("facebookprofile");

	public static string linkedinprofile = GetValue("linkedinprofile");

	public static string twitterprofile = GetValue("twitterprofile");

	public static string EmailId = GetValue("EmailId");

	public static string GenerateNumbers = GetValue("GenerateNumbers");

	public static string Increment = GetValue("Increment");

	public static string Quentity = GetValue("Quentity");

	public static string Generate = GetValue("Generate");

	public static string CountryCode = GetValue("CountryCode");

	public static string BulkGroupGenerator = GetValue("BulkGroupGenerator");

	public static string GroupNameSettings = GetValue("GroupNameSettings");

	public static string GroupNamePrefix = GetValue("GroupNamePrefix");

	public static string GroupNameSuffix = GetValue("GroupNameSuffix");

	public static string DefaultNumberAdd = GetValue("DefaultNumberAdd");

	public static string GenerateTotalGroups = GetValue("GenerateTotalGroups");

	public static string Validate = GetValue("Validate");

	public static string GroupCreate = GetValue("GroupCreate");

	public static string secondsbeforeeveryGroupCreate = GetValue("secondsbeforeeveryGroupCreate");

	public static string IsNotValid = GetValue("IsNotValid");

	public static string DontCheckNumberStatusBeforeSendingMessage = GetValue("DontCheckNumberStatusBeforeSendingMessage");

	public static string ProvideInputs = GetValue("ProvideInputs");

	public static string StartGenerating = GetValue("StartGenerating");

	public static string ChromeEXEpath = GetValue("ChromeEXEpath");

	public static string CheckforInternalUpdate = GetValue("CheckforInternalUpdate");

	public static string UpdateChromeDriver = GetValue("UpdateChromeDriver");

	public static string clearsessions = GetValue("clearsessions");

	public static string ClearProfileCache = GetValue("ClearProfileCache");

	public static string ClearBOTCache = GetValue("ClearBOTCache");

	public static string About = GetValue("About");

	public static string UpdateCHromeDriverMethodOne = GetValue("UpdateCHromeDriverMethodOne");

	public static string UpdateCHromeDriverMethodTwo = GetValue("UpdateCHromeDriverMethodTwo");

	public static string SendGroupInvitationcodeiffail = GetValue("SendGroupInvitationcodeiffail");

	public static string GrabImages = GetValue("GrabImages");

	public static string ImagesFolder = GetValue("ImagesFolder");

	public static string GrabEmailId = GetValue("GrabEmailId");

	public static string GoogleContactsCSVGenerator = GetValue("GoogleContactsCSVGenerator");

	public static string GenrateRandomName = GetValue("GenrateRandomName");

	public static string NamePrefix = GetValue("NamePrefix");

	public static string NameSufix = GetValue("NameSufix");

	public static string GenerateNow = GetValue("GenerateNow");

	public static string ExportasGoogleContactCSV = GetValue("ExportasGoogleContactCSV");

	public static string Loding = GetValue("Loding");

	public static string DeActivateLicence = GetValue("DeActivateLicence");

	public static string AreyouSure = GetValue("AreyouSure");

	public static string Yes = GetValue("Yes");

	public static string ManageAccounts = GetValue("ManageAccounts");

	public static string AccountName = GetValue("AccountName");

	public static string AreYouSuretodeletethisAccount = GetValue("AreYouSuretodeletethisAccount");

	public static string AccountDeleted = GetValue("AccountDeleted");

	public static string AddNewAccount = GetValue("AddNewAccount");

	public static string SameNameAlreadyExists = GetValue("SameNameAlreadyExists");

	public static string AccountAddedSuccessfully = GetValue("AccountAddedSuccessfully");

	public static string CantDeleteDefaultAccount = GetValue("CantDeleteDefaultAccount");

	public static string SetasDefaultAccount = GetValue("SetasDefaultAccount");

	public static string Accounts = GetValue("Accounts");

	public static string Load = GetValue("Load");

	public static string Primary = GetValue("Primary");

	public static string Launch = GetValue("Launch");

	public static string SwipeAccountaftermessages = GetValue("SwipeAccountaftermessages");

	public static string YouhaventaddedanyaccountyetToaddnewaccountpleaseuseACCOUNTSbutton = GetValue("YouhaventaddedanyaccountyetToaddnewaccountpleaseuseACCOUNTSbutton");

	public static string Pleaseselectatleastoneaccount = GetValue("Pleaseselectatleastoneaccount");

	public static string InvalidPurchaseCode = GetValue("InvalidPurchaseCode");

	public static string AddPoll = GetValue("AddPoll");

	public static string PollName = GetValue("PollName");

	public static string Options = GetValue("Options");

	public static string Polls = GetValue("Polls");

	public static string selectableCount = GetValue("selectableCount");

	public static string DuplicateValue = GetValue("DuplicateValue");

	public static string SafeModeData1 = GetValue("SafeModeData1");

	public static string SafeModeData2 = GetValue("SafeModeData2");

	public static string SafeModeData3 = GetValue("SafeModeData3");

	public static string SafeMode = GetValue("SafeMode");

	public static string SendingMode = GetValue("SendingMode");

	public static string UnSafeMode = GetValue("UnSafeMode");

	public static string Loading = GetValue("Loading");

	public static string PleaseWait = GetValue("PleaseWait");

	public static string BlockList = GetValue("BlockList");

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

	public static string Ready = GetValue("Ready");

	public static string isNotReadytouse = GetValue("isNotReadytouse");

	public static string SelectedAccount = GetValue("SelectedAccount");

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

	public static string WebsiteEMailMobileExtractor = GetValue("WebsiteEMailMobileExtractor");

	public static string WebSiteUrls = GetValue("WebSiteUrls");

	public static string DeepCheck = GetValue("DeepCheck");

	public static string ExportNumbersOnly = GetValue("ExportNumbersOnly");

	public static string ImportAllwebsitesinWebsiteEmailMobileExtractor = GetValue("ImportAllwebsitesinWebsiteEmailMobileExtractor");

	public static string Nowbesitefound = GetValue("Nowbesitefound");

	public static string Error = GetValue("Error");

	public static string ImportNumbers = GetValue("ImportNumbers");

	public static string RemoveDuplicateNumbers = GetValue("RemoveDuplicateNumbers");

	public static string depth = GetValue("depth");

	public static string SingleSelect = GetValue("SingleSelect");

	public static string MultiSelect = GetValue("MultiSelect");

	public static string MultiMessagingMode = GetValue("MultiMessagingMode");

	public static string SendAllMessagestoeachnumber = GetValue("SendAllMessagestoeachnumber");

	public static string RotateMessages = GetValue("RotateMessages");

	public static string Randomly = GetValue("Randomly");

	public static string Thisfieldstasdesabledifyouenteredonlyonemessage = GetValue("Thisfieldstasdesabledifyouenteredonlyonemessage");

	public static string ProductIsNotActivated = GetValue("ProductIsNotActivated");

	public static string DiffrentPurchaseCode = GetValue("DiffrentPurchaseCode");

	public static string Searches = GetValue("Searches");

	public static string UpdateEDGEDriver = GetValue("UpdateEDGEDriver");

	public static string Version = GetValue("Version");

	public static string LicenceInformation = GetValue("LicenceInformation");

	public static string Activated = GetValue("Activated");

	public static string LicenceExpiresOn = GetValue("LicenceExpiresOn");

	public static string Note = GetValue("Note");

	public static string MarkAllchatasread = GetValue("MarkAllchatasread");

	public static string GrabAll = GetValue("GrabAll");

	public static string GrabByLabel = GetValue("GrabByLabel");

	public static string SelectLebel = GetValue("SelectLebel");

	public static string LebelName = GetValue("LebelName");

	public static string ChatCount = GetValue("ChatCount");

	public static string PleaseSelectAnyOneLebel = GetValue("PleaseSelectAnyOneLebel");

	public static string YouDonthaveanyLabeltoselect = GetValue("YouDonthaveanyLabeltoselect");

	public static string GetPollResults = GetValue("GetPollResults");

	public static string Result = GetValue("Result");

	public static string PollOptions = GetValue("PollOptions");

	public static string NonReactedNumbers = GetValue("NonReactedNumbers");

	public static string Option = GetValue("Option");

	public static string VotedNumbers = GetValue("VotedNumbers");

	public static string BusinessAccount = GetValue("BusinessAccount");

	public static string BusinessProfileExtractor = GetValue("BusinessProfileExtractor");

	public static string TotalBusinessProfilestoExtract = GetValue("TotalBusinessProfilestoExtract");

	public static string BusinessInstruction_1 = GetValue("BusinessInstruction_1");

	public static string BusinessName = GetValue("BusinessName");

	public static string Description = GetValue("Description");

	public static string PrimaryInstruction = GetValue("PrimaryInstruction");

	public static string SocialMediaDataExtractor = GetValue("SocialMediaDataExtractor");

	public static string KeyWords = GetValue("KeyWords");

	public static string Mobile = GetValue("Mobile");

	public static string LocationOptional = GetValue("LocationOptional");

	public static string SocialMedicaWebsite = GetValue("SocialMedicaWebsite");

	public static string DelayInSecondsAfterEachPage = GetValue("DelayInSecondsAfterEachPage");

	public static string Title = GetValue("Title");

	public static string WhatareyouLookingFor = GetValue("WhatareyouLookingFor");

	public static string ieWebDevelopersWebDesignersect = GetValue("ieWebDevelopersWebDesignersect");

	public static string Youcanaddmultiplekeywords = GetValue("Youcanaddmultiplekeywords");

	public static string KeepeachKeywordinonline = GetValue("KeepeachKeywordinonline");

	public static string TograbMobileNumbers = GetValue("TograbMobileNumbers");

	public static string AddYourCountryCodeonly = GetValue("AddYourCountryCodeonly");

	public static string KeepeachCountrycodeinonline = GetValue("KeepeachCountrycodeinonline");

	public static string TograbEmailIds = GetValue("TograbEmailIds");

	public static string Addemailidsourcetotargetlike = GetValue("Addemailidsourcetotargetlike");

	public static string Keepeachemailinonline = GetValue("Keepeachemailinonline");

	public static string Pleasefillthecaptcha = GetValue("Pleasefillthecaptcha");

	public static string MSEdgeDriversarenotDownloadedProperly = GetValue("MSEdgeDriversarenotDownloadedProperly");

	public static string ChromeDriversarenotDownloadedProperly = GetValue("ChromeDriversarenotDownloadedProperly");

	public static string YourComputerdonthaveCompatiblewebviewinstallation = GetValue("YourComputerdonthaveCompatiblewebviewinstallation");

	public static string AboutLicence = GetValue("AboutLicence");

	public static string Paused = GetValue("Paused");

	public static string NotInitialised = GetValue("NotInitialised");

	public static string Initialising = GetValue("Initialising");

	public static string initialised = GetValue("initialised");

	public static string Warning = GetValue("Warning");

	public static string YouraretryingtosendLargefile = GetValue("YouraretryingtosendLargefile");

	public static string GetCommunityMembers = GetValue("GetCommunityMembers");

	public static string IsDefault = GetValue("IsDefault");

	public static string WaitingforyourWhatsappAccountReadiness = GetValue("WaitingforyourWhatsappAccountReadiness");

	public static string fetchingdata = GetValue("fetchingdata");

	public static string Schedule = GetValue("Schedule");

	public static string ScheduleCampaign = GetValue("ScheduleCampaign");

	public static string Pending = GetValue("Pending");

	public static string ScheduleChecker = GetValue("ScheduleChecker");

	public static string Pleasegiveanyname = GetValue("Pleasegiveanyname");

	public static string Dateandtimeisnotvalid = GetValue("Dateandtimeisnotvalid");

	public static string ScheduleUpdatedSuccessfully = GetValue("ScheduleUpdatedSuccessfully");

	public static string CampaignScheduledSuccessfully = GetValue("CampaignScheduledSuccessfully");

	public static string Success = GetValue("Success");

	public static string MakesureyourPCwillbeturnONattheScheduleDateandtime = GetValue("MakesureyourPCwillbeturnONattheScheduleDateandtime");

	public static string ScheduleName = GetValue("ScheduleName");

	public static string ScheduleDateandTime = GetValue("ScheduleDateandTime");

	public static string timein24Hoursformat = GetValue("timein24Hoursformat");

	public static string ScheduleNow = GetValue("ScheduleNow");

	public static string PleaseNote = GetValue("PleaseNote");

	public static string Makesure = GetValue("Makesure");

	public static string isnotRunningonScheduletime = GetValue("isnotRunningonScheduletime");

	public static string PleasemaintainTenminutesgapbetweenschedules = GetValue("PleasemaintainTenminutesgapbetweenschedules");

	public static string TryingtoruntheScheduleBut = GetValue("TryingtoruntheScheduleBut");

	public static string alreadyrunning = GetValue("alreadyrunning");

	public static string IwillstayhereutillyourallSchedulesarecompleted = GetValue("IwillstayhereutillyourallSchedulesarecompleted");

	public static string Days = GetValue("Days");

	public static string Hours = GetValue("Hours");

	public static string Minutes = GetValue("Minutes");

	public static string NextSchedulein = GetValue("NextSchedulein");

	public static string AllSchedules = GetValue("AllSchedules");

	public static string ScheduleDate = GetValue("ScheduleDate");

	public static string Edit = GetValue("Edit");

	public static string Report = GetValue("Report");

	public static string Clone = GetValue("Clone");

	public static string SendNow = GetValue("SendNow");

	public static string PENDING = GetValue("PENDING");

	public static string COMPLETED = GetValue("COMPLETED");

	public static string MISSED = GetValue("MISSED");

	public static string Group = GetValue("Group");

	public static string individual = GetValue("individual");

	public static string AreyousuretodeletethisSchedule = GetValue("AreyousuretodeletethisSchedule");

	public static string TocreatenewSchedulePrepareyourCampainwithyourmessageandnumbers = GetValue("TocreatenewSchedulePrepareyourCampainwithyourmessageandnumbers");

	public static string Clickon = GetValue("Clickon");

	public static string Button = GetValue("Button");

	public static string OptionwillbeavailableonLauncherwindow = GetValue("OptionwillbeavailableonLauncherwindow");

	public static string Takinganinternalupdates = GetValue("Takinganinternalupdates");

	public static string EnableFriendlyNumbers = GetValue("EnableFriendlyNumbers");

	public static string FriendlyNumbers = GetValue("FriendlyNumbers");

	public static string FriendlyNumber = GetValue("FriendlyNumber");

	public static string WhatIs = GetValue("WhatIs");

	public static string SendmessagetothisNumbersaftermessages = GetValue("SendmessagetothisNumbersaftermessages");

	public static string AspartoftheAntibanSetting = GetValue("AspartoftheAntibanSetting");

	public static string Recommendedtotalis3to7numbers = GetValue("Recommendedtotalis3to7numbers");

	public static string Ifyouareusingmultipleaccountstosendmessages = GetValue("Ifyouareusingmultipleaccountstosendmessages");

	public static string Entereachnumberinoneline = GetValue("Entereachnumberinoneline");

	public static string Pleasecheckinputs = GetValue("Pleasecheckinputs");

	public static string Failed = GetValue("Failed");

	public static string Dontlinkpreviewwhilesendingmessage = GetValue("Dontlinkpreviewwhilesendingmessage");

	public static string Fallbackmessagemeansifanyincommingmessage = GetValue("Fallbackmessagemeansifanyincommingmessage");

	public static string forexampleIdontunderstandthat = GetValue("forexampleIdontunderstandthat");

	public static string CheckSubLinks = GetValue("CheckSubLinks");

	public static string LimitofSublinksunderanywebsite = GetValue("LimitofSublinksunderanywebsite");

	public static string Put0asunlimited = GetValue("Put0asunlimited");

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

	public static string DontuseyourAccountforbulkSendingifitsbrandnew = GetValue("DontuseyourAccountforbulkSendingifitsbrandnew");

	public static string PleaseConfirm = GetValue("PleaseConfirm");

	public static string Afterobtainingthelistofcommunitymembers = GetValue("Afterobtainingthelistofcommunitymembers");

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

	public static string ImportNumberinSender = GetValue("ImportNumberinSender");

	public static string QuickFilter = GetValue("QuickFilter");

	public static string Unknown = GetValue("Unknown");

	public static string SkipFiltaringandsendMessagewithoutcheckingnumber = GetValue("SkipFiltaringandsendMessagewithoutcheckingnumber");

	public static string Thissoftwaredoesnothaveitsowngroupdatabase = GetValue("Thissoftwaredoesnothaveitsowngroupdatabase");

	public static string ItisrecommendedtotrygenerickeywordsinEnglishsuchas = GetValue("ItisrecommendedtotrygenerickeywordsinEnglishsuchas");

	public static string TagAllMemberswithmessage = GetValue("TagAllMemberswithmessage");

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

	public static string FilterNumbersBeforeSendingMessages = GetValue("FilterNumbersBeforeSendingMessages");

	public static string ExportAll = GetValue("ExportAll");

	public static string ExportAvailable = GetValue("ExportAvailable");

	public static string DeleteAllRows = GetValue("DeleteAllRows");

	public static string NoteRightClicktoanyaccounttosentitasprimary = GetValue("NoteRightClicktoanyaccounttosentitasprimary");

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

	public static string UnfortunatelywithfilesyoucanonlyplaceTwobuttons = GetValue("UnfortunatelywithfilesyoucanonlyplaceTwobuttons");

	public static string General = GetValue("General");

	public static string MessageSending = GetValue("MessageSending");

	public static string GoogleMapExtractor = GetValue("GoogleMapExtractor");

	public static string GoogleMapUI = GetValue("GoogleMapUI");

	public static string NEWUI = GetValue("NEWUI");

	public static string datawillbescrappedacordingtonewGoogleMapUI = GetValue("datawillbescrappedacordingtonewGoogleMapUI");

	public static string OldClassicUI = GetValue("OldClassicUI");

	public static string datawillbescrappedacordingtooldClassicgooglemapUI = GetValue("datawillbescrappedacordingtooldClassicgooglemapUI");

	public static string IntheGoogleMapNewUInewdataloadedafterpagescroll = GetValue("IntheGoogleMapNewUInewdataloadedafterpagescroll");

	public static string State = GetValue("State");

	public static string City = GetValue("City");

	public static string GrabEmailIdaftercompletinfetchingalldata = GetValue("GrabEmailIdaftercompletinfetchingalldata");

	public static string GettignEmailIds = GetValue("GettignEmailIds");

	public static string Setting = GetValue("Setting");

	public static string Applythisproxytoselectedaccount = GetValue("Applythisproxytoselectedaccount");

	public static string AccountSettings = GetValue("AccountSettings");

	public static string Proxy = GetValue("Proxy");

	public static string ProxyServer = GetValue("ProxyServer");

	public static string Port = GetValue("Port");

	public static string UserName = GetValue("UserName");

	public static string Password = GetValue("Password");

	public static string TestConnection = GetValue("TestConnection");

	public static string Pleaseproviderequiredinputs = GetValue("Pleaseproviderequiredinputs");

	public static string Connecting = GetValue("Connecting");

	public static string ProxySettingsaresavedSuccessfully = GetValue("ProxySettingsaresavedSuccessfully");

	public static string BulkGroupLinksVerify = GetValue("BulkGroupLinksVerify");

	public static string GroupLinks = GetValue("GroupLinks");

	public static string LinkCheck = GetValue("LinkCheck");

	public static string MembersCount = GetValue("MembersCount");

	public static string Participants = GetValue("Participants");

	public static string IsAnnouncementGroup = GetValue("IsAnnouncementGroup");

	public static string Paste = GetValue("Paste");

	public static string RemoveDuplicate = GetValue("RemoveDuplicate");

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

	public static string DataExtractors = GetValue("DataExtractors");

	public static string Grouptools = GetValue("Grouptools");

	public static string AutomationsFiltrations = GetValue("AutomationsFiltrations");

	public static string LeadGenerationtools = GetValue("LeadGenerationtools");

	public static string ErrorClickonStartButtonagain = GetValue("ErrorClickonStartButtonagain");

	public static string NoPollsfound = GetValue("NoPollsfound");

	public static string Copy = GetValue("Copy");

	public static string SafeModeInstruction2 = GetValue("SafeModeInstruction2");

	public static string NewVersionAvailable = GetValue("NewVersionAvailable");

	public static string Pleaseuselatestversionforseamless = GetValue("Pleaseuselatestversionforseamless");

	public static string DefaultGoogleSearch = GetValue("DefaultGoogleSearch");

	public static string GrabChatListThisfeatureusesyourWhatsAppWebbrowser = GetValue("GrabChatListThisfeatureusesyourWhatsAppWebbrowser");

	public static string Verifying = GetValue("Verifying");

	public static string PasteInFirstBox = GetValue("PasteInFirstBox");

	public static string ThemeCustomization = GetValue("ThemeCustomization");

	public static string Colors = GetValue("Colors");

	public static string Theme = GetValue("Theme");

	public static string Preview = GetValue("Preview");

	public static string Dark = GetValue("Dark");

	public static string Light = GetValue("Light");

	public static string Accent = GetValue("Accent");

	public static string TextShade = GetValue("TextShade");

	public static string LightTheme = GetValue("LightTheme");

	public static string DarkTheme = GetValue("DarkTheme");

	public static string BlackText = GetValue("BlackText");

	public static string WhiteText = GetValue("WhiteText");

	public static string Reset = GetValue("Reset");

	public static string ThemeSaved = GetValue("ThemeSaved");

	public static string ThemeSavedMessage = GetValue("ThemeSavedMessage");

	public static string AppNameLabel = GetValue("AppNameLabel");

	public static string DataFolderNameLabel = GetValue("DataFolderNameLabel");

	public static string ApplicationGroup = GetValue("ApplicationGroup");

	public static string PurchaseCode = Config.PurchaseCode;

	public static List<LanguageModel> dict;

	private static Dictionary<string, string> languageValues;

	public static string SoftwareVersion = "5.0.7";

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
