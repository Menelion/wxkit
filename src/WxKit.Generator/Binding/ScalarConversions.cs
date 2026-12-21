namespace WxKit.Generator.Binding;

internal sealed class VoidConversion : Conversion {
	public static VoidConversion Instance { get; } = new();

	public override string Suffix => "Void";

	public override string? CallbackCType => "void";

	public override string CReturnType => "void";

	public override string Fallback => string.Empty;

	public override string InteropReturnType => "void";

	public override string FromCpp(string expression) => expression;

	public override string ManagedType(bool nullable) => "void";

	public override string ManagedReturn(string expression) => expression;
}

// A C bool's size is not guaranteed to match what .NET expects, so booleans cross as one byte.
internal sealed class BoolConversion : Conversion {
	public static BoolConversion Instance { get; } = new();

	public override string Suffix => "Bool";

	public override string? CallbackCType => "uint8_t";

	public override string FromCallback(string expression) => $"{expression} != 0";

	public override string ToCallback(string expression) => $"{expression} ? (byte)1 : (byte)0";

	public override string CReturnType => "uint8_t";

	public override string Fallback => "0";

	public override string InteropReturnType => "byte";

	public override IEnumerable<string> CParameters(string name) => [$"uint8_t {name}"];

	public override string ToCpp(string name) => $"{name} != 0";

	public override string FromCpp(string expression) => $"({expression}) ? 1 : 0";

	public override IEnumerable<string> InteropParameters(string name) => [$"byte {name}"];

	public override string ManagedType(bool nullable) => "bool";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => [$"{name} ? (byte)1 : (byte)0"];

	public override string ManagedReturn(string expression) => $"{expression} != 0";
}

/// <summary>A number with the same form in C and C#, such as int32_t and int.</summary>
internal sealed class NumberConversion(string suffix, string cType, string cppType, string csharpType) : Conversion {
	public static NumberConversion Int { get; } = new("Int", "int32_t", "int", "int");

	public static NumberConversion Long { get; } = new("Long", "int64_t", "long", "long");

	public static NumberConversion Index { get; } = new("Int", "int32_t", "long", "int");

	public static NumberConversion Double { get; } = new("Double", "double", "double", "double");

	public static NumberConversion Float { get; } = new("Float", "float", "float", "float");

	public static NumberConversion Byte { get; } = new("Byte", "uint8_t", "unsigned char", "byte");

	public static NumberConversion ItemData { get; } = new("Long", "int64_t", "wxUIntPtr", "long");

	public override string Suffix => suffix;

	public override string? CallbackCType => cType;

	public override string FromCallback(string expression) => $"static_cast<{cppType}>({expression})";

	public override string CReturnType => cType;

	public override string Fallback => "0";

	public override string InteropReturnType => csharpType;

	public override IEnumerable<string> CParameters(string name) => [$"{cType} {name}"];

	public override string ToCpp(string name) => $"static_cast<{cppType}>({name})";

	public override string FromCpp(string expression) => $"static_cast<{cType}>({expression})";

	public override IEnumerable<string> InteropParameters(string name) => [$"{csharpType} {name}"];

	public override string ManagedType(bool nullable) => csharpType;

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => [name];

	public override string ManagedReturn(string expression) => expression;
}

/// <summary>
/// A number the managed API shows as an enum, such as a style or an orientation. When the C++
/// parameter is an enum itself, <paramref name="cppType"/> names it, so the shim casts to it.
/// </summary>
internal sealed class EnumConversion(string enumName, NumberConversion number, string? cppType = null) : Conversion {
	public string EnumName { get; } = enumName;

	/// <summary>The C++ enum, when the parameter is one, such as wxItemKind.</summary>
	public string? CppType { get; } = cppType;

	public override string Suffix => EnumName;

	public override string? CallbackCType => number.CallbackCType;

	public override string FromCallback(string expression) => CppType is null ? number.FromCallback(expression) : $"static_cast<{CppType}>({expression})";

	public override string ToCallback(string expression) => $"({number.ManagedType(false)}){expression}";

