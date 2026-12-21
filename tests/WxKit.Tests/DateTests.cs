namespace WxKit.Tests;

public class DateTests {
	[Fact]
	public Task PicksADate() => Gui.WithFrame(frame => {
		DatePickerCtrl picker = new(frame, new DateOnly(1990, 7, 14));
		Assert.Equal(new DateOnly(1990, 7, 14), picker.Value);
		picker.Value = new DateOnly(2026, 2, 28);
		Assert.Equal(new DateOnly(2026, 2, 28), picker.Value);
		picker.SetRange(new DateOnly(2000, 1, 1), new DateOnly(2030, 12, 31));
	});

	[Fact]
	public Task PicksATime() => Gui.WithFrame(frame => {
		TimePickerCtrl picker = new(frame);
		picker.Value = new TimeOnly(13, 45, 30);
		Assert.Equal(new TimeOnly(13, 45, 30), picker.Value);
		Assert.Equal(new TimeOnly(9, 5), new TimePickerCtrl(frame, new TimeOnly(9, 5)).Value);
	});

	[Fact]
	public Task ShowsACalendar() => Gui.WithFrame(frame => {
		CalendarCtrl calendar = new(frame, new DateOnly(2026, 11, 15));
		Assert.Equal(new DateOnly(2026, 11, 15), calendar.Date);
		calendar.Date = new DateOnly(2026, 3, 9);
		Assert.Equal(new DateOnly(2026, 3, 9), calendar.Date);
		Assert.True(calendar.SetDateRange(new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)));
	});
}
