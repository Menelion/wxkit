using System.Buffers.Binary;
using System.IO.Pipes;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using WxKit.Interop;

namespace WxKit;

/// <summary>
/// Tells whether another copy of an application is running. Wraps wxSingleInstanceChecker, which
/// holds a named mutex on Windows, and a lock file with its process's ID on Linux and macOS, so a
/// copy that crashed never blocks the next one. Keep it for as long as the application runs, and
/// dispose of it to let the next copy be the first.
/// </summary>
/// <remarks>
/// It needs no running application, so it can be made in Main, before <see cref="Application.Run(Action)"/>.
/// To hand what a second copy was started with to the first, such as files to open, use
/// <see cref="SingleInstance"/>, which uses one.
/// </remarks>
public sealed unsafe class SingleInstanceChecker : IDisposable {
	private WxkSingleInstanceChecker* _native;

	/// <summary>Checks for copies that use the same name, which identifies the application, and its user.</summary>
	/// <param name="name">The name, which cannot have slashes or backslashes.</param>
	/// <param name="folder">On Linux and macOS, the folder of the lock file, or null for the home folder.</param>
	/// <exception cref="IOException">The checker could not be made, as when the lock file cannot be written.</exception>
	public SingleInstanceChecker(string name, string? folder = null) {
		ArgumentException.ThrowIfNullOrEmpty(name);
		if (name.AsSpan().IndexOfAny('/', '\\') >= 0) throw new ArgumentException("The name cannot have slashes or backslashes.", nameof(name));
		_native = WxKitNative.SingleInstanceCheckerNewDefault();
		bool created;
		fixed (char* nameText = name)
		fixed (char* folderText = folder) {
			created = _native is not null && WxKitNative.SingleInstanceCheckerCreate(_native, nameText, NativeString.Length(name), folderText, folder is null ? 0 : NativeString.Length(folder)) != 0;
		}
		if (!created) {
			Dispose();
			throw new IOException($"wxWidgets could not check for another copy of {name}.");
		}
	}

	/// <summary>Whether another copy, which made a checker with the same name first, is still running.</summary>
	public bool IsAnotherRunning => WxKitNative.SingleInstanceCheckerIsAnotherRunning(_native is not null ? _native : throw new ObjectDisposedException(nameof(SingleInstanceChecker))) != 0;

	/// <summary>Stops holding the name, so the next copy to start is the first.</summary>
	public void Dispose() {
		if (_native is null) return;
		WxKitNative.SingleInstanceCheckerDelete(_native);
		_native = null;
	}
}

/// <summary>
/// Keeps an application to one running copy, and hands what a second copy was started with, such as
/// files to open, to the first. Open a document while the application is running, and it opens in
/// the window that is already there.
/// </summary>
/// <remarks>
/// <para>
/// Call <see cref="Claim"/> at the start of Main, before <see cref="Application.Run(Action)"/>, with
/// what this copy was started with. When another copy is running, Claim hands it the message, and
/// returns null once that copy's GUI thread has taken it, so this copy can exit. Otherwise this copy
/// is the first, and Claim returns the <see cref="SingleInstance"/> that hears the copies started
/// after it. Subscribe to <see cref="MessageReceived"/> before Run, or in its start-up action.
/// Messages taken before there's a handler wait for one.
/// </para>
/// <para>
/// The first copy takes a message on its GUI thread, so a message is never taken by a copy whose
/// event loop has ended. Once <see cref="Application.Run(Action)"/> has returned, or once it is
/// disposed, the first copy refuses messages, and the copy that sent one waits for it to let go of
/// the name and becomes the first itself: its Claim returns a <see cref="SingleInstance"/>, so it
/// runs on its own. Dispose of it once the application can no longer act on a message, such as when
/// the window it opens files in closes, so the next copy to start runs on its own.
/// </para>
/// <para>
/// The copies talk over a named pipe on Windows, and a Unix socket on Linux and macOS, in a folder
/// only the user can open, so only copies the same user runs reach each other. On Windows, the
/// second copy lets the first bring its window to the front, which Windows otherwise refuses to a
/// process the user is not using.
/// </para>
/// </remarks>
public sealed partial class SingleInstance : IDisposable {
	// doorbell's wire format: little-endian 32-bit lengths and counts, UTF-8 strings, and a byte for
	// the answer, 1 when the message was taken, 0 when it was refused.
	internal const int MaxMessageBytes = 1 << 20;
	// How long the first copy keeps a message, from when the sender reaches it, for its GUI thread to
	// take it, as while it's busy or before Run, before it refuses it, and the sender tries again.
	private static readonly TimeSpan HoldTimeout = TimeSpan.FromSeconds(5);
	// Well past the hold, so a message is never taken after the sender has stopped waiting for the answer.
	private static readonly TimeSpan AnswerTimeout = HoldTimeout + TimeSpan.FromSeconds(5);
	// How long Claim keeps trying to hand a message over to a copy that refuses it or can't be reached.
	private static readonly TimeSpan ClaimTimeout = TimeSpan.FromSeconds(15);
	private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(3);
	private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(100);
	private readonly SingleInstanceChecker _checker;
	private readonly CancellationTokenSource _closing = new();
	private readonly Queue<Delivery> _pending = new();
	private readonly Queue<IReadOnlyList<string>> _taken = new();
	private readonly Lock _gate = new();
	private readonly string? _pipeName;
	private readonly Socket? _socket;
	private readonly string? _socketPath;
	private NamedPipeServerStream? _listening;
	private bool _refusing;
	private int _refusals;
	private EventHandler<SingleInstanceMessageEventArgs>? _messageReceived;

