namespace WxKit.Generator.Tweaks;

/// <summary>Names for members whose wxWidgets names are abbreviated, or don't say what they do.</summary>
internal static class Names {
	// The names of System.Drawing.Printing.PaperKind, for the sizes wxWidgets abbreviates.
	private static readonly (string Constant, string Name)[] PaperKinds = [
			("wxPAPER_ENV_9", "Number9Envelope"),
			("wxPAPER_ENV_10", "Number10Envelope"),
			("wxPAPER_ENV_11", "Number11Envelope"),
			("wxPAPER_ENV_12", "Number12Envelope"),
			("wxPAPER_ENV_14", "Number14Envelope"),
			("wxPAPER_ENV_B4", "B4Envelope"),
			("wxPAPER_ENV_B5", "B5Envelope"),
			("wxPAPER_ENV_B6", "B6Envelope"),
			("wxPAPER_ENV_C3", "C3Envelope"),
			("wxPAPER_ENV_C4", "C4Envelope"),
			("wxPAPER_ENV_C5", "C5Envelope"),
			("wxPAPER_ENV_C6", "C6Envelope"),
			("wxPAPER_ENV_C65", "C65Envelope"),
			("wxPAPER_ENV_DL", "DLEnvelope"),
			("wxPAPER_ENV_INVITE", "InviteEnvelope"),
			("wxPAPER_ENV_ITALY", "ItalyEnvelope"),
			("wxPAPER_ENV_MONARCH", "MonarchEnvelope"),
			("wxPAPER_ENV_PERSONAL", "PersonalEnvelope"),
			("wxPAPER_FANFOLD_US", "USStandardFanfold"),
			("wxPAPER_FANFOLD_STD_GERMAN", "GermanStandardFanfold"),
			("wxPAPER_FANFOLD_LGL_GERMAN", "GermanLegalFanfold"),
			("wxPAPER_DBL_JAPANESE_POSTCARD", "JapaneseDoublePostcard"),
			("wxPAPER_DBL_JAPANESE_POSTCARD_ROTATED", "JapaneseDoublePostcardRotated"),
			("wxPAPER_JENV_KAKU2", "JapaneseEnvelopeKakuNumber2"),
			("wxPAPER_JENV_KAKU2_ROTATED", "JapaneseEnvelopeKakuNumber2Rotated"),
			("wxPAPER_JENV_KAKU3", "JapaneseEnvelopeKakuNumber3"),
			("wxPAPER_JENV_KAKU3_ROTATED", "JapaneseEnvelopeKakuNumber3Rotated"),
			("wxPAPER_JENV_CHOU3", "JapaneseEnvelopeChouNumber3"),
			("wxPAPER_JENV_CHOU3_ROTATED", "JapaneseEnvelopeChouNumber3Rotated"),
			("wxPAPER_JENV_CHOU4", "JapaneseEnvelopeChouNumber4"),
			("wxPAPER_JENV_CHOU4_ROTATED", "JapaneseEnvelopeChouNumber4Rotated"),
			("wxPAPER_JENV_YOU4", "JapaneseEnvelopeYouNumber4"),
			("wxPAPER_JENV_YOU4_ROTATED", "JapaneseEnvelopeYouNumber4Rotated"),
			("wxPAPER_P16K", "Prc16K"),
			("wxPAPER_P16K_ROTATED", "Prc16KRotated"),
			("wxPAPER_P32K", "Prc32K"),
			("wxPAPER_P32K_ROTATED", "Prc32KRotated"),
			("wxPAPER_P32KBIG", "Prc32KBig"),
			("wxPAPER_P32KBIG_ROTATED", "Prc32KBigRotated"),
			("wxPAPER_PENV_1", "PrcEnvelopeNumber1"),
			("wxPAPER_PENV_1_ROTATED", "PrcEnvelopeNumber1Rotated"),
			("wxPAPER_PENV_2", "PrcEnvelopeNumber2"),
			("wxPAPER_PENV_2_ROTATED", "PrcEnvelopeNumber2Rotated"),
			("wxPAPER_PENV_3", "PrcEnvelopeNumber3"),
			("wxPAPER_PENV_3_ROTATED", "PrcEnvelopeNumber3Rotated"),
			("wxPAPER_PENV_4", "PrcEnvelopeNumber4"),
			("wxPAPER_PENV_4_ROTATED", "PrcEnvelopeNumber4Rotated"),
			("wxPAPER_PENV_5", "PrcEnvelopeNumber5"),
			("wxPAPER_PENV_5_ROTATED", "PrcEnvelopeNumber5Rotated"),
			("wxPAPER_PENV_6", "PrcEnvelopeNumber6"),
			("wxPAPER_PENV_6_ROTATED", "PrcEnvelopeNumber6Rotated"),
			("wxPAPER_PENV_7", "PrcEnvelopeNumber7"),
			("wxPAPER_PENV_7_ROTATED", "PrcEnvelopeNumber7Rotated"),
			("wxPAPER_PENV_8", "PrcEnvelopeNumber8"),
			("wxPAPER_PENV_8_ROTATED", "PrcEnvelopeNumber8Rotated"),
			("wxPAPER_PENV_9", "PrcEnvelopeNumber9"),
			("wxPAPER_PENV_9_ROTATED", "PrcEnvelopeNumber9Rotated"),
			("wxPAPER_PENV_10", "PrcEnvelopeNumber10"),
			("wxPAPER_PENV_10_ROTATED", "PrcEnvelopeNumber10Rotated"),
	];

