#include "shim.h"

#include <wx/aboutdlg.h>

namespace {

void AddPeople(const wxk_StringArray* people, void (wxAboutDialogInfo::*add)(const wxString&), wxAboutDialogInfo& info) {
	if (people == nullptr) return;
	for (const wxString& person : *wxk::Unwrap(const_cast<wxk_StringArray*>(people))) (info.*add)(person);
}

}

WXK_FUNCTION(void) wxk_AboutBox_Show(const wxk_AboutInfo* about, wxk_Window* parent) noexcept {
	// Taken before Guard, so they are freed whatever wxWidgets does.
	const wxString name = wxk::TakeString(about->name);
	const wxString version = wxk::TakeString(about->version);
	const wxString longVersion = wxk::TakeString(about->longVersion);
	const wxString description = wxk::TakeString(about->description);
	const wxString copyright = wxk::TakeString(about->copyright);
	const wxString license = wxk::TakeString(about->license);
	const wxString webSite = wxk::TakeString(about->webSite);
	const wxString webSiteDescription = wxk::TakeString(about->webSiteDescription);
	wxk::Guard([&] {
		wxAboutDialogInfo info;
		if (!name.empty()) info.SetName(name);
		if (!version.empty()) info.SetVersion(version, longVersion);
		if (!description.empty()) info.SetDescription(description);
		if (!copyright.empty()) info.SetCopyright(copyright);
		if (!license.empty()) info.SetLicence(license);
		if (!webSite.empty()) info.SetWebSite(webSite, webSiteDescription);
		AddPeople(about->developers, &wxAboutDialogInfo::AddDeveloper, info);
		AddPeople(about->docWriters, &wxAboutDialogInfo::AddDocWriter, info);
		AddPeople(about->artists, &wxAboutDialogInfo::AddArtist, info);
		AddPeople(about->translators, &wxAboutDialogInfo::AddTranslator, info);
		if (about->icon != nullptr) info.SetIcon(*static_cast<const wxIcon*>(wxk::Unwrap(const_cast<wxk_Object*>(about->icon))));
		wxAboutBox(info, wxk::Unwrap(parent));
	});
}
