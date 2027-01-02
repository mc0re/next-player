Imports System.Timers
Imports Common
Imports AudioPlayerLibrary


''' <summary>
''' Sets a given slide on a running PowerPoint instance.
''' </summary>
<Serializable()>
Public Class PlayerActionPowerPoint
	Inherits PlayerAction
	Implements ICommandIssuer

#Region " Fields "

	''' <summary>
	''' The refresh timer of each presenter (by its index) whose shown slide is kept from timing out; under its own lock.
	''' </summary>
	Private Shared ReadOnly sRefreshTimers As New Dictionary(Of Integer, Timer)()

#End Region


#Region " PresenterIndex notifying property "

	Private mPresenterIndex As Integer


	''' <summary>
	''' Index of the presenter as specified in Settings.
	''' </summary>
	Public Property PresenterIndex As Integer
		Get
			Return mPresenterIndex
		End Get
		Set(value As Integer)
			If mPresenterIndex = value Then Return

			mPresenterIndex = value
			RaisePropertyChanged(Function() PresenterIndex)
		End Set
	End Property

#End Region


#Region " SetSlideAction notifying property "

	Private mSetSlideAction As SetSlideActions = SetSlideActions.SetByIndex


	Public Property SetSlideAction As SetSlideActions
		Get
			Return mSetSlideAction
		End Get
		Set(value As SetSlideActions)
			mSetSlideAction = value
			RaisePropertyChanged(Function() SetSlideAction)
		End Set
	End Property

#End Region


#Region " SlideIndex notifying property "

	Private mSlideIndex As Integer = 1


	''' <summary>
	''' Used if slide action is SetByIndex.
	''' </summary>
	''' <value>1-N</value>
	Public Property SlideIndex As Integer
		Get
			Return mSlideIndex
		End Get
		Set(value As Integer)
			If mSlideIndex = value Then Return

			Dim pres As IPresenterReference

			Try
				pres = GetReferences()
			Catch ex As Exception
				' Connection to the presenter was aborted
				pres = Nothing
			End Try

			Try
				If pres IsNot Nothing AndAlso pres.IsInitialized Then
					value = Math.Max(value, pres.MinSlideNumber)
					value = Math.Min(value, pres.MaxSlideNumber)
				End If

			Catch ex As Exception
				' Connection to the presenter was aborted, save as is
			End Try

			mSlideIndex = value
			RaisePropertyChanged(Function() SlideIndex)
		End Set
	End Property

#End Region


#Region " Init and clean-up "

	Public Sub New()
		Name = "Show PowerPoint slide"
		HasDuration = True
		ExecutionType = ExecutionTypes.MainContinuePrev
	End Sub

#End Region


#Region " Utility "

	''' <summary>
	''' Get reference for the given presenter (by index).
	''' </summary>
	Private Function GetReferences() As IPresenterReference
		Return PresenterFactory.GetReference(PresenterIndex)
	End Function


	''' <summary>
	''' Set current slide by index (1-based).
	''' </summary>
	Private Sub SetSlideByNumber(slideNumber As Integer)
		Dim pres = GetReferences()
		Debug.Assert(pres IsNot Nothing AndAlso pres.IsInitialized)

		pres.SetSlideByNumber(slideNumber, Me)
	End Sub


	''' <summary>
	''' Advance to the next slide.
	''' </summary>
	Private Sub SetNextSlide()
		Dim pres = GetReferences()
		Debug.Assert(pres IsNot Nothing AndAlso pres.IsInitialized)

		ChangeWithoutSaveMark(Sub() SlideIndex = pres.CurrentSlideNumber + 1)
		SetSlideByNumber(SlideIndex)
	End Sub


	''' <summary>
	''' Go to the previous slide.
	''' </summary>
	Private Sub SetPreviousSlide()
		Dim pres = GetReferences()
		Debug.Assert(pres IsNot Nothing AndAlso pres.IsInitialized)

		ChangeWithoutSaveMark(Sub() SlideIndex = pres.CurrentSlideNumber - 1)
		SetSlideByNumber(SlideIndex)
	End Sub


	''' <summary>
	''' Set the slide on the presenter, then keep the shown slide refreshed when the presenter's update timer is on.
	''' </summary>
	Private Sub ShowSlide()
		Dim pres = GetReferences()
		If pres Is Nothing Then Return

		If Not pres.IsInitialized Then pres.OpenApplication()
		If Not pres.IsInitialized Then Return

		Select Case SetSlideAction
			Case SetSlideActions.SetByIndex
				SetSlideByNumber(SlideIndex)

			Case SetSlideActions.SetNext
				SetNextSlide()

			Case SetSlideActions.SetPrevious
				SetPreviousSlide()
		End Select

		Dim config = InterfaceMapper.GetImplementation(Of IPresenterConfiguration)().GetPresenter(PresenterIndex)
		If config Is Nothing OrElse Not config.UseUpdateTimer Then Return

		' Minutes to milliseconds
		StartRefresh(PresenterIndex, config.PowerPointUpdateInterval * SecondsInMinute * MillisecondsInSecond)
	End Sub

