using WxKit.Interop;

namespace WxKit;

/// <summary>What a <see cref="TextCtrl"/> checks as the user types. Wraps wxTextProofOptions.</summary>
public sealed record TextProofOptions {
	/// <summary>Whether it marks misspelled words.</summary>
	public bool SpellCheck { get; init; }

	/// <summary>Whether it marks mistakes in grammar, which only macOS does.</summary>
	public bool GrammarCheck { get; init; }
}

public unsafe partial class TextCtrl {
	/// <summary>
	/// What the control checks as the user types, or null when it checks nothing, as it does until
	/// this is set, except on macOS, where it starts with what the user chose for every application. On
	/// Windows, the control has to be made with <see cref="TextCtrlStyle.Rich2"/>, and on macOS with
	/// <see cref="TextCtrlStyle.MultiLine"/>. Linux checks nothing, so it stays null there. Wraps
	/// EnableProofCheck and GetProofCheckOptions.
	/// </summary>
	public TextProofOptions? ProofCheck {
		get {
			byte spelling, grammar;
			WxKitNative.TextCtrlGetProofCheck(Native, &spelling, &grammar);
			return (spelling | grammar) == 0 ? null : new TextProofOptions { SpellCheck = spelling != 0, GrammarCheck = grammar != 0 };
		}
		set => WxKitNative.TextCtrlSetProofCheck(Native, value is { SpellCheck: true } ? (byte)1 : (byte)0, value is { GrammarCheck: true } ? (byte)1 : (byte)0);
	}
}
