namespace HelloWhats.Model;

public class IncommingMessageModel
{
	public string body { get; set; }

	public string from { get; set; }

	public string notifyName { get; set; }

	public string self { get; set; }

	public IDModel id { get; set; }

	public string author { get; set; }
}
