#include "shim.h"

#include <memory>

namespace {

// Clones, which windows hold, keep the .NET object alive; the original doesn't, so it can be collected.
struct ValidatorState {
	wxk_ValidateCallback validate;
	wxk_TransferCallback toWindow;
	wxk_TransferCallback fromWindow;
	wxk_Callback retain;
	wxk_Callback release;
	wxk_Callback onFree;
	void* userdata;

	ValidatorState(wxk_ValidateCallback validate, wxk_TransferCallback toWindow, wxk_TransferCallback fromWindow, wxk_Callback retain, wxk_Callback release, wxk_Callback onFree, void* userdata)
		: validate(validate), toWindow(toWindow), fromWindow(fromWindow), retain(retain), release(release), onFree(onFree), userdata(userdata) {}

	ValidatorState(const ValidatorState&) = delete;
	ValidatorState& operator=(const ValidatorState&) = delete;

	~ValidatorState() {
		onFree(userdata);
	}
};

class ManagedValidator final : public wxValidator {
public:
	explicit ManagedValidator(std::shared_ptr<ValidatorState> state) : _state(std::move(state)), _isClone(false) {}

	ManagedValidator(const ManagedValidator& other) : wxValidator(other), _state(other._state), _isClone(true) {
		_state->retain(_state->userdata);
	}

	~ManagedValidator() override {
		if (_isClone) _state->release(_state->userdata);
	}

	wxObject* Clone() const override {
		return new ManagedValidator(*this);
	}

	bool Validate(wxWindow* parent) override {
		return _state->validate(_state->userdata, wxk::Wrap(GetWindow()), wxk::Wrap(parent)) != 0;
	}

	bool TransferToWindow() override {
		return _state->toWindow(_state->userdata, wxk::Wrap(GetWindow())) != 0;
	}

	bool TransferFromWindow() override {
		return _state->fromWindow(_state->userdata, wxk::Wrap(GetWindow())) != 0;
	}

private:
	std::shared_ptr<ValidatorState> _state;
	bool _isClone;
};

} // namespace

WXK_FUNCTION(wxk_Object*) wxk_ManagedValidator_new(wxk_ValidateCallback validate, wxk_TransferCallback toWindow, wxk_TransferCallback fromWindow, wxk_Callback retain, wxk_Callback release, wxk_Callback onFree, void* userdata) noexcept {
	return wxk::Guard<wxk_Object*>(nullptr, [&] {
		auto state = std::make_shared<ValidatorState>(validate, toWindow, fromWindow, retain, release, onFree, userdata);
		wxObject* validator = new ManagedValidator(std::move(state));
		return wxk::Wrap(validator);
	});
}

WXK_FUNCTION(void) wxk_Window_SetValidator(wxk_Window* window, wxk_Object* validator) noexcept {
	// wxDefaultValidator clones to nothing, which removes the validator.
	wxk::Guard([&] { wxk::Unwrap(window)->SetValidator(validator != nullptr ? *static_cast<const wxValidator*>(wxk::Unwrap(validator)) : wxDefaultValidator); });
}
