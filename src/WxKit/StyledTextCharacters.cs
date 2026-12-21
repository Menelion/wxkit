using System.Text;
using WxKit.Interop;

namespace WxKit;

public unsafe partial class StyledTextEventArgs {
	/// <summary>The character a CharAdded event is about, or the one that completed a word in an AutoCompleteSelected or AutoCompleteCompleted event. Wraps GetKey.</summary>
	public Rune Character => Rune.TryCreate(WxKitNative.StyledTextEventGetKey(Handle), out Rune character) ? character : Rune.ReplacementChar;
}
