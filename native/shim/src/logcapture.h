#pragma once

#include <vector>

#include <wx/log.h>

namespace wxk {

// Keeps what wxWidgets logs, which would show a message box, for an exception's message.
class LogCapture final : public wxLog {
public:
	LogCapture() : previous(wxLog::SetActiveTarget(this)) {}
	LogCapture(const LogCapture&) = delete;
	LogCapture& operator=(const LogCapture&) = delete;
	~LogCapture() override { wxLog::SetActiveTarget(previous); }

	wxString Text() const {
		wxString text;
		for (const Record& record : records) {
			if (record.level > wxLOG_Warning) continue;
			if (!text.empty()) text << '\n';
			text << record.message;
		}
		return text;
	}

	void Replay() {
		wxLog::SetActiveTarget(previous);
		for (const Record& record : records) wxLog::OnLog(record.level, record.message, record.info);
		records.clear();
		wxLog::SetActiveTarget(this);
	}

protected:
	void DoLogRecord(wxLogLevel level, const wxString& message, const wxLogRecordInfo& info) override { records.push_back({level, message, info}); }

private:
	struct Record {
		wxLogLevel level;
		wxString message;
		wxLogRecordInfo info;
	};

	wxLog* previous;
	std::vector<Record> records;
};

} // namespace wxk
