using WxKit;

namespace Contact;

// The frame Contact.xrc describes. WxKit's source generator writes the rest of this class, which
// embeds the file, makes the frame with Create, and gives each named control as a property of its
// type: m_name is Name, a TextCtrl, and m_send is Send, a Button.
[Xrc("Contact.xrc", "contact_frame")]
internal sealed partial class ContactWindow {
	// What the form's controls say, as the message it would send.
	public string Summary => $"{Topic.StringSelection} from {Name.Value.Trim()}{(Reply.IsChecked ? ", who would like a reply" : "")}:\n\n{Message.Value.Trim()}";

	// Sending needs a name and a message.
	public void Connect() {
		Name.TextChanged += (_, _) => Update();
		Message.TextChanged += (_, _) => Update();
		Send.Click += (_, _) => {
			MessageBox.Show(Summary, "Sent", MessageDialogStyle.Ok | MessageDialogStyle.IconInformation, Frame);
			Message.Clear();
		};
		// XRC gives each named menu item an id, which the generated class gives as a property.
		MenuBar menuBar = Frame.MenuBar!;
		menuBar.FindItem(AboutItemId)!.Click += (_, _) => MessageBox.Show("A WxKit sample, whose frame is described in XRC.", "About Contact", MessageDialogStyle.Ok | MessageDialogStyle.IconInformation, Frame);
		menuBar.FindItem(StandardId.Exit)!.Click += (_, _) => Frame.Close();
	}

	private void Update() => Send.IsEnabled = Name.Value.Trim().Length > 0 && Message.Value.Trim().Length > 0;
}