	private static readonly (string Constant, string Name)[] Members = [
		("wxCOMPOSITION_DEST", "Destination"),
		("wxCOMPOSITION_DEST_OVER", "DestinationOver"),
		("wxCOMPOSITION_DEST_IN", "DestinationIn"),
		("wxCOMPOSITION_DEST_OUT", "DestinationOut"),
		("wxCOMPOSITION_DEST_ATOP", "DestinationAtop"),
		("wxCOMPOSITION_DIFF", "Difference"),
		("wxSRC_INVERT", "SourceInvert"),
		("wxEQUIV", "Equivalent"),
		("wxFILTER_EMPTY", "RejectEmpty"),
	];

	public static void Apply(Binding.Tweaks tweaks) {
		foreach ((string constant, string name) in PaperKinds.Concat(Members)) tweaks.NameEnumMember(constant, name);
		tweaks.Class("wxDC").RespellMembers(("Rel", "Relative")).Rename("CrossHair", "DrawCrossHair");
		tweaks.Class("wxImage")
			.ParameterName("ChangeHSV", "angleH", "hueAngle").ParameterName("ChangeHSV", "factorS", "saturationFactor").ParameterName("ChangeHSV", "factorV", "valueFactor")
			.ParameterName("ConvertToGreyscale", "weight_r", "redWeight").ParameterName("ConvertToGreyscale", "weight_g", "greenWeight").ParameterName("ConvertToGreyscale", "weight_b", "blueWeight");
		Binding.ClassTweak button = tweaks.Class("wxAnyButton");
		foreach (string state in (string[])["Current", "Disabled", "Focus", "Label", "Pressed"]) button.Property($"{(state == "Focus" ? "Focused" : state)}Bitmap", $"GetBitmap{state}", $"SetBitmap{state}");
		tweaks.Class("wxChoicebook").Rename("GetChoiceCtrl", "Choice");
		tweaks.Class("wxBitmapButton").Rename("NewCloseButton", "CreateCloseButton");
		tweaks.Class("wxMouseEvent").Rename("ButtonDown", "IsButtonDown").Rename("ButtonUp", "IsButtonUp").Rename("ButtonDClick", "IsButtonDoubleClick");
		tweaks.Class("wxSystemSettings").ParameterName("GetColour", "index", "color").ParameterName("GetFont", "index", "font").ParameterName("GetMetric", "index", "metric").ParameterName("HasFeature", "index", "feature");
	}
}
