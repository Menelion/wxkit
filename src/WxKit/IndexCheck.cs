using System.Runtime.CompilerServices;

namespace WxKit;

internal static class IndexCheck {
	internal static void ThrowIfOutside(int index, int count, [CallerArgumentExpression(nameof(index))] string? name = null) {
		ArgumentOutOfRangeException.ThrowIfNegative(index, name);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count, name);
	}
}
