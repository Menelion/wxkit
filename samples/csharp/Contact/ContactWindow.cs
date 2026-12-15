using WxKit;

namespace Contact;

// WxKit's source generator writes the rest from Contact.xrc: a property for each named control and menu item.
[Xrc("Contact.xrc", "contact_frame")]
internal sealed partial class ContactWindow {
	public string Summary => $"{Topic.StringSelection} from {Name.Value.Trim()}{(Reply.IsChecked ? ", who would like a reply" : "")}:\n\n{Message.Value.Trim()}";

	public void Connect() {
		Name.TextChanged += (_, _) => Update();
		Message.TextChanged += (_, _) => Update();
		Send.Click += (_, _) => {
			MessageBox.Show(Summary, "Sent", MessageDialogStyle.Ok | MessageDialogStyle.IconInformation, Frame);
			Message.Clear();
		};
		MenuBar menuBar = Frame.MenuBar!;
		menuBar.FindItem(AboutItemId)!.Click += (_, _) => MessageBox.Show("A WxKit sample, whose frame is described in XRC.", "About Contact", MessageDialogStyle.Ok | MessageDialogStyle.IconInformation, Frame);
		menuBar.FindItem(StandardId.Exit)!.Click += (_, _) => Frame.Close();
	}

	private void Update() => Send.IsEnabled = Name.Value.Trim().Length > 0 && Message.Value.Trim().Length > 0;
}