	private SingleInstance(SingleInstanceChecker checker, string? pipeName, NamedPipeServerStream? pipe, Socket? socket, string? socketPath) {
		_checker = checker;
		_pipeName = pipeName;
		_listening = pipe;
		_socket = socket;
		_socketPath = socketPath;
		Application.Ended += RefuseWaiting;
		// Read now: Dispose can dispose the source before the task starts.
		CancellationToken closing = _closing.Token;
		_ = Task.Run(() => ListenAsync(closing));
	}

	/// <summary>
	/// A message from a copy started later, on the GUI thread. An empty one usually means it was
	/// started with nothing to open, so bring the window to the front.
	/// </summary>
	/// <remarks>
	/// The copy that sent the message waits until the GUI thread takes it, which it does with or
	/// without a handler, and messages taken before there's a handler wait for one. While the GUI
	/// thread is busy, or before <see cref="Application.Run(Action)"/>, the copy waits a few seconds
	/// at a time and tries again, for up to 15 seconds; once Run returns, the messages not yet taken
	/// are refused.
	/// </remarks>
	public event EventHandler<SingleInstanceMessageEventArgs>? MessageReceived {
		add {
			lock (_gate) _messageReceived += value;
			RaisePendingLater();
		}
		remove {
			lock (_gate) _messageReceived -= value;
		}
	}

	// For tests: the messages waiting for the GUI thread to take them, and how many were refused.
	internal int WaitingCount {
		get {
			lock (_gate) return _pending.Count(static delivery => delivery.IsWaiting);
		}
	}

	internal int Refusals => Volatile.Read(ref _refusals);

