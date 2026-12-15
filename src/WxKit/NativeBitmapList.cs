using WxKit.Interop;

namespace WxKit;

internal readonly unsafe ref struct NativeBitmapList {
	private readonly Bitmap[] _bitmaps;

	public NativeBitmapList(IEnumerable<Bitmap> bitmaps) {
		ArgumentNullException.ThrowIfNull(bitmaps);
		_bitmaps = [.. bitmaps];
		Handles = new nint[_bitmaps.Length];
		for (int index = 0; index < _bitmaps.Length; index++) {
			Bitmap bitmap = _bitmaps[index] ?? throw new ArgumentNullException(nameof(bitmaps), "A list of bitmaps cannot hold null.");
			Handles[index] = (nint)bitmap.Native;
		}
	}

	public nint[] Handles { get; }

	public void Dispose() => GC.KeepAlive(_bitmaps);
}