	public override string CReturnType => number.CReturnType;

	public override string Fallback => "0";

	public override string InteropReturnType => number.InteropReturnType;

	public override IEnumerable<string> CParameters(string name) => number.CParameters(name);

	public override string ToCpp(string name) => CppType is null ? number.ToCpp(name) : $"static_cast<{CppType}>({name})";

	public override string FromCpp(string expression) => number.FromCpp(expression);

	public override IEnumerable<string> InteropParameters(string name) => number.InteropParameters(name);

	public override string ManagedType(bool nullable) => EnumName;

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => [$"({number.ManagedType(false)}){name}"];

	public override string ManagedReturn(string expression) => $"({EnumName}){expression}";

	public NumberConversion Number => number;
}

/// <summary>
/// A number of milliseconds, which is a TimeSpan in the managed API, and the number everywhere else.
/// Where a number means forever, as Scintilla's SC_TIME_FOREVER does, Timeout.InfiniteTimeSpan is it.
/// </summary>
internal sealed class MillisecondsConversion(Conversion number, int? forever = null) : Conversion {
	public override string Suffix => "TimeSpan";

	public override string CReturnType => number.CReturnType;

	public override string Fallback => number.Fallback;

	public override string InteropReturnType => number.InteropReturnType;

	public override IEnumerable<string> CParameters(string name) => number.CParameters(name);

	public override string ToCpp(string name) => number.ToCpp(name);

	public override string FromCpp(string expression) => number.FromCpp(expression);

	public override IEnumerable<string> InteropParameters(string name) => number.InteropParameters(name);

	public override string ManagedType(bool nullable) => "TimeSpan";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => number.InteropArguments(forever is int value ? $"{name} == global::System.Threading.Timeout.InfiniteTimeSpan ? {value} : checked(({number.InteropReturnType}){name}.TotalMilliseconds)" : $"checked(({number.InteropReturnType}){name}.TotalMilliseconds)", nullable);

	public override string ManagedReturn(string expression) => forever is int value ? $"{number.ManagedReturn(expression)} switch {{ {value} => global::System.Threading.Timeout.InfiniteTimeSpan, var milliseconds => TimeSpan.FromMilliseconds(milliseconds) }}" : $"TimeSpan.FromMilliseconds({number.ManagedReturn(expression)})";
}

/// <summary>
/// A value that wxWidgets takes after whether to use it, as Scintilla's SetSelBackground(bool
/// useSetting, const wxColour&amp; back) does, which is null in the managed API when it isn't used.
/// The flag still crosses, ahead of the value, so the shim's function takes both, and the value
/// crosses as its default when it isn't used, since wxWidgets asserts on an invalid color even then.
/// </summary>
internal sealed class UseSettingConversion(Conversion value) : Conversion {
	public override string Suffix => value.Suffix;

	public override string CReturnType => value.CReturnType;

	public override string Fallback => value.Fallback;

	public override string InteropReturnType => value.InteropReturnType;

	public override IEnumerable<string> CParameters(string name) => [$"uint8_t {name}Used", .. value.CParameters(name)];

	public override string ToCpp(string name) => $"{name}Used != 0, {value.ToCpp(name)}";

	public override string FromCpp(string expression) => value.FromCpp(expression);

	public override IEnumerable<string> InteropParameters(string name) => [$"byte {name}Used", .. value.InteropParameters(name)];

	public override string ManagedType(bool nullable) => value.ManagedType(true).EndsWith('?') ? value.ManagedType(true) : value.ManagedType(true) + "?";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => [$"{name} is not null ? (byte)1 : (byte)0", .. value.InteropArguments($"{name}.GetValueOrDefault()", nullable)];

	public override string ManagedReturn(string expression) => value.ManagedReturn(expression);

	public override bool AcceptsNull => true;
}

/// <summary>An index wxWidgets would ignore when it's wrong, so WxKit checks it.</summary>
internal sealed class CheckedIndexConversion(NumberConversion number, string count) : Conversion {
	public override string Suffix => number.Suffix;

