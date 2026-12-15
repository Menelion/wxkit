namespace WxKit.Generator.Binding;

// A long goes through the shim's OutLong, since a C long is 32 bits on Windows.
internal sealed class OutConversion(string suffix, string cType, string csharpType, bool isLong) : Conversion {
	public static OutConversion Int { get; } = new("OutInt", "int32_t", "int", isLong: false);

	public static OutConversion Long { get; } = new("OutLong", "int64_t", "long", isLong: true);

	public static OutConversion Index { get; } = new("OutLong", "int64_t", "long", isLong: true) { IsIndex = true };

	private bool IsIndex { get; init; }

	public static OutConversion Double { get; } = new("OutDouble", "double", "double", isLong: false);

	public override string Suffix => suffix;

	public override string Fallback => "0";

	public override IEnumerable<string> CParameters(string name) => [$"{cType}* {name}"];

	public override string ToCpp(string name) => isLong ? $"wxk::OutLong{{{name}}}" : name;

	public override string CallbackParameterCType => $"{cType}*";

	public override string CallbackParameterInteropType => $"{csharpType}*";

	public override string ToCallbackArgument(string name) => name;

	// A long is 32 bits on Windows, so its pointer can't be passed on as an int64_t's.
	public bool CanCallBack => !isLong;

	public override IEnumerable<string> InteropParameters(string name) => [$"{csharpType}* {name}"];

	public override string ManagedType(bool nullable) => "out " + (IsIndex ? "int" : csharpType);

	public override string? Prepare(string name) => IsIndex ? $"{csharpType} {Wide(name)} = 0;" : $"{name} = 0;";

	public override string? Fixed(string name) => IsIndex ? null : $"fixed ({csharpType}* {Pointer(name)} = &{name})";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => [IsIndex ? "&" + Wide(name) : Pointer(name)];

	public override string? Finish(string name) => IsIndex ? $"{name} = checked((int){Wide(name)});" : null;

	private static string Wide(string name) => name.TrimStart('@') + "Wide";

	private static string Pointer(string name) => name.TrimStart('@') + "Pointer";
}

internal sealed class CallbackOutConversion(string cppType, string cType, string interopType, bool byReference) : Conversion {
	public override string Suffix => "Out" + interopType.TrimEnd('*');

	public override string Fallback => "{}";

	public override string ManagedType(bool nullable) => interopType + "*";

	public override string CallbackParameterCType => cType + "*";

	public override string CallbackParameterInteropType => interopType + "*";

	public override string ToCallbackArgument(string name) => $"wxk::CallbackOut<{cppType}, {cType}>{{{(byReference ? "&" : string.Empty)}{name}}}";
}

internal sealed class CallbackLentConversion(string cType, string interopType, string argumentFormat) : Conversion {
	public override string Suffix => interopType.TrimEnd('*');

	public override string Fallback => "nullptr";

	public override string ManagedType(bool nullable) => interopType;

	public override string CallbackParameterCType => cType;

	public override string CallbackParameterInteropType => interopType;

	public override string ToCallbackArgument(string name) => string.Format(System.Globalization.CultureInfo.InvariantCulture, argumentFormat, name);
}
