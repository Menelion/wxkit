using System.Diagnostics.CodeAnalysis;
using WxKit.Interop;

namespace WxKit;

/// <summary>
/// Passwords, tokens, and other secrets the system keeps encrypted for the user, each under a
/// service name with a user name: Credential Manager on Windows, and the keychain on macOS. Wraps
/// wxSecretStore.
/// </summary>
/// <remarks>
/// A service name holds one user name and its secret, and saving under it replaces them. Make it
/// unique to the application, such as "Example Mail: imap.example.com", since other applications
/// share the store, and the user may see it in the system's list. Linux has no store in WxKit, since
/// libsecret would then be a library every application needed, so <see cref="IsAvailable"/> is false
/// there. The first use on macOS may ask the user to allow the application into the keychain, so it
/// can take a while.
/// </remarks>
public static unsafe class SecretStore {
	/// <summary>Whether the system's store can be used.</summary>
	public static bool IsAvailable => UnavailableReason is null;

	/// <summary>Why the store can't be used, for the user, or null when it can.</summary>
	public static string? UnavailableReason {
		get {
			Application.VerifyAccessOrNotRunning();
			WxkString* reason = WxKitNative.SecretStoreGetUnavailableReason();
			return reason is null ? null : NativeString.Take(reason);
		}
	}

	/// <summary>
	/// Saves a secret and its user name under a service name, in place of what it held. Throws
	/// <see cref="InvalidOperationException"/> when the store can't be used or doesn't save it.
	/// </summary>
	public static void Save(string service, string userName, string secret) {
		ArgumentException.ThrowIfNullOrEmpty(service);
		ArgumentNullException.ThrowIfNull(userName);
		ArgumentNullException.ThrowIfNull(secret);
		Application.VerifyAccessOrNotRunning();
		byte saved;
		WxkString* error;
		fixed (char* serviceText = service)
		fixed (char* userText = userName)
		fixed (char* secretText = secret) saved = WxKitNative.SecretStoreSave(serviceText, NativeString.Length(service), userText, NativeString.Length(userName), secretText, NativeString.Length(secret), &error);
		string why = NativeString.Take(error);
		if (saved == 0) throw new InvalidOperationException(why.Length > 0 ? why : UnavailableReason ?? $"The secret for '{service}' could not be saved.");
	}

	/// <summary>
	/// Gets the secret and user name saved under a service name. Returns false when none is, and
	/// throws <see cref="InvalidOperationException"/> when the store can't be read.
	/// </summary>
	public static bool TryLoad(string service, [NotNullWhen(true)] out string? userName, [NotNullWhen(true)] out string? secret) {
		ArgumentException.ThrowIfNullOrEmpty(service);
		Application.VerifyAccessOrNotRunning();
		byte loaded;
		WxkString* user;
		WxkString* value;
		WxkString* error;
		fixed (char* serviceText = service) loaded = WxKitNative.SecretStoreLoad(serviceText, NativeString.Length(service), &user, &value, &error);
		string why = NativeString.Take(error);
		userName = loaded == 0 ? null : NativeString.Take(user);
		secret = loaded == 0 ? null : NativeString.Take(value);
		if (why.Length > 0) throw new InvalidOperationException(why);
		return loaded != 0;
	}

	/// <summary>
	/// Deletes the secret saved under a service name. Returns false when none was, and throws
	/// <see cref="InvalidOperationException"/> when the store can't delete it.
	/// </summary>
	public static bool Delete(string service) {
		ArgumentException.ThrowIfNullOrEmpty(service);
		Application.VerifyAccessOrNotRunning();
		byte deleted;
		WxkString* error;
		fixed (char* serviceText = service) deleted = WxKitNative.SecretStoreDelete(serviceText, NativeString.Length(service), &error);
		string why = NativeString.Take(error);
		if (why.Length > 0) throw new InvalidOperationException(why);
		return deleted != 0;
	}
}