	public override string Fallback => number.Fallback;

	public override IEnumerable<string> CParameters(string name) => number.CParameters(name);

	public override string ToCpp(string name) => number.ToCpp(name);

	public override IEnumerable<string> InteropParameters(string name) => number.InteropParameters(name);

	public override string ManagedType(bool nullable) => number.ManagedType(nullable);

	public override string? Check(string name, bool nullable) => $"IndexCheck.ThrowIfOutside({name}, {count});";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => number.InteropArguments(name, nullable);
}

/// <summary>A number that is null for none, which wxWidgets gives and takes as -1, such as the index of an image.</summary>
internal sealed class NullableIndexConversion(NumberConversion number) : Conversion {
	public override string Suffix => number.Suffix;

	public override string? CallbackCType => number.CallbackCType;

	public override string FromCallback(string expression) => number.FromCallback(expression);

	public override string ToCallback(string expression) => $"{expression} ?? -1";

	public override string CReturnType => number.CReturnType;

	public override string Fallback => "-1";

	public override string InteropReturnType => number.InteropReturnType;

	public override IEnumerable<string> CParameters(string name) => number.CParameters(name);

	public override string ToCpp(string name) => number.ToCpp(name);

	public override string FromCpp(string expression) => number.FromCpp(expression);

	public override IEnumerable<string> InteropParameters(string name) => number.InteropParameters(name);

	public override string ManagedType(bool nullable) => number.ManagedType(nullable) + "?";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => number.InteropArguments($"{name} ?? -1", nullable);

	public override string ManagedReturn(string expression) => $"{number.ManagedReturn(expression)} is >= 0 and int found ? found : null";

	public override bool AcceptsNull => true;
}

/// <summary>Two positions in a control's text, or a position and a length, as a Range, whose indexes can count from the end.</summary>
internal sealed class RangeConversion(Conversion first, Conversion second, string length, bool isLength) : Conversion {
	public override string Suffix => first.Suffix + second.Suffix;

	public override string Fallback => "0";

	public override IEnumerable<string> CParameters(string name) => [.. first.CParameters(name + "Start"), .. second.CParameters(name + "End")];

	public override string ToCpp(string name) => $"{first.ToCpp(name + "Start")}, {second.ToCpp(name + "End")}";

	public override IEnumerable<string> InteropParameters(string name) => [.. first.InteropParameters(name + "Start"), .. second.InteropParameters(name + "End")];

	public override string ManagedType(bool nullable) => "Range";

	public override string? Prepare(string name) => $"(int {name}Start, int {name}End) = TextRanges.Resolve({name}, this, static control => control.{length});";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => [.. first.InteropArguments(name + "Start", nullable), .. second.InteropArguments(isLength ? $"{name}End - {name}Start" : name + "End", nullable)];
}

/// <summary>A wxDateTime, which every wxWidgets member the generator binds uses for a date alone.</summary>
internal sealed class DateConversion : Conversion {
	public static DateConversion Instance { get; } = new();

	public override string Suffix => "DateTime";

	public override string CReturnType => "wxk_DateTime";

	public override string Fallback => "wxk_DateTime{0, 0, 0, 0, 0, 0, 0, 0}";

	public override string InteropReturnType => "WxkDateTime";

	public override IEnumerable<string> CParameters(string name) => [$"wxk_DateTime {name}"];

	public override string ToCpp(string name) => $"wxk::FromDateTime({name})";

	public override string FromCpp(string expression) => $"wxk::ToDateTime({expression})";

	public override IEnumerable<string> InteropParameters(string name) => [$"WxkDateTime {name}"];

	public override string ManagedType(bool nullable) => "DateOnly?";

	public override IEnumerable<string> InteropArguments(string name, bool nullable) => [$"global::WxKit.NativeDateTime.ToNative({name})"];

	public override string ManagedReturn(string expression) => $"global::WxKit.NativeDateTime.DateFromNative({expression})";

	public override bool AcceptsNull => true;
}
