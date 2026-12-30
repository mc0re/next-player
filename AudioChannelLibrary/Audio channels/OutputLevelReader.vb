Imports System.ComponentModel
Imports System.Threading
Imports System.Windows
Imports Common


''' <summary>
''' The current peak levels of a physical channel for a view: what the player sends to it, and what Windows reports for
''' the endpoint the channel plays to, where it reports one (not for ASIO or an endpoint not found).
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
    ''' The endpoint meter; Nothing while there is no device level.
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


#Region " PlayerPeak notifying property "

    Private mPlayerPeak As Single


    ''' <summary>
    ''' The peak of what the player sent to the channel since the previous update, 0..1 (linear, 1 = full scale).
    ''' </summary>
    Public Property PlayerPeak As Single
        Get
            Return mPlayerPeak
        End Get
        Private Set(value As Single)
            SetField(mPlayerPeak, value, Function() PlayerPeak)
        End Set
    End Property

#End Region


#Region " IsClipped notifying property "

    Private mIsClipped As Boolean


    ''' <summary>
    ''' Whether the output clipped lately (<see cref="OutputLevelMeter.IsClipped"/>): True while it clips and
    ''' <see cref="OutputLevelMeter.ClipHoldMilliseconds"/> after; only for outputs on a device mixer.
    ''' </summary>
    Public Property IsClipped As Boolean
        Get
            Return mIsClipped
        End Get
        Private Set(value As Boolean)
            SetField(mIsClipped, value, Function() IsClipped)
        End Set
    End Property

#End Region


#Region " DevicePeak notifying property "

    Private mDevicePeak As Single


    ''' <summary>
    ''' The peak Windows reported for the endpoint at the last update, 0..1; 0 without a device level.
    ''' </summary>
    ''' <remarks>
    ''' Before the Windows volume and mute, all programs, after whatever mixing the driver does before its meter.
    ''' </remarks>
    Public Property DevicePeak As Single
        Get
            Return mDevicePeak
        End Get
        Private Set(value As Single)
            SetField(mDevicePeak, value, Function() DevicePeak)
        End Set
    End Property

#End Region


#Region " DeviceSource notifying property "

    Private mDeviceSource As OutputLevelSource = OutputLevelSource.None


    ''' <summary>
    ''' Where <see cref="DevicePeak"/> came from at the last update: the endpoint's channel, the whole endpoint or none.
    ''' </summary>
    Public Property DeviceSource As OutputLevelSource
        Get
            Return mDeviceSource
        End Get
        Private Set(value As OutputLevelSource)
            If mDeviceSource = value Then Return

            mDeviceSource = value
            RaisePropertyChanged(Function() DeviceSource)
            RaisePropertyChanged(Function() HasDeviceLevel)
        End Set
    End Property


    ''' <summary>
    ''' Whether Windows reports a level for the channel's endpoint (<see cref="DevicePeak"/>).
    ''' </summary>
    Public ReadOnly Property HasDeviceLevel As Boolean
        Get
            Return mDeviceSource <> OutputLevelSource.None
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
    ''' Read the levels now: sets <see cref="PlayerPeak"/>, <see cref="IsClipped"/>, <see cref="DevicePeak"/> and
    ''' <see cref="DeviceSource"/>.
    ''' </summary>
    ''' <remarks>UI thread. Never throws for a device failure: there is no device level until the endpoint works.</remarks>
    Public Sub Update()
        If mIsDisposed Then Return

        If Interlocked.Exchange(mIsStale, 0) = 1 Then
            OpenEndpoint()
        ElseIf mRetryCountdown > 0 Then
            mRetryCountdown -= 1
            If mRetryCountdown = 0 Then OpenEndpoint()
        End If

        PlayerPeak = Limit(mChannel.LevelMeter.ReadDisplayPeak())
        IsClipped = mChannel.LevelMeter.IsClipped
        DevicePeak = Limit(ReadDevicePeak())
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
    ''' Find the channel's endpoint and open its meter; without one there is no device level.
    ''' </summary>
    Private Sub OpenEndpoint()
        ReleaseMeter()
        mRetryCountdown = 0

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


    ''' <summary>
    ''' The peak of the endpoint channel the physical channel plays on, else of the whole endpoint; 0 without a meter.
    ''' </summary>
    ''' <remarks>Sets <see cref="DeviceSource"/>. A failure (the endpoint is gone) drops the meter and retries later.</remarks>
    Private Function ReadDevicePeak() As Single
        If mMeter Is Nothing Then
            DeviceSource = OutputLevelSource.None
            Return 0
        End If

        Try
            Dim channelIdx = mChannel.DeviceChannel - 1

            If channelIdx >= 0 AndAlso channelIdx < mChannelPeaks.Length Then
                mMeter.ReadChannelPeaks(mChannelPeaks)
                DeviceSource = OutputLevelSource.EndpointChannel
                Return mChannelPeaks(channelIdx)
            End If

            Dim master = mMeter.ReadMasterPeak()
            DeviceSource = OutputLevelSource.EndpointMaster
            Return master

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            ReleaseMeter()
            mRetryCountdown = RetryUpdates
            DeviceSource = OutputLevelSource.None
            Return 0
        End Try
    End Function


    ''' <summary>
    ''' A peak for the view: NaN and values below <see cref="SilencePeak"/> are 0, values above 1 are 1.
    ''' </summary>
    Private Shared Function Limit(value As Single) As Single
        If Single.IsNaN(value) OrElse value < SilencePeak Then Return 0
        If value > 1 Then Return 1

        Return value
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
