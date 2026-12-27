Imports System.ComponentModel


Public Class ParallelPlayButton
	Inherits Button

#Region " IsPlaying dependency property "

	Public Shared ReadOnly IsPlayingProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(IsPlaying), GetType(Boolean), GetType(ParallelPlayButton))


	<Category("Common Properties"), Description("Whether the action is being played")>
	Public Property IsPlaying As Boolean
		Get
			Return CBool(GetValue(IsPlayingProperty))
		End Get
		Set(value As Boolean)
			SetValue(IsPlayingProperty, value)
		End Set
	End Property

#End Region


#Region " IsPaused dependency property "

	Public Shared ReadOnly IsPausedProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(IsPaused), GetType(Boolean), GetType(ParallelPlayButton))


	<Category("Common Properties"), Description("Whether the action is paused and waits for Resume")>
	Public Property IsPaused As Boolean
		Get
			Return CBool(GetValue(IsPausedProperty))
		End Get
		Set(value As Boolean)
			SetValue(IsPausedProperty, value)
		End Set
	End Property

#End Region

End Class
