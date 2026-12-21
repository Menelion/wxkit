using WxKit.Interop;

namespace WxKit;

public unsafe partial class TextValidator {
	/// <summary>Returns what is wrong with a value, for the user, or null when it's valid. Wraps IsValid.</summary>
	public string? GetError(string value) {
		ArgumentNullException.ThrowIfNull(value);
		string error;
		fixed (char* text = value) error = NativeString.Take(WxKitNative.TextValidatorIsValid(Native, text, NativeString.Length(value)));
		return error.Length > 0 ? error : null;
	}
}
