using System.Globalization;
using System.Text.RegularExpressions;
using WxKit.Generator.Doxygen;

namespace WxKit.Generator.Binding;

internal sealed partial class Binder {
	private Conversion? CallbackOutFor(CppType type, BoundClass owner) {
		if (type is { Name: "wxVariant", IsReference: true, Pointers: 0 }) return new CallbackLentConversion("wxk_Variant*", "WxkVariant*", type.IsConst ? "wxk::Wrap(const_cast<wxVariant*>(&{0}))" : "wxk::Wrap(&{0})");
		if (type is { Name: "wxDataViewItemArray", IsReference: true, IsConst: false, Pointers: 0 }) return new CallbackLentConversion("wxk_DataViewItems*", "WxkDataViewItems*", "reinterpret_cast<wxk_DataViewItems*>(&{0})");
		if (type is { Name: "wxDataViewItemAttr", IsReference: true, IsConst: false, Pointers: 0 }) return new CallbackLentConversion("wxk_DataViewItemAttr*", "WxkDataViewItemAttr*", "reinterpret_cast<wxk_DataViewItemAttr*>(&{0})");
		if (type.IsConst) return null;
		if (type.IsReference && type.Pointers == 0) return type.Name == "wxRect" ? new CallbackOutConversion("wxRect", "wxk_Rect", "Rect", byReference: true) : null;
		if (type.IsReference) return null;
		if (type.Pointers == 2) return _classes.TryGetValue(type.Name, out BoundClass? target) && target.Handle != HandleKind.Static ? new CallbackOutConversion(type.Name + "*", target.Handle.CType + "*", target.Handle.InteropType + "*", byReference: false) : null;
		if (type.Pointers != 1) return null;
		if (type.Name == "wxString") return new CallbackOutConversion("wxString", "wxk_String*", "WxkString*", byReference: false);
		if (type.Name == "long") return new CallbackOutConversion("long", "int64_t", "long", byReference: false);
		string nested = Ancestors(owner.CppName).Select(ancestor => $"{ancestor}::{type.Name}").FirstOrDefault(api.Enums.ContainsKey) ?? type.Name;
		return api.Enums.ContainsKey(nested) ? new CallbackOutConversion(nested, "int32_t", "int", byReference: false) : null;
	}

	private Conversion? Map(CppType type, BoundClass owner, string member, string? parameter, bool isReturn) {
		Conversion? conversion = MapType(type, owner, member, parameter, isReturn);
		if (conversion == NumberConversion.Long && (owner.Tweak.HasIntIndexes || (parameter is not null && owner.Tweak.IntParameters.Contains((member, parameter)))) && !(parameter is not null && owner.Tweak.LongParameters.Contains((member, parameter)))) conversion = NumberConversion.Index;
		if (conversion == OutConversion.Long && owner.Tweak.HasIntIndexes) conversion = OutConversion.Index;
		(string, string) key = (member, isReturn ? "return" : parameter ?? string.Empty);
		if (conversion == NumberConversion.Int || conversion == NumberConversion.Index) conversion = owner.Tweak.CheckedIndexes.TryGetValue(key, out string? count) ? new CheckedIndexConversion((NumberConversion)conversion, count) : conversion;
		if ((conversion == NumberConversion.Int || conversion == NumberConversion.Index) && (IsImageIndex(member, parameter) || owner.Tweak.NullWhenNegative.Contains(key))) conversion = new NullableIndexConversion((NumberConversion)conversion);
		if (owner.Tweak.Uris.Contains(key)) return conversion == StringConversion.Instance ? UriConversion.Instance : throw new InvalidOperationException($"A tweak makes {owner.CppName}::{member}'s {key.Item2} a Uri, which isn't text.");
		return conversion is not null && owner.Tweak.Milliseconds.Contains(key) ? new MillisecondsConversion(conversion, owner.Tweak.MillisecondsForever.TryGetValue(key, out int forever) ? forever : null) : conversion;
	}

	private static bool IsImageIndex(string member, string? parameter) => parameter is null ? ImageGetterPattern().IsMatch(member) : parameter is "image" or "imageId" or "selImage" or "selectedImage";

