namespace WxKit;

/// <summary>Names an image <see cref="ArtProvider"/> gives. The standard ones are properties.</summary>
public readonly partial record struct ArtId {
	private readonly string? _name;

	/// <summary>Names an image other than the standard ones, such as one of the icon theme's on Linux, by its name there.</summary>
	public ArtId(string name) {
		ArgumentNullException.ThrowIfNull(name);
		_name = name;
	}

	/// <summary>The name wxWidgets knows it by, such as wxART_FILE_OPEN.</summary>
	public string Name => _name ?? string.Empty;

	/// <summary>Gives <see cref="Name"/>.</summary>
	public override string ToString() => Name;
}

/// <summary>Says where an image <see cref="ArtProvider"/> gives is shown, which can change its size, and which image it is. The standard places are properties.</summary>
public readonly partial record struct ArtClient {
	private readonly string? _name;

	/// <summary>Names a place other than the standard ones.</summary>
	public ArtClient(string name) {
		ArgumentNullException.ThrowIfNull(name);
		_name = name;
	}

	/// <summary>The name wxWidgets knows it by, such as wxART_TOOLBAR_C.</summary>
	public string Name => _name ?? string.Empty;

	/// <summary>Gives <see cref="Name"/>.</summary>
	public override string ToString() => Name;

	internal static string NameOf(ArtClient? client) => (client ?? Other).Name;
}
