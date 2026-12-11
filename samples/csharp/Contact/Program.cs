using Contact;
using WxKit;

// A frame described in XRC, as a designer such as wxFormBuilder writes it, rather than in code.
// The ContactWindow class makes it and gives its controls as typed properties. With --smoke, the
// sample fills the form in and closes, so CI can check that a published executable makes it.
bool smoke = args is ["--smoke"];
return Application.Run(() => {
	ContactWindow contact = ContactWindow.Create();
	contact.Connect();
	contact.Frame.Show();
	contact.Name.SetFocus();
	if (smoke) {
		Application.Post(() => {
			contact.Name.Value = "Ada";
			contact.Message.Value = "Hello.";
			if (!contact.Send.IsEnabled || !contact.Summary.StartsWith("A question from Ada", StringComparison.Ordinal)) throw new InvalidOperationException("The form did not fill in.");
			contact.Frame.Close(force: true);
		});
	}
});
