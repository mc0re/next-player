Imports System.ComponentModel
Imports System.Xml
Imports System.Windows.Media
Imports Common
Imports System.IO


''' <summary>
''' Keeps all skinned parameters together.
''' </summary>
Public Class SkinConfiguration
	Inherits PropertyChangedHelper
	Implements ISkinConfiguration

#Region " Common settings "

#Region " MainBackgroundColor notifying property "

	Private mMainBackgroundColor As Color = Color.FromRgb(&H28, &H28, &H28)


	<Category("Brushes"), Description("Windows background colour")>
	Public Property MainBackgroundColor As Color
		Get
			Return mMainBackgroundColor
		End Get
		Set(value As Color)
			SetField(mMainBackgroundColor, value, Function() MainBackgroundColor)
		End Set
	End Property

#End Region


#Region " FrameColor notifying property "

	Private mFrameColor As Color = Color.FromRgb(&H8B, &H86, &H81)


	<Category("Brushes"), Description("Frame colour")>
	Public Property FrameColor As Color
		Get
			Return mFrameColor
		End Get
		Set(value As Color)
			SetField(mFrameColor, value, Function() FrameColor)
		End Set
	End Property

#End Region


#Region " MainTextColor notifying property "

	Private mMainTextColor As Color = Color.FromRgb(&HD3, &HD3, &HD3)


	<Category("Brushes"), Description("Ordinary text colour")>
	Public Property MainTextColor As Color
		Get
			Return mMainTextColor
		End Get
		Set(value As Color)
			SetField(mMainTextColor, value, Function() MainTextColor)
		End Set
	End Property

#End Region


#Region " MainFontSize notifying property "

	Private mMainFontSize As Double = 13.333


	<Category("Common Properties"), Description("Main font size")>
	Public Property MainFontSize As Double
		Get
			Return mMainFontSize
		End Get
		Set(value As Double)
			SetField(mMainFontSize, value, Function() MainFontSize)
		End Set
	End Property

#End Region


#Region " MainFontWeight notifying property "

	Private mMainFontWeight As FontWeight = FontWeights.Normal


	<Category("Common Properties"), Description("Main font weight (Normal, Bold)")>
	Public Property MainFontWeight As FontWeight
		Get
			Return mMainFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mMainFontWeight, value, Function() MainFontWeight)
		End Set
	End Property

#End Region


#Region " MainFontStyle notifying property "

	Private mMainFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Main font style (Normal, Italic)")>
	Public Property MainFontStyle As FontStyle
		Get
			Return mMainFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mMainFontStyle, value, Function() MainFontStyle)
		End Set
	End Property

#End Region

#End Region


#Region " Buttons "

#Region " ActionButtonBackgroundColor notifying property "

	Private mActionButtonBackgroundColor As Color = Color.FromRgb(&HEF, &H83, &H16)


	<Category("Brushes"), Description("Background colour for main action buttons - add file, play, etc.")>
	Public Property ActionButtonBackgroundColor As Color
		Get
			Return mActionButtonBackgroundColor
		End Get
		Set(value As Color)
			SetField(mActionButtonBackgroundColor, value, Function() ActionButtonBackgroundColor)
		End Set
	End Property

#End Region


#Region " ActionButtonFrameColor notifying property "

	Private mActionButtonFrameColor As Color = Color.FromRgb(&H0, &H0, &H0)


	<Category("Brushes"), Description("Frame colour for main action buttons - add file, play, etc.")>
	Public Property ActionButtonFrameColor As Color
		Get
			Return mActionButtonFrameColor
		End Get
		Set(value As Color)
			SetField(mActionButtonFrameColor, value, Function() ActionButtonFrameColor)
		End Set
	End Property

#End Region


#Region " ActionButtonTextColor notifying property "

	Private mActionButtonTextColor As Color = Color.FromRgb(&H0, &H0, &H0)


	<Category("Brushes"), Description("Text colour for main action buttons - add file, play, etc.")>
	Public Property ActionButtonTextColor As Color
		Get
			Return mActionButtonTextColor
		End Get
		Set(value As Color)
			SetField(mActionButtonTextColor, value, Function() ActionButtonTextColor)
		End Set
	End Property

#End Region


#Region " SecondaryActionButtonColor notifying property "

	Private mSecondaryActionButtonColor As Color = Color.FromRgb(&H40, &H3E, &H3B)


	<Category("Brushes"), Description("Colour for secondary buttons - open file, ok, etc.")>
	Public Property SecondaryActionButtonColor As Color
		Get
			Return mSecondaryActionButtonColor
		End Get
		Set(value As Color)
			SetField(mSecondaryActionButtonColor, value, Function() SecondaryActionButtonColor)
		End Set
	End Property

#End Region


#Region " SecondaryButtonTextColor notifying property "

	Private mSecondaryButtonTextColor As Color = Color.FromRgb(&HEF, &H83, &H16)


	<Category("Brushes"), Description("Text colour for secondary action buttons - open file, ok, etc.")>
	Public Property SecondaryButtonTextColor As Color
		Get
			Return mSecondaryButtonTextColor
		End Get
		Set(value As Color)
			SetField(mSecondaryButtonTextColor, value, Function() SecondaryButtonTextColor)
		End Set
	End Property

#End Region


#Region " SecondaryButtonFrameColor notifying property "

	Private mSecondaryButtonFrameColor As Color = Color.FromRgb(&H0, &H0, &H0)


	<Category("Brushes"), Description("Frame colour for secondary buttons - open file, ok, etc.")>
	Public Property SecondaryButtonFrameColor As Color
		Get
			Return mSecondaryButtonFrameColor
		End Get
		Set(value As Color)
			SetField(mSecondaryButtonFrameColor, value, Function() SecondaryButtonFrameColor)
		End Set
	End Property

#End Region

#End Region


#Region " Common items "

#Region " GraphicsColor notifying property "

	Private mGraphicsColor As Color = Color.FromRgb(&H8B, &H86, &H81)


	<Category("Brushes"), Description("Colour for advanced graphics - waveforms, effects")>
	Public Property GraphicsColor As Color
		Get
			Return mGraphicsColor
		End Get
		Set(value As Color)
			SetField(mGraphicsColor, value, Function() GraphicsColor)
		End Set
	End Property

#End Region


#Region " GraphicsFrameColor notifying property "

	Private mGraphicsFrameColor As Color = Color.FromRgb(&H28, &H28, &H28)


	<Category("Brushes"), Description("Retired, no longer drawn: kept so that older skin files load"), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
	Public Property GraphicsFrameColor As Color
		Get
			Return mGraphicsFrameColor
		End Get
		Set(value As Color)
			SetField(mGraphicsFrameColor, value, Function() GraphicsFrameColor)
		End Set
	End Property

#End Region


#Region " GraphicsMarkColor notifying property "

	Private mGraphicsMarkColor As Color = Color.FromRgb(&HFA, &HF9, &HF9)


	<Category("Brushes"), Description("Mark colour for advanced graphics - waveforms, effects")>
	Public Property GraphicsMarkColor As Color
		Get
			Return mGraphicsMarkColor
		End Get
		Set(value As Color)
			SetField(mGraphicsMarkColor, value, Function() GraphicsMarkColor)
		End Set
	End Property

#End Region


#Region " AttentionColor notifying property "

	Private mAttentionColor As Color = Color.FromRgb(&HFF, &H0, &H0)


	<Category("Brushes"), Description("Colour for elements that need attention - playing item, erroneous file, etc.")>
	Public Property AttentionColor As Color
		Get
			Return mAttentionColor
		End Get
		Set(value As Color)
			SetField(mAttentionColor, value, Function() AttentionColor)
		End Set
	End Property

#End Region


#Region " FailedFontWeight notifying property "

	Private mFailedFontWeight As FontWeight = FontWeights.Bold


	<Category("Common Properties"), Description("Loading failed font weight (Normal, Bold)")>
	Public Property FailedFontWeight As FontWeight
		Get
			Return mFailedFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mFailedFontWeight, value, Function() FailedFontWeight)
		End Set
	End Property

#End Region


#Region " FailedFontStyle notifying property "

	Private mFailedFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Loading failed font style (Normal, Italic)")>
	Public Property FailedFontStyle As FontStyle
		Get
			Return mFailedFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mFailedFontStyle, value, Function() FailedFontStyle)
		End Set
	End Property

#End Region


#Region " DisabledTextColor notifying property "

	Private mDisabledTextColor As Color = Color.FromRgb(&H80, &H80, &H80)


	<Category("Brushes"), Description("Disabled text colour")>
	Public Property DisabledTextColor As Color
		Get
			Return mDisabledTextColor
		End Get
		Set(value As Color)
			SetField(mDisabledTextColor, value, Function() DisabledTextColor)
		End Set
	End Property

#End Region


#Region " PlaceholderTextColor notifying property "

	Private mPlaceholderTextColor As Color = Color.FromRgb(&H80, &H80, &H80)


	<Category("Brushes"), Description("Placeholder text colour")>
	Public Property PlaceholderTextColor As Color
		Get
			Return mPlaceholderTextColor
		End Get
		Set(value As Color)
			SetField(mPlaceholderTextColor, value, Function() PlaceholderTextColor)
		End Set
	End Property

#End Region


#Region " PlaceholderFontWeight notifying property "

	Private mPlaceholderFontWeight As FontWeight = FontWeights.Normal


	<Category("Common Properties"), Description("Placeholder text font weight (Normal, Bold)")>
	Public Property PlaceholderFontWeight As FontWeight
		Get
			Return mPlaceholderFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mPlaceholderFontWeight, value, Function() PlaceholderFontWeight)
		End Set
	End Property

#End Region


#Region " PlaceholderFontStyle notifying property "

	Private mPlaceholderFontStyle As FontStyle = FontStyles.Italic


	<Category("Common Properties"), Description("Placeholder text font style (Normal, Italic)")>
	Public Property PlaceholderFontStyle As FontStyle
		Get
			Return mPlaceholderFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mPlaceholderFontStyle, value, Function() PlaceholderFontStyle)
		End Set
	End Property

#End Region

#End Region


#Region " Playlist settings "

#Region " SelectedBackgroundColor notifying property "

	Private mSelectedBackgroundColor As Color = Color.FromRgb(&H4D, &H4B, &H48)


	<Category("Brushes"), Description("Background colour for selected item")>
	Public Property SelectedBackgroundColor As Color
		Get
			Return mSelectedBackgroundColor
		End Get
		Set(value As Color)
			SetField(mSelectedBackgroundColor, value, Function() SelectedBackgroundColor)
		End Set
	End Property

#End Region


#Region " SelectedForegroundColor notifying property "

	Private mSelectedForegroundColor As Color = Color.FromRgb(&H7C, &HB0, &HB8)


	<Category("Brushes"), Description("Foreground (text) colour for selected item")>
	Public Property SelectedForegroundColor As Color
		Get
			Return mSelectedForegroundColor
		End Get
		Set(value As Color)
			SetField(mSelectedForegroundColor, value, Function() SelectedForegroundColor)
		End Set
	End Property

#End Region


#Region " SelectedFrameColor notifying property "

	Private mSelectedFrameColor As Color = Color.FromRgb(&HD4, &HD4, &HD4)


	<Category("Brushes"), Description("Frame colour for selected item")>
	Public Property SelectedFrameColor As Color
		Get
			Return mSelectedFrameColor
		End Get
		Set(value As Color)
			SetField(mSelectedFrameColor, value, Function() SelectedFrameColor)
		End Set
	End Property

#End Region


#Region " NextBackgroundColor notifying property "

	Private mNextBackgroundColor As Color = Color.FromRgb(&H66, &H54, &H37)


	<Category("Brushes"), Description("Background colour for next item")>
	Public Property NextBackgroundColor As Color
		Get
			Return mNextBackgroundColor
		End Get
		Set(value As Color)
			SetField(mNextBackgroundColor, value, Function() NextBackgroundColor)
		End Set
	End Property

#End Region


#Region " NextForegroundColor notifying property "

	Private mNextForegroundColor As Color = Color.FromRgb(&HEA, &HFC, &H56)


	<Category("Brushes"), Description("Foreground (text) colour for next item")>
	Public Property NextForegroundColor As Color
		Get
			Return mNextForegroundColor
		End Get
		Set(value As Color)
			SetField(mNextForegroundColor, value, Function() NextForegroundColor)
		End Set
	End Property

#End Region


#Region " NextFrameColor notifying property "

	Private mNextFrameColor As Color = Color.FromRgb(&HEA, &HFC, &H56)


	<Category("Brushes"), Description("Frame colour for next item")>
	Public Property NextFrameColor As Color
		Get
			Return mNextFrameColor
		End Get
		Set(value As Color)
			SetField(mNextFrameColor, value, Function() NextFrameColor)
		End Set
	End Property

#End Region

#End Region


#Region " Headers "

#Region " ActionHeaderColor notifying property "

	Private mActionHeaderColor As Color = Color.FromRgb(&HD3, &HD3, &HD3)


	<Category("Brushes"), Description("Action and playlist header text colour")>
	Public Property ActionHeaderColor As Color
		Get
			Return mActionHeaderColor
		End Get
		Set(value As Color)
			SetField(mActionHeaderColor, value, Function() ActionHeaderColor)
		End Set
	End Property

#End Region


#Region " ActionHeaderFontWeight notifying property "

	Private mActionHeaderFontWeight As FontWeight = FontWeights.Bold


	<Category("Common Properties"), Description("Action and playlist header font weight (Normal, Bold)")>
	Public Property ActionHeaderFontWeight As FontWeight
		Get
			Return mActionHeaderFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mActionHeaderFontWeight, value, Function() ActionHeaderFontWeight)
		End Set
	End Property

#End Region


#Region " ActionHeaderFontStyle notifying property "

	Private mActionHeaderFontStyle As FontStyle = FontStyles.Italic


	<Category("Common Properties"), Description("Action and playlist header font style (Normal, Italic)")>
	Public Property ActionHeaderFontStyle As FontStyle
		Get
			Return mActionHeaderFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mActionHeaderFontStyle, value, Function() ActionHeaderFontStyle)
		End Set
	End Property

#End Region


#Region " SectionHeaderColor notifying property "

	Private mSectionHeaderColor As Color = Color.FromRgb(&HD3, &HD3, &HD3)


	<Category("Brushes"), Description("Section header text colour")>
	Public Property SectionHeaderColor As Color
		Get
			Return mSectionHeaderColor
		End Get
		Set(value As Color)
			SetField(mSectionHeaderColor, value, Function() SectionHeaderColor)
		End Set
	End Property

#End Region


#Region " SectionHeaderFontWeight notifying property "

	Private mSectionHeaderFontWeight As FontWeight = FontWeights.Bold


	<Category("Common Properties"), Description("Section header font weight (Normal, Bold)")>
	Public Property SectionHeaderFontWeight As FontWeight
		Get
			Return mSectionHeaderFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mSectionHeaderFontWeight, value, Function() SectionHeaderFontWeight)
		End Set
	End Property

#End Region


#Region " SectionHeaderFontStyle notifying property "

	Private mSectionHeaderFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Section header font style (Normal, Italic)")>
	Public Property SectionHeaderFontStyle As FontStyle
		Get
			Return mSectionHeaderFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mSectionHeaderFontStyle, value, Function() SectionHeaderFontStyle)
		End Set
	End Property

#End Region


#Region " ColumnHeaderColor notifying property "

	Private mColumnHeaderColor As Color = Color.FromRgb(&HD3, &HD3, &HD3)


	<Category("Brushes"), Description("Column header text colour")>
	Public Property ColumnHeaderColor As Color
		Get
			Return mColumnHeaderColor
		End Get
		Set(value As Color)
			SetField(mColumnHeaderColor, value, Function() ColumnHeaderColor)
		End Set
	End Property

#End Region


#Region " ColumnHeaderFontWeight notifying property "

	Private mColumnHeaderFontWeight As FontWeight = FontWeights.Bold


	<Category("Common Properties"), Description("Column header font weight (Normal, Bold)")>
	Public Property ColumnHeaderFontWeight As FontWeight
		Get
			Return mColumnHeaderFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mColumnHeaderFontWeight, value, Function() ColumnHeaderFontWeight)
		End Set
	End Property

#End Region


#Region " ColumnHeaderFontStyle notifying property "

	Private mColumnHeaderFontStyle As FontStyle = FontStyles.Italic


	<Category("Common Properties"), Description("Column header font style (Normal, Italic)")>
	Public Property ColumnHeaderFontStyle As FontStyle
		Get
			Return mColumnHeaderFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mColumnHeaderFontStyle, value, Function() ColumnHeaderFontStyle)
		End Set
	End Property

#End Region


#Region " ItemHeaderColor notifying property "

	Private mItemHeaderColor As Color = Color.FromRgb(&HD3, &HD3, &HD3)


	<Category("Brushes"), Description("Item header text colour")>
	Public Property ItemHeaderColor As Color
		Get
			Return mItemHeaderColor
		End Get
		Set(value As Color)
			SetField(mItemHeaderColor, value, Function() ItemHeaderColor)
		End Set
	End Property

#End Region


#Region " ItemHeaderFontWeight notifying property "

	Private mItemHeaderFontWeight As FontWeight = FontWeights.Bold


	<Category("Common Properties"), Description("Item header font weight (Normal, Bold)")>
	Public Property ItemHeaderFontWeight As FontWeight
		Get
			Return mItemHeaderFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mItemHeaderFontWeight, value, Function() ItemHeaderFontWeight)
		End Set
	End Property

#End Region


#Region " ItemHeaderFontStyle notifying property "

	Private mItemHeaderFontStyle As FontStyle = FontStyles.Italic


	<Category("Common Properties"), Description("Item header font style (Normal, Italic)")>
	Public Property ItemHeaderFontStyle As FontStyle
		Get
			Return mItemHeaderFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mItemHeaderFontStyle, value, Function() ItemHeaderFontStyle)
		End Set
	End Property

#End Region

#End Region


#Region " Action items "

#Region " ManualStartColor notifying property "

	Private mManualStartColor As Color = Color.FromRgb(&HEA, &HFC, &H56)


	<Category("Brushes"), Description("Manually started main-line action text colour")>
	Public Property ManualStartColor As Color
		Get
			Return mManualStartColor
		End Get
		Set(value As Color)
			SetField(mManualStartColor, value, Function() ManualStartColor)
		End Set
	End Property

#End Region


#Region " ActiveManualFontWeight notifying property "

	Private mActiveManualFontWeight As FontWeight = FontWeights.Bold


	<Category("Common Properties"), Description("Active main-line action with manual start font weight (Normal, Bold)")>
	Public Property ActiveManualFontWeight As FontWeight
		Get
			Return mActiveManualFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mActiveManualFontWeight, value, Function() ActiveManualFontWeight)
		End Set
	End Property

#End Region


#Region " ActiveManualFontStyle notifying property "

	Private mActiveManualFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Active main-line action with manual start font style (Normal, Italic)")>
	Public Property ActiveManualFontStyle As FontStyle
		Get
			Return mActiveManualFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mActiveManualFontStyle, value, Function() ActiveManualFontStyle)
		End Set
	End Property

#End Region


#Region " ActiveTextColor notifying property "

	Private mActiveTextColor As Color = Color.FromRgb(&HFF, &HFF, &HFF)


	<Category("Brushes"), Description("Active item text colour")>
	Public Property ActiveTextColor As Color
		Get
			Return mActiveTextColor
		End Get
		Set(value As Color)
			SetField(mActiveTextColor, value, Function() ActiveTextColor)
		End Set
	End Property

#End Region


#Region " ActiveFontWeight notifying property "

	Private mActiveFontWeight As FontWeight = FontWeights.Normal


	<Category("Common Properties"), Description("Active action font weight (Normal, Bold)")>
	Public Property ActiveFontWeight As FontWeight
		Get
			Return mActiveFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mActiveFontWeight, value, Function() ActiveFontWeight)
		End Set
	End Property

#End Region


#Region " ActiveFontStyle notifying property "

	Private mActiveFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Active action font style (Normal, Italic)")>
	Public Property ActiveFontStyle As FontStyle
		Get
			Return mActiveFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mActiveFontStyle, value, Function() ActiveFontStyle)
		End Set
	End Property

#End Region


#Region " CommentTextColor notifying property "

	Private mCommentTextColor As Color = Color.FromRgb(&HEC, &HEC, &H3D)


	<Category("Brushes"), Description("Comment item text colour")>
	Public Property CommentTextColor As Color
		Get
			Return mCommentTextColor
		End Get
		Set(value As Color)
			SetField(mCommentTextColor, value, Function() CommentTextColor)
		End Set
	End Property

#End Region


#Region " CommentFontWeight notifying property "

	Private mCommentFontWeight As FontWeight = FontWeights.Bold


	<Category("Common Properties"), Description("Comment action font weight (Normal, Bold)")>
	Public Property CommentFontWeight As FontWeight
		Get
			Return mCommentFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mCommentFontWeight, value, Function() CommentFontWeight)
		End Set
	End Property

#End Region


#Region " CommentFontStyle notifying property "

	Private mCommentFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Comment action font style (Normal, Italic)")>
	Public Property CommentFontStyle As FontStyle
		Get
			Return mCommentFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mCommentFontStyle, value, Function() CommentFontStyle)
		End Set
	End Property

#End Region


#Region " ProducerColor notifying property "

	Private mProducerColor As Color = Color.FromRgb(&HEF, &H83, &H16)


	<Category("Brushes"), Description("Producer colour")>
	Public Property ProducerColor As Color
		Get
			Return mProducerColor
		End Get
		Set(value As Color)
			SetField(mProducerColor, value, Function() ProducerColor)
		End Set
	End Property

#End Region


#Region " EffectButtonBackgroundColor notifying property "

	Private mEffectButtonBackgroundColor As Color = Color.FromRgb(&H63, &HC9, &HC0)


	<Category("Brushes"), Description("Effect background colour")>
	Public Property EffectButtonBackgroundColor As Color
		Get
			Return mEffectButtonBackgroundColor
		End Get
		Set(value As Color)
			SetField(mEffectButtonBackgroundColor, value, Function() EffectButtonBackgroundColor)
		End Set
	End Property

#End Region

#End Region


#Region " Switches and icons "

#Region " TimelineColor notifying property "

	Private mTimelineColor As Color = Color.FromRgb(&H6F, &HA3, &HFF)


	<Category("Brushes"), Description("Timeline switches and the timeline icon of a row")>
	Public Property TimelineColor As Color
		Get
			Return mTimelineColor
		End Get
		Set(value As Color)
			SetField(mTimelineColor, value, Function() TimelineColor)
		End Set
	End Property

#End Region


#Region " DelayReferenceColor notifying property "

	Private mDelayReferenceColor As Color = Color.FromRgb(&H76, &HD6, &H72)


	<Category("Brushes"), Description("Delay reference switches, the reference icon of a row and the clock icon")>
	Public Property DelayReferenceColor As Color
		Get
			Return mDelayReferenceColor
		End Get
		Set(value As Color)
			SetField(mDelayReferenceColor, value, Function() DelayReferenceColor)
		End Set
	End Property

#End Region


#Region " EffectTargetColor notifying property "

	Private mEffectTargetColor As Color = Color.FromRgb(&H63, &HC9, &HC0)


	<Category("Brushes"), Description("Target switches of an effect")>
	Public Property EffectTargetColor As Color
		Get
			Return mEffectTargetColor
		End Get
		Set(value As Color)
			SetField(mEffectTargetColor, value, Function() EffectTargetColor)
		End Set
	End Property

#End Region


#Region " SwitchColor notifying property "

	Private mSwitchColor As Color = Color.FromRgb(&HEF, &H83, &H16)


	<Category("Brushes"), Description("Start type, position, mute and effect operation switches; start type icons, drop and add marks")>
	Public Property SwitchColor As Color
		Get
			Return mSwitchColor
		End Get
		Set(value As Color)
			SetField(mSwitchColor, value, Function() SwitchColor)
		End Set
	End Property

#End Region

#End Region


#Region " PlayIndicatorColor notifying property "

	Private mPlayIndicatorColor As Color = Color.FromRgb(&HEA, &HFC, &H56)


	<Category("Brushes"), Description("Playing indicator colour")>
	Public Property PlayIndicatorColor As Color
		Get
			Return mPlayIndicatorColor
		End Get
		Set(value As Color)
			SetField(mPlayIndicatorColor, value, Function() PlayIndicatorColor)
		End Set
	End Property

#End Region


#Region " PlayFromMarkColor notifying property "

	Private mPlayFromMarkColor As Color = Color.FromRgb(&HFF, &H7A, &HE0)


	<Category("Brushes"), Description("Colour of the ""play from here"" mark and of the ""Remove all marks"" button while marks exist")>
	Public Property PlayFromMarkColor As Color
		Get
			Return mPlayFromMarkColor
		End Get
		Set(value As Color)
			SetField(mPlayFromMarkColor, value, Function() PlayFromMarkColor)
		End Set
	End Property

#End Region


#Region " MarkButtonColor notifying property "

	Private mMarkButtonColor As Color = Color.FromRgb(&H40, &H3E, &H3B)


	<Category("Brushes"), Description("Back of the buttons of the marks: Start, Stop, Set next, Set mark, Remove mark")>
	Public Property MarkButtonColor As Color
		Get
			Return mMarkButtonColor
		End Get
		Set(value As Color)
			SetField(mMarkButtonColor, value, Function() MarkButtonColor)
		End Set
	End Property

#End Region


#Region " PlayingTextColor notifying property "

	Private mPlayingTextColor As Color = Color.FromRgb(&HFF, &HFF, &HFF)


	<Category("Brushes"), Description("Playing item text colour")>
	Public Property PlayingTextColor As Color
		Get
			Return mPlayingTextColor
		End Get
		Set(value As Color)
			SetField(mPlayingTextColor, value, Function() PlayingTextColor)
		End Set
	End Property

#End Region


#Region " PlayingFontWeight notifying property "

	Private mPlayingFontWeight As FontWeight = FontWeights.Normal


	<Category("Common Properties"), Description("Playing action font weight (Normal, Bold)")>
	Public Property PlayingFontWeight As FontWeight
		Get
			Return mPlayingFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mPlayingFontWeight, value, Function() PlayingFontWeight)
		End Set
	End Property

#End Region


#Region " PlayingFontStyle notifying property "

	Private mPlayingFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Playing action font style (Normal, Italic)")>
	Public Property PlayingFontStyle As FontStyle
		Get
			Return mPlayingFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mPlayingFontStyle, value, Function() PlayingFontStyle)
		End Set
	End Property

#End Region


#Region " NextBorder notifying property "

	Private mNextBorder As Double = 2


	<Category("Common Properties"), Description("Border thickness for next action")>
	Public Property NextBorder As Double
		Get
			Return mNextBorder
		End Get
		Set(value As Double)
			SetField(mNextBorder, value, Function() NextBorder)
		End Set
	End Property

#End Region


#Region " ClockFontSize notifying property "

	Private mClockFontSize As Double = 40


	<Category("Common Properties"), Description("Large clock font size")>
	Public Property ClockFontSize As Double
		Get
			Return mClockFontSize
		End Get
		Set(value As Double)
			SetField(mClockFontSize, value, Function() ClockFontSize)
		End Set
	End Property

#End Region


#Region " ClockFontColor notifying property "

	Private mClockFontColor As Color = Color.FromRgb(&HEC, &HEC, &H3D)


	<Category("Brushes"), Description("Large clock colour")>
	Public Property ClockFontColor As Color
		Get
			Return mClockFontColor
		End Get
		Set(value As Color)
			SetField(mClockFontColor, value, Function() ClockFontColor)
		End Set
	End Property

#End Region


#Region " ClockFontWeight notifying property "

	Private mClockFontWeight As FontWeight = FontWeights.Normal


	<Category("Common Properties"), Description("Large clock font weight (Normal, Bold)")>
	Public Property ClockFontWeight As FontWeight
		Get
			Return mClockFontWeight
		End Get
		Set(value As FontWeight)
			SetField(mClockFontWeight, value, Function() ClockFontWeight)
		End Set
	End Property

#End Region


#Region " ClockFontStyle notifying property "

	Private mClockFontStyle As FontStyle = FontStyles.Normal


	<Category("Common Properties"), Description("Large clock font style (Normal, Italic)")>
	Public Property ClockFontStyle As FontStyle
		Get
			Return mClockFontStyle
		End Get
		Set(value As FontStyle)
			SetField(mClockFontStyle, value, Function() ClockFontStyle)
		End Set
	End Property

#End Region


#Region " HasUnsavedChanges notifying read-only property "

	Private mHasUnsavedChanges As Boolean


	''' <summary>
	''' True while a file is being loaded: its settings do not count as changes.
	''' </summary>
	Private mIsLoading As Boolean


	''' <summary>
	''' Whether a setting has changed since the skin was last loaded or saved.
	''' </summary>
	<DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)>
	Public ReadOnly Property HasUnsavedChanges As Boolean
		Get
			Return mHasUnsavedChanges
		End Get
	End Property


	''' <summary>
	''' Set <see cref="HasUnsavedChanges"/> and tell the listeners; not a setter, since <see cref="Load"/> copies every
	''' writable property.
	''' </summary>
	Private Sub SetHasUnsavedChanges(value As Boolean)
		SetField(mHasUnsavedChanges, value, Function() HasUnsavedChanges)
	End Sub

#End Region


#Region " Event listeners "

	''' <summary>
	''' A setting changed outside a load: the skin has unsaved changes.
	''' </summary>
	Private Sub SettingChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles Me.PropertyChanged
		If mIsLoading OrElse args.PropertyName = NameOf(HasUnsavedChanges) Then Return

		SetHasUnsavedChanges(True)
	End Sub