	private Conversion? MapType(CppType type, BoundClass owner, string member, string? parameter, bool isReturn) {
		if (type.Name == "wxToolBarBase") type = type with { Name = "wxToolBar" };
		bool isHandwrittenDirector = owner.Tweak.IsDirectorInternal && owner.Tweak.DirectorMembers.Contains(member);
		if (!isReturn && isHandwrittenDirector && CallbackOutFor(type, owner) is Conversion given) return given;
		if (!isReturn && _classes.TryGetValue(type.Name, out BoundClass? owned) && owned.Handle == HandleKind.Owned && (type.IsReference || type.Pointers == 1)) return new OwnedConversion(owned, type.IsReference);
		if (!isReturn && type is { Name: "char", IsConst: true, Pointers: 1, IsReference: false }) return Utf8StringConversion.Instance;
		if (!isReturn && type.IsReference && !type.IsConst && _classes.TryGetValue(type.Name, out BoundClass? changed) && changed.Handle == HandleKind.Value) return new ValueConversion(changed, mutable: true);
		if (owner.Tweak.ParameterEnums.TryGetValue((member, isReturn ? "return" : parameter ?? string.Empty), out string? enumName)) {
			string managed = enumName.StartsWith("wx", StringComparison.Ordinal) ? EnumFor(enumName)?.Name ?? throw new InvalidOperationException($"A tweak gives {owner.CppName}::{member} the enum {enumName}, which the headers do not have.") : enumName;
			return new EnumConversion(managed, type.Name == "long" ? NumberConversion.Long : NumberConversion.Int);
		}
		BoundStyles? styles = null;
		for (BoundClass? current = owner; current is not null && styles is null; current = current.Base) styles = current.Styles;
		if (parameter == "style" && type.Name == "long" && type.Pointers == 0 && styles is not null && member == owner.CppName) return new EnumConversion(styles.Name, NumberConversion.Long);
		if (isReturn && type.Name == "long" && type.Pointers == 0 && member.EndsWith("Style", StringComparison.Ordinal) && owner.Styles is BoundStyles ownStyles) return new EnumConversion(ownStyles.Name, NumberConversion.Long);
		if (type.IsVoid) return isReturn ? VoidConversion.Instance : null;
		if (!isReturn && type.Pointers == 1 && !type.IsConst && !type.IsReference) {
			switch (type.Name) {
				case "int" or "wxCoord":
					return OutConversion.Int;
				case "long":
					return OutConversion.Long;
				case "double":
					return OutConversion.Double;
			}
		}
		if (isReturn && type.IsReference && !type.IsConst && type.Pointers == 0 && type.Name == owner.CppName && owner.Handle.IsOwned) return VoidConversion.Instance;
		if (isReturn && type.Name is "wxWindowList" && type.Pointers == 0) return WindowListConversion.Instance;
		if (type.Pointers == 1 && !type.IsReference) {
			if (type.Name == "wxObject" && isReturn) return AnyObjectConversion.Instance;
			if (type.Name == "wxClientData") return ItemDataConversion.Client;
			if (type.Name == "wxTreeItemData") return ItemDataConversion.TreeItem;
			if (!_classes.TryGetValue(type.Name, out BoundClass? target) || target.Handle == HandleKind.Event || target.Handle == HandleKind.Static) return null;
			if (!isReturn && target.Handle == HandleKind.Tool) return null;
			if (owner.Tweak.InternalMembers.Contains(member)) return new ObjectConversion(target);
			if (target.Handle == HandleKind.MenuItem || target.Handle.IsPlain) return null;
			return isReturn && !target.Handle.IsEvtHandler && !target.Handle.IsKeptByOwner ? null : new ObjectConversion(target);
		}
		// Only a getter's rectangle, since wxWindow::IsExposed reads one by non-const reference.
		if (!isReturn && type.Pointers == 0 && type.IsReference && !type.IsConst) {
			if (type.Name == "wxRect" && member.StartsWith("Get", StringComparison.Ordinal)) return RectOutConversion.Instance;
			if (type.Name == "wxArrayString") return OutListConversion.Strings;
		}
		if (type.Pointers == 0 && NumberListKind.For(type.Name) is NumberListKind list) {
			if (isReturn) return new NumberListConversion(list);
			if (type.IsReference && !type.IsConst) return new OutListConversion(list);
			return list.ToCpp is null ? null : new NumberListConversion(list);
		}
		// wxPen::SetColour's documentation takes a non-const wxColour, though wxWidgets' own takes const.
		if (!isReturn && type is { Name: "wxColour", IsReference: true, IsConst: false, Pointers: 0 } && member.StartsWith("Set", StringComparison.Ordinal)) return ColorConversion.Instance;
		if (!type.IsValueOrConstReference && !(isReturn && type.IsReference && type.Pointers == 0)) return null;
		if (_classes.TryGetValue(type.Name, out BoundClass? value) && value.Handle == HandleKind.Value) return new ValueConversion(value);
		if (!isReturn && type.Name == "wxBitmapBundle" && _classes.TryGetValue("wxBitmap", out BoundClass? bitmap)) return new ValueConversion(bitmap, "wxBitmapBundle");
		if (!isReturn && type.Name == "wxIconBundle" && _classes.TryGetValue("wxIcon", out BoundClass? icon)) return new ValueConversion(icon, "wxIconBundle");
		if (HandwrittenEnums.TryGetValue(type.Name, out string? handwritten)) return new EnumConversion(handwritten, NumberConversion.Int, type.Name);
		if (!isReturn && type.Name.Replace(" ", string.Empty, StringComparison.Ordinal) == "wxVector<wxVariant>") return VariantListConversion.Instance;
		if (!isReturn && type.Name.Replace(" ", string.Empty, StringComparison.Ordinal) == "wxVector<wxBitmapBundle>" && _classes.ContainsKey("wxBitmap")) return BitmapListConversion.Instance;
		string nestedName = type.Name.Contains("::", StringComparison.Ordinal) ? type.Name : Ancestors(owner.CppName).Select(ancestor => $"{ancestor}::{type.Name}").FirstOrDefault(api.Enums.ContainsKey) ?? type.Name;
		if (isHandwrittenDirector && type.Pointers == 0 && !type.IsReference && api.Enums.ContainsKey(nestedName) && !tweaks.Enums.ContainsKey(nestedName)) return new EnumConversion("int", NumberConversion.Int, nestedName);
		if (EnumFor(nestedName) is BoundEnum bound) return new EnumConversion(bound.Name, NumberConversion.Int, nestedName);
		return type.Name switch {
			"bool" => BoolConversion.Instance,
			"int" or "wxWindowID" or "wxCoord" => NumberConversion.Int,
			// Not the data view list's, whose appends would gain a parameter code built against 0.1.0 doesn't pass.
			"wxUIntPtr" when owner.CppName is "wxListCtrl" or "wxListView" or "wxListItem" or "wxListEvent" => NumberConversion.ItemData,
			"long" or "wxTextPos" => NumberConversion.Long,
			"double" or "wxDouble" => NumberConversion.Double,
			"float" => NumberConversion.Float,
			"unsigned char" or "wxByte" => NumberConversion.Byte,
			"wxString" or "ButtonLabel" or "wxArtID" or "wxArtClient" => StringConversion.Instance,
			// An unsigned long is 32 bits on Windows and 64 elsewhere, so it crosses as a size_t.
			"size_t" or "unsigned long" => CountConversion.Size,
			"unsigned" or "unsigned int" or "wxUint32" => CountConversion.Unsigned,
			"wxRect" => RectConversion.Instance,
			"wxTreeItemId" => ItemIdConversion.TreeItem,
			"wxDataViewItem" => ItemIdConversion.DataViewItem,
			"wxTreeListItem" => ItemIdConversion.TreeListItem,
			"wxVariant" => VariantConversion.Instance,
			"wxDateTime" => DateTimeConversion.Instance,
			"wxArrayString" => StringArrayConversion.Instance,
			"wxColour" => ColorConversion.Instance,
			"wxPoint" => GeometryConversion.Point,
			"wxSize" => GeometryConversion.Size,
			"wxGBPosition" => GeometryConversion.GridPosition,
			"wxGBSpan" => GeometryConversion.GridSpan,
			"wxPoint2DDouble" => GeometryConversion.Point2D,
			"wxRect2DDouble" => GeometryConversion.Rect2D,
			_ => null,
		};
	}