	/// <summary>
	/// Finds out whether another copy of the application is running, and if one is, hands it a message.
	/// </summary>
	/// <param name="name">
	/// The application's name, such as myapp, of letters, digits, periods, hyphens, and underscores.
	/// Copies that different users run do not see each other.
	/// </param>
	/// <param name="message">
	/// What this copy was started with, such as its arguments. Turn relative paths into full ones,
	/// since the first copy can be running in another folder.
	/// </param>
	/// <returns>
	/// Null when another copy took the message, which it does on its GUI thread, so this copy can
	/// exit. Otherwise this copy's
	/// <see cref="SingleInstance"/>, since it is the first: either no other copy was running, or the
	/// one that was refused the message, as it does once it is ending, and then let go of the name.
	/// </returns>
	/// <exception cref="ArgumentException">The name has other characters, or the message is over 1 MB.</exception>
	/// <exception cref="IOException">
	/// Another copy is running, but did not take the message, or could not be reached, for 15 seconds,
	/// as when it is still starting or its GUI thread is busy, or it did not answer at all. The message was not handed over, unless the other copy
	/// stopped answering after it took it, and this copy is not the first; tell the user, or exit.
	/// </exception>
	public static SingleInstance? Claim(string name, IEnumerable<string> message) {
		ArgumentException.ThrowIfNullOrEmpty(name);
		if (!name.All(static character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_')) throw new ArgumentException("The name can only have letters, digits, periods, hyphens, and underscores.", nameof(name));
		byte[] frame = Encode(message);
		string user = string.Concat(Environment.UserName.Select(static character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_' ? character : '_'));
		string id = $"{name}-{user}";
		string? folder = OperatingSystem.IsWindows() ? null : PrivateFolder();
		DateTime deadline = DateTime.UtcNow + ClaimTimeout;
		bool refused = false;
		// Try again when the other copy refuses the message, or exits between being found and being reached.
		while (true) {
			SingleInstanceChecker checker = new(id, folder);
			if (!checker.IsAnotherRunning) {
				try {
					return OperatingSystem.IsWindows() ? new SingleInstance(checker, id, CreatePipe(id, true), null, null) : CreateSocket(checker, SocketPath(folder!, name));
				} catch {
					checker.Dispose();
					throw;
				}
			}
			checker.Dispose();
			HandOver handOver = OperatingSystem.IsWindows() ? DeliverToPipe(id, frame) : DeliverToSocket(SocketPath(folder!, name), frame);
			if (handOver == HandOver.Taken) return null;
			refused |= handOver == HandOver.Refused;
			if (DateTime.UtcNow >= deadline) throw new IOException(refused ? $"Another copy of {name} is running, but did not take the message." : $"Another copy of {name} is running, but could not be reached.");
			// A copy that is ending refuses at once, so give it a moment to let go of the name.
			Thread.Sleep(RetryDelay);
		}
	}

	/// <summary>
	/// Refuses the messages still waiting, stops hearing other copies, and lets the next copy to start be the first.
	/// </summary>
	public void Dispose() {
		if (_closing.IsCancellationRequested) return;
		Application.Ended -= RefuseWaiting;
		RefuseWaiting();
		_closing.Cancel();
		// The listener puts up a new instance only while not canceled, under the lock.
		NamedPipeServerStream? listening;
		lock (_gate) listening = _listening;
		listening?.Dispose();
		_socket?.Dispose();
		if (_socketPath is not null) {
			try {
				File.Delete(_socketPath);
			} catch (IOException) {
			} catch (UnauthorizedAccessException) {
			}
		}
		_checker.Dispose();
		// The listener still sees its token as canceled.
		_closing.Dispose();
	}

	internal static byte[] Encode(IEnumerable<string> message) {
		ArgumentNullException.ThrowIfNull(message);
		List<byte[]> parts = [.. message.Select(static part => Encoding.UTF8.GetBytes(part ?? throw new ArgumentException("The message cannot have null strings.", nameof(message))))];
		long length = 4 + parts.Sum(static part => 4L + part.Length);
		if (length > MaxMessageBytes) throw new ArgumentException("The message is over 1 MB.", nameof(message));
		byte[] frame = new byte[4 + length];
		BinaryPrimitives.WriteInt32LittleEndian(frame, (int)length);
		BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(4), parts.Count);
		int offset = 8;
		foreach (byte[] part in parts) {
			BinaryPrimitives.WriteInt32LittleEndian(frame.AsSpan(offset), part.Length);
			part.CopyTo(frame, offset + 4);
			offset += 4 + part.Length;
		}
		return frame;
	}

	internal static List<string>? Decode(ReadOnlySpan<byte> bytes) {
		if (bytes.Length < 4) return null;
		int count = BinaryPrimitives.ReadInt32LittleEndian(bytes);
		bytes = bytes[4..];
		if (count < 0 || count > bytes.Length / 4) return null;
		List<string> parts = new(count);
		UTF8Encoding strict = new(false, true);
		for (int index = 0; index < count; index++) {
			if (bytes.Length < 4) return null;
			int length = BinaryPrimitives.ReadInt32LittleEndian(bytes);
			bytes = bytes[4..];
			if (length < 0 || length > bytes.Length) return null;
			try {
				parts.Add(strict.GetString(bytes[..length]));
			} catch (DecoderFallbackException) {
				return null;
			}
			bytes = bytes[length..];
		}
		return bytes.IsEmpty ? parts : null;
	}

	// The first instance of the pipe fails while an exiting copy still holds one, so it retries. The
	// others let senders reach the copy while earlier ones wait for its answer.
	private static NamedPipeServerStream CreatePipe(string id, bool first) {
		PipeOptions options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly | (first ? PipeOptions.FirstPipeInstance : PipeOptions.None);
		for (int attempt = 0; ; attempt++) {
			try {
				return new NamedPipeServerStream(id, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, options);
			} catch (Exception error) when (error is IOException or UnauthorizedAccessException && attempt < 20) {
				Thread.Sleep(100);
			}
		}
	}

	private static SingleInstance CreateSocket(SingleInstanceChecker checker, string path) {
		// No copy holds the checker, so any socket file is a crashed copy's.
		File.Delete(path);
		Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
		try {
			socket.Bind(new UnixDomainSocketEndPoint(path));
			socket.Listen();
			return new SingleInstance(checker, null, null, socket, path);
		} catch {
			socket.Dispose();
			throw;
		}
	}

	// Socket paths are at most 104 bytes on macOS and 108 on Linux.
	internal static string SocketPath(string folder, string name) {
		const int MaxBytes = 100;
		string path = Path.Combine(folder, $"{name}.sock");
		if (Encoding.UTF8.GetByteCount(path) <= MaxBytes) return path;
		string hashed = Path.Combine(folder, $"{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..16]}.sock");
		if (Encoding.UTF8.GetByteCount(hashed) <= MaxBytes) return hashed;
		throw new IOException($"{folder} is too long a path for the socket the copies talk over.");
	}

	[UnsupportedOSPlatform("windows")]
	private static string PrivateFolder() {
		string? runtime = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
		if (!string.IsNullOrEmpty(runtime)) return runtime;
		string folder = Path.Combine(Path.GetTempPath(), $"wxkit-{Environment.UserName}");
		Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		// In a shared temporary folder, another user could have made it first.
		if ((File.GetUnixFileMode(folder) & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0) throw new IOException($"{folder} can be opened by other users.");
		return folder;
	}

	private static HandOver DeliverToPipe(string id, byte[] frame) {
		// Windows only lets the foreground process raise a window, so pass that on to the first copy.
		if (OperatingSystem.IsWindows()) _ = AllowSetForegroundWindow(-1);
		using NamedPipeClientStream pipe = new(".", id, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
		try {
			pipe.Connect(ConnectTimeout);
		} catch (Exception error) when (error is TimeoutException or IOException) {
			return HandOver.Unreachable;
		}
		return Send(pipe, frame);
	}

	private static HandOver DeliverToSocket(string path, byte[] frame) {
		using NetworkStream? stream = Connect(path);
		return stream is null ? HandOver.Unreachable : Send(stream, frame);
	}

	// The stream owns the socket once made; until then it's disposed here.
	private static NetworkStream? Connect(string path) {
		Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
		try {
			DateTime deadline = DateTime.UtcNow + ConnectTimeout;
			while (true) {
				try {
					socket.Connect(new UnixDomainSocketEndPoint(path));
					return new NetworkStream(socket, true);
				} catch (SocketException) when (DateTime.UtcNow < deadline) {
					Thread.Sleep(100);
				}
			}
		} catch (SocketException) {
			socket.Dispose();
			return null;
		} catch {
			socket.Dispose();
			throw;
		}
	}

	// A connection closed without an answer is a refusal: the other copy answers before anything
	// else once it takes a message, and closes it unanswered only if it ends, or the message was broken.
	private static HandOver Send(Stream stream, byte[] frame) {
		using CancellationTokenSource timeout = new(AnswerTimeout);
		try {
			return SendAsync(stream, frame, timeout.Token).GetAwaiter().GetResult() == 1 ? HandOver.Taken : HandOver.Refused;
		} catch (OperationCanceledException) {
			throw new IOException("Another copy is running, but did not answer in time.");
		} catch (IOException) {
			return HandOver.Refused;
		}
	}

	private static async Task<int> SendAsync(Stream stream, byte[] frame, CancellationToken token) {
		await stream.WriteAsync(frame, token).ConfigureAwait(false);
		await stream.FlushAsync(token).ConfigureAwait(false);
		byte[] answer = new byte[1];
		return await stream.ReadAsync(answer, token).ConfigureAwait(false) == 1 ? answer[0] : 0;
	}

	// Each sender is served on its own, so one waiting for its answer doesn't hold up the others.
	private async Task ListenAsync(CancellationToken closing) {
		while (!closing.IsCancellationRequested) {
			try {
				if (_pipeName is not null) {
					if (await AcceptPipeAsync(closing).ConfigureAwait(false) is NamedPipeServerStream pipe) _ = ServeAsync(pipe, closing);
				} else {
					Socket connection = await _socket!.AcceptAsync(closing).ConfigureAwait(false);
					_ = ServeAsync(new NetworkStream(connection, true), closing);
				}
			} catch (OperationCanceledException) when (closing.IsCancellationRequested) {
				return;
			} catch (ObjectDisposedException) when (closing.IsCancellationRequested) {
				return;
			} catch (Exception error) when (error is IOException or SocketException or OperationCanceledException or InvalidOperationException) {
				// A broken or vanished sender is ignored.
			}
		}
	}

	// Waits for a sender, and puts up another instance of the pipe for the next one. Returns null
	// when there could be no other, after serving the sender on this one, which then waits again.
	private async Task<NamedPipeServerStream?> AcceptPipeAsync(CancellationToken closing) {
		NamedPipeServerStream pipe;
		lock (_gate) pipe = _listening!;
		try {
			await pipe.WaitForConnectionAsync(closing).ConfigureAwait(false);
		} catch (IOException) {
			// A sender that went before it was accepted leaves the pipe to be reset.
			try {
				pipe.Disconnect();
			} catch (Exception error) when (error is IOException or InvalidOperationException) {
			}
			throw;
		}
		NamedPipeServerStream next;
		try {
			next = CreatePipe(_pipeName!, false);
		} catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
			try {
				await ReceiveAsync(pipe, closing).ConfigureAwait(false);
			} finally {
				if (pipe.IsConnected) pipe.Disconnect();
			}
			return null;
		}
		lock (_gate) {
			if (closing.IsCancellationRequested) {
				next.Dispose();
				pipe.Dispose();
				return null;
			}
			_listening = next;
		}
		return pipe;
	}

	private async Task ServeAsync(Stream stream, CancellationToken closing) {
		try {
			await ReceiveAsync(stream, closing).ConfigureAwait(false);
		} catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) {
			// A broken or silent sender is let go of.
		} finally {
			await stream.DisposeAsync().ConfigureAwait(false);
		}
	}

	// The hold keeps a message no handler takes, or a silent sender, from waiting longer than the
	// sender does for its answer.
	private async Task ReceiveAsync(Stream stream, CancellationToken closing) {
		using CancellationTokenSource hold = CancellationTokenSource.CreateLinkedTokenSource(closing);
		hold.CancelAfter(HoldTimeout);
		byte[] header = new byte[4];
		await stream.ReadExactlyAsync(header, hold.Token).ConfigureAwait(false);
		int length = BinaryPrimitives.ReadInt32LittleEndian(header);
		if (length < 4 || length > MaxMessageBytes) return;
		byte[] body = new byte[length];
		await stream.ReadExactlyAsync(body, hold.Token).ConfigureAwait(false);
		if (Decode(body) is not List<string> message) return;
		Delivery delivery = new(message, stream);
		bool refusing;
		lock (_gate) {
			refusing = _refusing;
			if (!refusing) _pending.Enqueue(delivery);
		}
		if (refusing) Refuse(delivery);
		else Application.PostWhenRunning(TakePending);
		try {
			await delivery.Answered.Task.WaitAsync(hold.Token).ConfigureAwait(false);
		} catch (OperationCanceledException) {
			Refuse(delivery);
		}
		// Taken on the GUI thread as the hold ran out, it's still being answered there.
		await delivery.Answered.Task.ConfigureAwait(false);
		// Disconnecting would throw away an answer the sender hasn't read yet.
		if (OperatingSystem.IsWindows() && stream is PipeStream pipe) {
			try {
				pipe.WaitForPipeDrain();
			} catch (IOException) {
			}
		}
	}

	// Once the application has ended, or this is disposed, nothing can take a message.
	private void RefuseWaiting() {
		Delivery[] waiting;
		lock (_gate) {
			_refusing = true;
			waiting = [.. _pending];
			_pending.Clear();
		}
		foreach (Delivery delivery in waiting) Refuse(delivery);
	}

	private void Refuse(Delivery delivery) {
		if (delivery.TryRefuse()) Interlocked.Increment(ref _refusals);
	}

	// A message is taken, and its sender told so, only here, on the GUI thread, whose event loop is
	// still running, so the message reaches a handler, now or once there is one.
	private void TakePending() {
		Delivery[] waiting;
		lock (_gate) {
			waiting = [.. _pending];
			_pending.Clear();
		}
		foreach (Delivery delivery in waiting) {
			if (!delivery.TryTake()) continue;
			lock (_gate) _taken.Enqueue(delivery.Message);
		}
		RaisePending();
	}

	private void RaisePendingLater() {
		lock (_gate) {
			if (_messageReceived is null || _taken.Count == 0) return;
		}
		Application.PostWhenRunning(RaisePending);
	}

	private void RaisePending() {
		while (true) {
			EventHandler<SingleInstanceMessageEventArgs>? handler;
			IReadOnlyList<string>? message;
			lock (_gate) {
				handler = _messageReceived;
				if (handler is null || !_taken.TryDequeue(out message)) return;
			}
			try {
				handler(this, new SingleInstanceMessageEventArgs(message));
			} catch {
				// The rest wait for a later call, rather than for another message.
				RaisePendingLater();
				throw;
			}
		}
	}

	[LibraryImport("user32.dll")]
	[SupportedOSPlatform("windows")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool AllowSetForegroundWindow(int processId);

	// What came of handing a message to another copy.
	private enum HandOver {
		Taken,
		Refused,
		Unreachable
	}

	// A message and the connection its answer goes back on. Whoever takes or refuses it first answers,
	// and the other does nothing.
	private sealed class Delivery(IReadOnlyList<string> message, Stream stream) {
		private const int Waiting = 0;
		private const int Taken = 1;
		private const int Refused = 2;
		private int _state;

		public IReadOnlyList<string> Message { get; } = message;

		// Set once the answer is written.
		public TaskCompletionSource Answered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

		public bool IsWaiting => Volatile.Read(ref _state) == Waiting;

		// On the GUI thread, which writes the answer itself, so it reaches the sender even if the
		// application ends right after.
		public bool TryTake() {
			if (Interlocked.CompareExchange(ref _state, Taken, Waiting) != Waiting) return false;
			Answer(1);
			return true;
		}

		public bool TryRefuse() {
			if (Interlocked.CompareExchange(ref _state, Refused, Waiting) != Waiting) return false;
			Answer(0);
			return true;
		}

		private void Answer(byte answer) {
			try {
				stream.Write([answer]);
				stream.Flush();
			} catch (Exception error) when (error is IOException or ObjectDisposedException or InvalidOperationException) {
				// The sender is gone, and takes a closed connection for a refusal.
			} finally {
				Answered.TrySetResult();
			}
		}
	}
}

/// <summary>What a copy of the application started later was started with.</summary>
public sealed class SingleInstanceMessageEventArgs(IReadOnlyList<string> message) : EventArgs {
	/// <summary>The strings the copy passed to <see cref="SingleInstance.Claim"/>, such as files to open.</summary>
	public IReadOnlyList<string> Message { get; } = message;
}
