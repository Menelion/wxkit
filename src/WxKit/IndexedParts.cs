namespace WxKit;

/// <summary>The numbered parts of a control, such as a <see cref="StyledTextCtrl"/>'s styles. Each is an object that reads and changes that part.</summary>
/// <typeparam name="T">The part's type.</typeparam>
public sealed class IndexedParts<T> where T : class {
	private readonly Func<int, T> _get;

	internal IndexedParts(Func<int, T> get) => _get = get;

	/// <summary>The part with a number.</summary>
	public T this[int index] {
		get {
			ArgumentOutOfRangeException.ThrowIfNegative(index);
			return _get(index);
		}
	}
}
