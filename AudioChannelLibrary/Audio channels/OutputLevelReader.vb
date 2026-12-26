Imports System.ComponentModel
Imports System.Threading
Imports System.Windows
Imports Common


''' <summary>
''' The current peak level of a physical channel for a view: as Windows reports it for the endpoint the channel plays
''' to, or the player's own samples where Windows reports none (ASIO, endpoint not found).
''' </summary>
''' <remarks>
''' Created, polled (<see cref="Update"/>) and disposed on the UI thread, typically by a timer 20 to 30 times a second.
''' Holds the endpoint's peak meter only while it lives (no callbacks); Dispose releases it. Does not take from
''' <see cref="OutputLevelMeter.ReadAndReset"/>.
''' </remarks>
Public Class OutputLevelReader
    Inherits PropertyChangedHelper
    Implements IDisposable

#Region " Constants "

    ''' <summary>
    ''' A peak below this (-100 dB) reads as silence: an idle endpoint reports tiny values instead of 0.
    ''' </summary>
    Private Const SilencePeak As Single = 0.00001F


    ''' <summary>
    ''' After a failed open or read of the endpoint meter, the number of updates before the next attempt.
    ''' </summary>
    Friend Const RetryUpdates As Integer = 25

#End Region


#Region " Fields "

    Private ReadOnly mChannel As AudioPhysicalChannel


    Private ReadOnly mOpenMeter As Func(Of String, IEndpointMeter)


    ''' <summary>
    ''' The endpoint meter; Nothing while the player's level is read.
    ''' </summary>
    Private mMeter As IEndpointMeter


    ''' <summary>
    ''' The buffer for the channel peaks of <see cref="mMeter"/>.
    ''' </summary>
    Private mChannelPeaks As Single() = {}


    ''' <summary>
    ''' 1 when the endpoint must be looked up again at the next update; set from any thread.
    ''' </summary>
    Private mIsStale As Integer = 1


    ''' <summary>
    ''' Updates left before the next attempt after a failure; 0 = no attempt pending.
    ''' </summary>
    Private mRetryCountdown As Integer


    Private mIsListening As Boolean


    Private mIsDisposed As Boolean

#End Region


#Region " Peak notifying property "

    Private mPeak As Single


    ''' <summary>
    ''' The peak at the last update, 0..1 (linear, 1 = full scale).
    ''' </summary>
    Public Property Peak As Single
        Get
            Return mPeak
        End Get
        Private Set(value As Single)
            SetField(mPeak, value, Function() Peak)
        End Set
    End Property

#End Region


#Region " Source notifying property "

    Private mSource As OutputLevelSource = OutputLevelSource.Player


    ''' <summary>
    ''' Where <see cref="Peak"/> came from at the last update.
    ''' </summary>
    Public Property Source As OutputLevelSource
        Get
            Return mSource
        End Get
        Private Set(value As OutputLevelSource)
            If mSource = value Then Return

            mSource = value
            RaisePropertyChanged(Function() Source)
            RaisePropertyChanged(Function() IsDriverLevel)
        End Set
    End Property


    ''' <summary>
    ''' Whether <see cref="Peak"/> is what Windows reports for the endpoint, not the player's own samples.
    ''' </summary>
    Public ReadOnly Property IsDriverLevel As Boolean
        Get
            Return mSource <> OutputLevelSource.Player
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Read the level of the given channel; follows changes of its output and of the audio devices.
    ''' </summary>
    ''' <remarks>UI thread.</remarks>
    Public Sub New(channel As AudioPhysicalChannel)
        Me.New(channel, AddressOf EndpointMeter.Open)

        WeakEventManager(Of AudioChangedListener, EventArgs).
            AddHandler(AudioChangedListener.Instance, NameOf(AudioChangedListener.DevicesUpdated), AddressOf DevicesUpdatedHandler)
        mIsListening = True
    End Sub


    ''' <summary>
    ''' Read the level of the given channel, opening endpoint meters with the given function.
    ''' </summary>
    ''' <remarks>Does not listen to device changes: call <see cref="Invalidate"/> instead.</remarks>
    Friend Sub New(channel As AudioPhysicalChannel, openMeter As Func(Of String, IEndpointMeter))
        If channel Is Nothing Then Throw New ArgumentNullException(NameOf(channel))

        mChannel = channel
        mOpenMeter = openMeter
        PropertyChangedEventManager.AddHandler(channel, AddressOf ChannelPropertyChangedHandler, String.Empty)
    End Sub


    ''' <summary>
    ''' Release the endpoint meter and stop following the channel and the devices.
    ''' </summary>
    ''' <remarks>UI thread.</remarks>
    Public Sub Dispose() Implements IDisposable.Dispose
        If mIsDisposed Then Return

        mIsDisposed = True
        PropertyChangedEventManager.RemoveHandler(mChannel, AddressOf ChannelPropertyChangedHandler, String.Empty)

        If mIsListening Then
            WeakEventManager(Of AudioChangedListener, EventArgs).
                RemoveHandler(AudioChangedListener.Instance, NameOf(AudioChangedListener.DevicesUpdated), AddressOf DevicesUpdatedHandler)
        End If

        ReleaseMeter()
    End Sub