	private bool TryDefault(string cppDefault, Conversion conversion, out string? managed, out bool isNull) {
		managed = null;
		isNull = false;
		string value = cppDefault.Trim();
		if (conversion is GeometryConversion geometry && geometry.IsDefault(value) || value is "nullptr" or "NULL" or "0" && conversion.AcceptsNull || conversion is ColorConversion && value == "wxNullColour" || conversion is DateTimeConversion && value is "wxDefaultDateTime" or "wxInvalidDateTime" || conversion is ValueConversion && (value.StartsWith("wxNull", StringComparison.Ordinal) || value.EndsWith("()", StringComparison.Ordinal))) {
			managed = "null";
			isNull = true;
			return true;
		}
		if (conversion is NullableIndexConversion && _constants.Evaluate(value) == -1) {
			managed = "null";
			isNull = true;
			return true;
		}
		switch (conversion) {
			case MillisecondsConversion when value == "0":
				managed = "default";
				return true;
			case BoolConversion when value is "true" or "false":
				managed = value;
				return true;
			case StringConversion when StringDefaults.TryGetValue(value, out string? text):
				managed = $"\"{text}\"";
				return true;
			case StringConversion when StringLiteralPattern().IsMatch(value):
				managed = value;
				return true;
			case StringConversion when api.StringConstants.TryGetValue(value, out string? constant):
				managed = $"{(constant.EndsWith("_C", StringComparison.Ordinal) ? "ArtClient" : "ArtId")}.{Naming.Words(value["wxART_".Length..])}";
				return true;
			case NumberConversion number when number == NumberConversion.Int && value == "wxID_ANY":
				managed = "StandardId.Any";
				return true;
			case NumberConversion number when number == NumberConversion.Int && value.StartsWith("wxID_", StringComparison.Ordinal) && _enums.GetValueOrDefault("wxStandardID constants") is BoundEnum ids && ids.Members.FirstOrDefault(id => id.Constant == value) is BoundStyle id:
				managed = $"{ids.Name}.{id.Name}";
				return true;
			case NumberConversion number when number == NumberConversion.Int && value is "wxCOL_WIDTH_DEFAULT" or "wxCOL_WIDTH_AUTOSIZE":
				managed = value == "wxCOL_WIDTH_DEFAULT" ? "ColumnWidth.Default" : "ColumnWidth.AutoSize";
				return true;
			case NumberConversion number when number == NumberConversion.Double || number == NumberConversion.Float:
				if (!double.TryParse(value.TrimEnd('f'), NumberStyles.Float, CultureInfo.InvariantCulture, out double floating)) return false;
				managed = number == NumberConversion.Float ? $"{floating.ToString(CultureInfo.InvariantCulture)}f" : floating.ToString(CultureInfo.InvariantCulture);
				return true;
			case NumberConversion or CountConversion:
				if (_constants.Evaluate(value) is not long integer) return false;
				managed = integer.ToString(CultureInfo.InvariantCulture);
				return true;
			case EnumConversion enumeration:
				managed = EnumDefault(value, enumeration);
				return managed is not null;
			default:
				return false;
		}
	}

