using WxKit;

namespace Checksums;

internal sealed class ChecksumsFrame : Frame {
	private readonly DirPickerCtrl _folder;
	private readonly Button _compute;
	private readonly ListBox _results;

	public ChecksumsFrame() : base(null, "Checksums", size: new Size(640, 440)) {
		Panel panel = new(this);
		// Each label comes just before the control it names, so screen readers name the control after it.
		StaticText folderLabel = new(panel, "&Folder:");
		_folder = new DirPickerCtrl(panel, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Choose a folder to hash", style: DirPickerCtrlStyle.UseTextCtrl | DirPickerCtrlStyle.DirectoryMustExist);
		_compute = new Button(panel, "&Compute Checksums");
		StaticText resultsLabel = new(panel, "&Checksums:");
		_results = new ListBox(panel);
		_compute.Click += async (_, _) => await ComputeAsync(_folder.Path);
		BoxSizer sizer = new(Orientation.Vertical);
		sizer.Add(folderLabel, SizerFlags.Default.Border(Direction.Left | Direction.Right | Direction.Top));
		sizer.Add(_folder, SizerFlags.Default.Expand().Border());
		sizer.Add(_compute, SizerFlags.Default.Border(Direction.Left | Direction.Right | Direction.Bottom));
		sizer.Add(resultsLabel, SizerFlags.Default.Border(Direction.Left | Direction.Right | Direction.Top));
		sizer.Add(_results, new SizerFlags(1).Expand().Border());
		panel.Sizer = sizer;
		CreateStatusBar();
		Center();
	}

	public int ResultCount => _results.Items.Count;

	public async Task ComputeAsync(string folder) {
		string[] files;
		try {
			files = Directory.GetFiles(folder);
		} catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException) {
			MessageBox.Show($"The folder could not be read. {error.Message}", "Checksums", MessageDialogStyle.Ok | MessageDialogStyle.IconError, this);
			return;
		}
		Array.Sort(files, StringComparer.CurrentCulture);
		_compute.IsEnabled = false;
		_results.Clear();
		List<Checksum> sums = [];
		bool finished = await ProgressDialog.RunAsync("Checksums", "Starting...", async (progress, cancellation) => {
			sums = await Task.Run(() => Checksum.Compute(files, progress, cancellation), cancellation);
		}, this, Math.Max(files.Length, 1), ProgressDialogStyle.AppModal | ProgressDialogStyle.CanAbort | ProgressDialogStyle.ElapsedTime | ProgressDialogStyle.RemainingTime);
		// Closing this window cancels the dialog, so it may be gone by now.
		if (IsDisposed) return;
		_compute.IsEnabled = true;
		if (!finished) {
			SetStatusText("Canceled");
			return;
		}
		foreach (Checksum sum in sums) _results.Append(sum.ToString());
		int failed = sums.Count(static sum => sum.Error is not null);
		SetStatusText(failed == 0 ? $"{sums.Count} files hashed" : $"{sums.Count} files, {failed} of which could not be read");
	}
}