#End Region


#Region " Event listeners "

    ''' <remarks>UI thread: the channel is edited there.</remarks>
    Private Sub ChannelPropertyChangedHandler(sender As Object, args As PropertyChangedEventArgs)
        Select Case args.PropertyName
            Case NameOf(AudioPhysicalChannel.AudioInterface), NameOf(AudioPhysicalChannel.AudioInterfaceType),
                 String.Empty, Nothing
                Invalidate()
        End Select
    End Sub


    ''' <remarks>Thread pool thread: only marks the endpoint for a new lookup.</remarks>
    Private Sub DevicesUpdatedHandler(sender As Object, args As EventArgs)
        Invalidate()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Read the level now: sets <see cref="Peak"/> and <see cref="Source"/>.
    ''' </summary>
    ''' <remarks>UI thread. Never throws for a device failure: the player's level is read until the endpoint works.</remarks>
    Public Sub Update()
        If mIsDisposed Then Return

        If Interlocked.Exchange(mIsStale, 0) = 1 Then
            OpenEndpoint()
        ElseIf mRetryCountdown > 0 Then
            mRetryCountdown -= 1
            If mRetryCountdown = 0 Then OpenEndpoint()
        End If

        Dim value = If(mMeter Is Nothing, ReadPlayerPeak(), ReadEndpointPeak())

        If Single.IsNaN(value) OrElse value < SilencePeak Then
            value = 0
        ElseIf value > 1 Then
            value = 1
        End If

        Peak = value
    End Sub


    ''' <summary>
    ''' Look up the endpoint again at the next update.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Friend Sub Invalidate()
        Interlocked.Exchange(mIsStale, 1)
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Find the channel's endpoint and open its meter; without one the player's level is read.
    ''' </summary>
    Private Sub OpenEndpoint()
        ReleaseMeter()
        mRetryCountdown = 0

        ' Start the player's peak afresh: it collected while the endpoint was read
        mChannel.LevelMeter.ReadDisplayPeak()

        Dim endpointId As String = Nothing

        Try
            endpointId = mChannel.AudioInterface?.FindEndpointId()
            If String.IsNullOrEmpty(endpointId) Then Return

            mMeter = mOpenMeter(endpointId)

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            mMeter = Nothing
        End Try

        If mMeter Is Nothing Then
            mRetryCountdown = RetryUpdates
            Return
        End If

        mChannelPeaks = New Single(Math.Max(0, mMeter.ChannelCount) - 1) {}
    End Sub


    Private Function ReadPlayerPeak() As Single
        Source = OutputLevelSource.Player
        Return mChannel.LevelMeter.ReadDisplayPeak()
    End Function


    ''' <summary>
    ''' The peak of the endpoint channel the physical channel plays on, else of the whole endpoint.
    ''' </summary>
    ''' <remarks>A failure (the endpoint is gone) drops the meter and retries later.</remarks>
    Private Function ReadEndpointPeak() As Single
        Try
            Dim channelIdx = mChannel.DeviceChannel - 1

            If channelIdx >= 0 AndAlso channelIdx < mChannelPeaks.Length Then
                mMeter.ReadChannelPeaks(mChannelPeaks)
                Source = OutputLevelSource.EndpointChannel
                Return mChannelPeaks(channelIdx)
            End If

            Dim master = mMeter.ReadMasterPeak()
            Source = OutputLevelSource.EndpointMaster
            Return master

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            ReleaseMeter()
            mRetryCountdown = RetryUpdates

            ' The player's peak collected while the endpoint was read
            mChannel.LevelMeter.ReadDisplayPeak()
            Source = OutputLevelSource.Player
            Return 0
        End Try
    End Function


    Private Sub ReleaseMeter()
        Dim meter = mMeter
        mMeter = Nothing
        mChannelPeaks = {}

        Try
            meter?.Dispose()
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            ' Already gone with its device
        End Try
    End Sub

#End Region

End Class