	private string? EnumDefault(string value, EnumConversion enumeration) {
		BoundStyles? styles = _classes.Values.Select(static bound => bound.Styles).FirstOrDefault(found => found?.Name == enumeration.EnumName)
			?? _enums.Values.OfType<BoundEnum>().Where(found => found.Name == enumeration.EnumName).Select(static found => new BoundStyles(found.Name, found.Members)).FirstOrDefault();
		string[] parts = [.. value.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
		List<string> members = [];
		int shared = enumeration.CppType is string cppEnum && api.Enums.TryGetValue(cppEnum, out DoxygenEnum? source) ? SharedWords(source) : 0;
		foreach (string part in parts) {
			string? member = styles is not null
				? styles.Members.FirstOrDefault(style => Unqualified(style.Constant) == Unqualified(part))?.Name
				: ConstantPattern().IsMatch(part) ? MemberName(part, shared) : null;
			if (member is null) {
				members.Clear();
				break;
			}
			members.Add($"{enumeration.EnumName}.{member}");
		}
		if (members.Count > 0) return string.Join(" | ", members);
		if (_constants.Evaluate(value) is not long number) return null;
		if (styles?.Members.FirstOrDefault(style => style.Value == number) is BoundStyle exact) return $"{enumeration.EnumName}.{exact.Name}";
		return number == 0 ? "0" : $"({enumeration.EnumName})0x{number:X}";
	}

	private static string Unqualified(string constant) {
		int colons = constant.LastIndexOf("::", StringComparison.Ordinal);
		return colons < 0 ? constant : constant[(colons + 2)..];
	}

	private static readonly Dictionary<string, string> StringDefaults = new(StringComparer.Ordinal) {
		["wxEmptyString"] = string.Empty,
		["wxString()"] = string.Empty,
		["wxMessageBoxCaptionStr"] = "Message",
	};

	[GeneratedRegex("^(On)?Get\\w*Image$")]
	private static partial Regex ImageGetterPattern();

	[GeneratedRegex("^\".*\"$")]
	private static partial Regex StringLiteralPattern();

	[GeneratedRegex(@"^wx[A-Z0-9_]+$")]
	private static partial Regex ConstantPattern();
}
