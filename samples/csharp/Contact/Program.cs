using Contact;
using WxKit;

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