#End Region


#Region " PlayerAction overrides "

	''' <summary>
	''' Show the slide; the action ends once the slide is set, also when it cannot be set. The slide stays shown.
	''' </summary>
	''' <remarks>
	''' UI thread. With the presenter's update timer on, the shown slide is refreshed from then on until a reset
	''' (<see cref="Reset"/>), whichever action set it.
	''' </remarks>
	Public Overrides Sub Start()
		MyBase.Start()

		Try
			ShowSlide()
		Finally
			MyBase.Stop(False)
		End Try
	End Sub

#End Region


#Region " Additional actions "

	''' <summary>
	''' End the slide shows the player has connected to and stop refreshing their slides; PowerPoint stays open.
	''' </summary>
	''' <remarks>Runs on the UI thread, as the slide actions do.</remarks>
	Public Shared Sub Reset()
		StopRefresh()
		PresenterFactory.EndSlideShows()
	End Sub

#End Region


#Region " Refresh slides "

	''' <summary>
	''' Refresh the slide the presenter shows every <paramref name="interval"/> ms from now on, so that kiosk mode does
	''' not time out; a refresh already running for the presenter starts over.
	''' </summary>
	''' <remarks>UI thread.</remarks>
	Private Shared Sub StartRefresh(presenterIndex As Integer, interval As Double)
		SyncLock sRefreshTimers
			Dim timer As Timer = Nothing

			If Not sRefreshTimers.TryGetValue(presenterIndex, timer) Then
				timer = New Timer With {.AutoReset = True}
				AddHandler timer.Elapsed, Sub() RefreshCurrentSlide(presenterIndex)
				sRefreshTimers.Add(presenterIndex, timer)
			End If

			timer.Stop()
			timer.Interval = interval
			timer.Start()
		End SyncLock
	End Sub


	''' <summary>
	''' Stop refreshing the slides of all presenters.
	''' </summary>
	Private Shared Sub StopRefresh()
		SyncLock sRefreshTimers
			For Each timer In sRefreshTimers.Values
				timer.Dispose()
			Next

			sRefreshTimers.Clear()
		End SyncLock
	End Sub


	''' <summary>
	''' Prevent timeout in kiosk mode: go to a neighbouring slide and back to the one the presenter shows.
	''' </summary>
	''' <remarks>Runs on a pool thread (the timer's).</remarks>
	Private Shared Sub RefreshCurrentSlide(presenterIndex As Integer)
		Dim pres = PresenterFactory.GetReference(presenterIndex)
		If pres Is Nothing OrElse Not pres.IsInitialized Then Return

		Dim origSlide = pres.CurrentSlideNumber
		Dim tempSlide = origSlide - 1
		If tempSlide < 1 Then tempSlide = origSlide + 1

		pres.SetSlideByNumber(tempSlide, Nothing)
		pres.SetSlideByNumber(origSlide, Nothing)
	End Sub

#End Region


#Region " ToString "

	Public Overrides Function ToString() As String
		Dim action = SetSlideAction.ToString()

		If SetSlideAction = SetSlideActions.SetByIndex Then
			action = String.Format("{0} {1}", action, SlideIndex)
		End If

		Return String.Format("{0} {1}", MyBase.ToString(), action)
	End Function

#End Region

End Class
