namespace WxKit.Generator.Binding;

// Managed code names WxKit's types with global::WxKit, since a generated member can hide one,
// as Pen's Color property hides the Color type.
internal abstract class Conversion {
	/// <summary>A short name used to tell overloads apart, such as String or Int.</summary>
	public abstract string Suffix { get; }

	public virtual IEnumerable<string> CParameters(string name) => throw OnlyReturned();

	public virtual string ToCpp(string name) => throw OnlyReturned();

	public virtual string CReturnType => throw OnlyPassed();

	public virtual string FromCpp(string expression) => throw OnlyPassed();

	/// <summary>What the shim returns when wxWidgets throws.</summary>
	public abstract string Fallback { get; }

	public virtual IEnumerable<string> InteropParameters(string name) => throw OnlyReturned();

	public virtual string InteropReturnType => throw OnlyPassed();

	public abstract string ManagedType(bool nullable);

	/// <summary>The managed type of a value coming back, which can be more specific than the type going in.</summary>
	public virtual string ManagedReturnType(bool nullable) => ManagedType(nullable);

	/// <summary>The C type a director's callback returns this as, or null when a callback cannot return it.</summary>
	public virtual string? CallbackCType => null;

	public virtual string CallbackParameterCType => CReturnType;

	public virtual string CallbackParameterInteropType => InteropReturnType;

	public virtual string ToCallbackArgument(string name) => FromCpp(name);

	public virtual string CallbackInteropType => InteropReturnType;

	/// <summary>C++ that turns what a callback returned into the C++ value.</summary>
	public virtual string FromCallback(string expression) => expression;

	/// <summary>C# that turns the managed value into what a callback returns.</summary>
	public virtual string ToCallback(string expression) => expression;

	/// <summary>A null check, for parameters that cannot be null.</summary>
	public virtual string? Check(string name, bool nullable) => null;

	/// <summary>A fixed statement the call needs, such as pinning a string.</summary>
	public virtual string? Fixed(string name) => null;

	/// <summary>A statement the call needs before it, such as building a native copy of a list.</summary>
	public virtual string? Prepare(string name) => null;

	/// <summary>A statement after the call, such as reading a list the call filled into an out parameter.</summary>
	public virtual string? Finish(string name) => null;

	public virtual IEnumerable<string> InteropArguments(string name, bool nullable) => throw OnlyReturned();

	public virtual string ManagedReturn(string expression) => throw OnlyPassed();

	/// <summary>Whether an object of this type can be null, so a default of nullptr can be written as null.</summary>
	public virtual bool AcceptsNull => false;

	private InvalidOperationException OnlyPassed() => new($"A {GetType().Name} is only a parameter.");

	private InvalidOperationException OnlyReturned() => new($"A {GetType().Name} is only a return.");
}
