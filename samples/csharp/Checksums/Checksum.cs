using System.Security.Cryptography;
using WxKit;

namespace Checksums;

internal sealed record Checksum {
	public required string Name { get; init; }

	public string? Hash { get; init; }

	public string? Error { get; init; }

	public override string ToString() => Hash is null ? $"{Name}: {Error}" : $"{Name}: {Hash}";

	public static List<Checksum> Compute(IReadOnlyList<string> files, IProgress<ProgressUpdate> progress, CancellationToken token) {
		List<Checksum> sums = [];
		for (int index = 0; index < files.Count; index++) {
			token.ThrowIfCancellationRequested();
			string name = Path.GetFileName(files[index]);
			progress.Report(new ProgressUpdate(index, $"Hashing {name}"));
			try {
				using FileStream stream = File.OpenRead(files[index]);
				sums.Add(new Checksum { Name = name, Hash = Convert.ToHexStringLower(SHA256.HashData(stream)) });
			} catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
				sums.Add(new Checksum { Name = name, Error = error.Message });
			}
		}
		return sums;
	}
}
