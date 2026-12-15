namespace WxKit;

internal static class StreamBytes {
	public static ArraySegment<byte> ReadToEnd(Stream stream) {
		if (stream is MemoryStream memory && memory.TryGetBuffer(out ArraySegment<byte> buffer)) {
			int position = (int)Math.Min(memory.Position, buffer.Count);
			memory.Position = memory.Length;
			return buffer.Slice(position);
		}
		using MemoryStream copy = new();
		stream.CopyTo(copy);
		return new ArraySegment<byte>(copy.GetBuffer(), 0, (int)copy.Length);
	}
}