#End Region


#Region " Stream load / save operations "

	''' <summary>
	''' Save skin to a stream as XML; the skin then has no unsaved changes.
	''' </summary>
	Public Sub Save(strm As Stream)
		Dim xmlStr = Markup.XamlWriter.Save(Me).Replace(" ", vbCrLf & vbTab)

		Using strw As New StreamWriter(strm)
			strw.Write(xmlStr)
		End Using

		SetHasUnsavedChanges(False)
	End Sub


	''' <summary>
	''' Load skin from an XML stream. Every attribute that names a property is read; a colour the file lacks keeps the
	''' default of a new skin, or, for a colour added later than the file, the colour drawn in its place before. The skin
	''' then has no unsaved changes.
	''' </summary>
	''' <returns>The attributes that were ignored: unknown to this player, or with a value it cannot read.</returns>
	''' <remarks>A file that is not a skin shows a message box and changes nothing.</remarks>
	Public Function Load(strm As Stream) As IList(Of String)
		Dim ignored As New List(Of String)()
		Dim root As XElement

		Try
			root = XDocument.Load(strm).Root
			If root.Name.LocalName <> NameOf(SkinConfiguration) Then Throw New InvalidDataException("Not a skin file")

		Catch ex As Exception When TypeOf ex Is XmlException OrElse TypeOf ex Is InvalidDataException
			MessageBox.Show(ex.Message, "Loading skin")
			Return ignored
		End Try

		Dim loaded As New SkinConfiguration()
		Dim readNames As New HashSet(Of String)()

		For Each attr In root.Attributes()
			If attr.IsNamespaceDeclaration OrElse attr.Name.Namespace <> XNamespace.None Then Continue For

			Dim name = attr.Name.LocalName

			If TryReadProperty(loaded, name, attr.Value) Then
				readNames.Add(name)
			Else
				ignored.Add(name)
			End If
		Next

		SetLaterColors(loaded, readNames)
		CopyFrom(loaded)

		Return ignored
	End Function


	''' <summary>
	''' Set every setting to its built-in value, the Dark skin, as a load does; the skin then has no unsaved changes.
	''' </summary>
	Public Sub LoadDefault()
		CopyFrom(New SkinConfiguration())
	End Sub

#End Region


#Region " Utility "

	''' <summary>
	''' The properties a skin file sets.
	''' </summary>
	Private Shared Function WritableProperties() As IEnumerable(Of Reflection.PropertyInfo)
		Return GetType(SkinConfiguration).GetProperties().Where(Function(pi) pi.CanWrite AndAlso pi.GetIndexParameters().Length = 0)
	End Function


	''' <summary>
	''' Take every setting of <paramref name="source"/>; the changes are not unsaved ones, and the skin then has none.
	''' </summary>
	Private Sub CopyFrom(source As SkinConfiguration)
		mIsLoading = True

		Try
			For Each pi In WritableProperties()
				pi.SetValue(Me, pi.GetValue(source))
			Next
		Finally
			mIsLoading = False
		End Try

		SetHasUnsavedChanges(False)
	End Sub


	''' <summary>
	''' Set the property <paramref name="name"/> of <paramref name="skin"/> from its text in a skin file.
	''' </summary>
	''' <returns>False when there is no such property or the text is not a value of its type.</returns>
	Private Shared Function TryReadProperty(skin As SkinConfiguration, name As String, text As String) As Boolean
		Dim pi = WritableProperties().FirstOrDefault(Function(p) p.Name = name)
		If pi Is Nothing Then Return False

		Try
			pi.SetValue(skin, TypeDescriptor.GetConverter(pi.PropertyType).ConvertFromInvariantString(text))
			Return True

		Catch ex As Exception
			' The type converters throw plain exceptions for text they cannot read
			Return False
		End Try
	End Function


	''' <summary>
	''' A colour added to the skin after a file was saved takes the colour that was drawn in its place before.
	''' </summary>
	Private Shared Sub SetLaterColors(skin As SkinConfiguration, readNames As ICollection(Of String))
		If Not readNames.Contains(NameOf(TimelineColor)) Then
			skin.TimelineColor = skin.AttentionColor
		End If

		If Not readNames.Contains(NameOf(DelayReferenceColor)) Then
			skin.DelayReferenceColor = skin.ActionButtonBackgroundColor
		End If

		If Not readNames.Contains(NameOf(EffectTargetColor)) Then
			skin.EffectTargetColor = skin.EffectButtonBackgroundColor
		End If

		If Not readNames.Contains(NameOf(SwitchColor)) Then
			skin.SwitchColor = skin.ActionButtonBackgroundColor
		End If

		If Not readNames.Contains(NameOf(MarkButtonColor)) Then
			skin.MarkButtonColor = skin.SecondaryActionButtonColor
		End If

		If Not readNames.Contains(NameOf(SecondaryButtonFrameColor)) Then
			skin.SecondaryButtonFrameColor = skin.ActionButtonFrameColor
		End If

		If Not readNames.Contains(NameOf(PlaceholderTextColor)) Then
			skin.PlaceholderTextColor = skin.DisabledTextColor
		End If

		If Not readNames.Contains(NameOf(PlayingTextColor)) Then
			skin.PlayingTextColor = skin.ActiveTextColor
		End If
	End Sub

#End Region

End Class
