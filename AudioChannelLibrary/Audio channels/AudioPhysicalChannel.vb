Imports System.ComponentModel
Imports System.Threading.Tasks
Imports System.Xml.Serialization
Imports Common
Imports NAudio.Wave.SampleProviders


''' <summary>
''' Manages a connection to the physical audio output device.
''' </summary>
<Serializable>
<CLSCompliant(True)>
Public Class AudioPhysicalChannel
    Inherits ChannelBase
    Implements IPhysicalChannel, IVolumeController, IPoint3D

#Region " Constants "

    Private Const DefaultChannelDescription As String = "Audio device"

#End Region


#Region " AudioInterfaceType notifying property "

    <NonSerialized>
    Private mAudioInterfaceType As TypeImplementationInfo


    ''' <summary>
    ''' Used to change the interface.
    ''' </summary>
    ''' <remarks>
    ''' A type other than the current interface's creates a fresh interface with default settings;
    ''' the type of the current interface keeps it, with the settings loaded from the file.
    ''' </remarks>
    <XmlIgnore>
    Public Property AudioInterfaceType As TypeImplementationInfo
        Get
            Return mAudioInterfaceType
        End Get
        Set(value As TypeImplementationInfo)
            If mAudioInterfaceType = value Then Return

            SetField(mAudioInterfaceType, value, Function() AudioInterfaceType)

            If mAudioInterface?.GetType() Is value.ImplementingType Then Return

            AudioInterface = CType(
                Activator.CreateInstance(value.ImplementingType),
                AudioOutputInterfaceBase)
        End Set
    End Property

#End Region


#Region " AudioInterfaceTypeList shared notifying property "

    ''' <summary>
    ''' The available audio interface types; tests replace them with their own.
    ''' </summary>
    Private Shared ReadOnly sAudioInterfaceTypeList As New BindingList(Of TypeImplementationInfo)()


    ''' <summary>
    ''' A collection of available audio interface types.
    ''' </summary>
    <XmlIgnore>
    Public Shared Property AudioInterfaceTypeList As IList(Of TypeImplementationInfo)
        Get
            Return sAudioInterfaceTypeList
        End Get
        Set(value As IList(Of TypeImplementationInfo))
            sAudioInterfaceTypeList.Clear()

            For Each item In value
                sAudioInterfaceTypeList.Add(item)
            Next
        End Set
    End Property

#End Region


#Region " AudioInterface notifying property "

    Private WithEvents mAudioInterface As AudioOutputInterfaceBase


    ''' <summary>
    ''' The actual audio interface behind the channel.
    ''' </summary>
    Public Property AudioInterface As AudioOutputInterfaceBase
        Get
            Return mAudioInterface
        End Get
        Set(value As AudioOutputInterfaceBase)
            If value Is Nothing Then Throw New ArgumentNullException(NameOf(value), "An output needs an audio interface.")

            ' SetField is not sufficient here, as the property is not updated upon its RaisePropertyChanged
            If value.Equals(mAudioInterface) Then Return
            mAudioInterface = value
            RaisePropertyChanged(Function() AudioInterface)

            Dim implInfo = AudioInterfaceTypeList.FirstOrDefault(
                Function(m) m.ImplementingType = value.GetType())

            If implInfo Is Nothing Then
                implInfo = New TypeImplementationInfo With {
                    .Name = "Undefined " & value.GetType().Name,
                    .ImplementingType = value.GetType()
                    }
            End If

            AudioInterfaceType = implInfo
        End Set
    End Property


    Private Sub AudioInterfacePropertyChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles mAudioInterface.PropertyChanged
        Dim p = mAudioInterface.GetType().GetProperty(args.PropertyName)
        ' Ignore read-only properties
        If Not p.CanWrite Then Return

        RaisePropertyChanged(Function() AudioInterface)
    End Sub

#End Region


#Region " DeviceChannel notifying property "

    Private mDeviceChannel As Integer = 1


    ''' <summary>
    ''' The channel on the actual output device (1-based).
    ''' Max is defined by <see cref="AudioOutputInterfaceBase.Channels"/>.
    ''' </summary>
    Public Property DeviceChannel As Integer
        Get
            Return mDeviceChannel
        End Get
        Set(value As Integer)
            SetField(mDeviceChannel, value, Function() DeviceChannel)
        End Set
    End Property

#End Region


#Region " Volume notifying property "

    Private mVolume As Single = 1


    ''' <summary>
    ''' Volume multiplier, 0-1.
    ''' </summary>
    Public Property Volume As Single Implements IVolumeController.Volume
        Get
            Return mVolume
        End Get
        Set(value As Single)
            SetField(mVolume, value, Function() Volume)
        End Set
    End Property

#End Region


#Region " Delay notifying property "

    Private mDelay As Single


    ''' <summary>
    ''' Delay in milliseconds.
    ''' </summary>
    Public Property Delay As Single
        Get
            Return mDelay
        End Get
        Set(value As Single)
            SetField(mDelay, value, Function() Delay)
        End Set
    End Property

#End Region


#Region " ReversedPhase notifying property "

    Private mReversedPhase As Boolean


    ''' <summary>
    ''' Whether the phase should be reversed.
    ''' </summary>
    Public Property ReversedPhase As Boolean
        Get
            Return mReversedPhase
        End Get
        Set(value As Boolean)
            SetField(mReversedPhase, value, Function() ReversedPhase)
        End Set
    End Property

#End Region


#Region " X notifying property "

    Private mX As Double


    ''' <summary>
    ''' X-location of the actual output.
    ''' </summary>
    Public Property X As Double Implements IPoint3D.X
        Get
            Return mX
        End Get
        Set(value As Double)
            SetField(mX, value, Function() X)
        End Set
    End Property

#End Region


#Region " Y notifying property "

    Private mY As Double


    ''' <summary>
    ''' Y-location of the actual output.
    ''' </summary>
    Public Property Y As Double Implements IPoint3D.Y
        Get
            Return mY
        End Get
        Set(value As Double)
            SetField(mY, value, Function() Y)
        End Set
    End Property

#End Region


#Region " Z notifying property "

    Private mZ As Double


    ''' <summary>
    ''' Z-location of the actual output.
    ''' </summary>
    Public Property Z As Double Implements IPoint3D.Z
        Get
            Return mZ
        End Get
        Set(value As Double)
            SetField(mZ, value, Function() Z)
        End Set
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' The level played on this output, measured by the sample providers that play on it.
    ''' </summary>
    <XmlIgnore>
    Public ReadOnly Property LevelMeter As New OutputLevelMeter()

#End Region


#Region " Init and clean-up "

    Shared Sub New()
        CollectImplementations(GetType(IAudioOutputInterface), sAudioInterfaceTypeList)
    End Sub


    ''' <summary>
    ''' Create a default output.
    ''' </summary>
    Public Sub New()
        Description = DefaultChannelDescription

        Dim defAudioType = InterfaceMapper.GetImplementingType(Of IAudioOutputInterface)()

        Dim ifType = AudioInterfaceTypeList.SingleOrDefault(
            Function(info) info.ImplementingType = defAudioType)

        If ifType Is Nothing Then
            Throw New ArgumentException($"Interface type '{defAudioType?.Name}' is not found in the list of available implementations.")
        End If

        AudioInterfaceType = ifType
    End Sub

#End Region


#Region " ICloneable implementation "

    ''' <summary>
    ''' A copy with an audio interface of its own.
    ''' </summary>
    Public Overrides Function Clone() As Object
        Dim copy = CType(MyBase.Clone(), AudioPhysicalChannel)
        copy.AudioInterface = CType(AudioInterface.Clone(), AudioOutputInterfaceBase)

        Return copy
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' The outputs playing a test tone, of any environment.
    ''' </summary>
    Private Shared ReadOnly sTestToneChannels As New List(Of AudioPhysicalChannel)()


    ''' <summary>
    ''' Guards <see cref="mTestInput"/> and <see cref="mTestToneNumber"/>: a hosted tone is set up on a pool thread.
    ''' </summary>
    Private ReadOnly mTestToneLock As New Object()


    ''' <summary>
    ''' The test tone on the device host; Nothing when none plays there.
    ''' </summary>
    Private mTestInput As DeviceInput


    ''' <summary>
    ''' Counts the test tones asked for: a hosted tone whose number is no longer current was stopped while its device
    ''' opened.
    ''' </summary>
    Private mTestToneNumber As Integer


    ''' <summary>
    ''' Stop the test tones of all outputs, also of deleted ones and of other environments.
    ''' </summary>
    ''' <remarks>Runs on the UI thread.</remarks>
    Public Shared Sub StopAllTestSounds()
        For Each ch In sTestToneChannels.ToList()
            ch.StopTestSound()
        Next
    End Sub


    ''' <summary>
    ''' Play a test tone on this output, through the given link.
    ''' </summary>
    ''' <remarks>
    ''' Runs on the UI thread; a device failure is shown in the message list. The tone joins the mix of the output's
    ''' device host once the device is open (opened on a pool thread). A change of the output's or the link's volume is
    ''' heard while the tone plays.
    ''' </remarks>
    Public Sub PlayTestSound(Optional link As AudioChannelLink = Nothing)
        StopTestSound()

        If link Is Nothing Then
            link = New AudioChannelLink() With {.Physical = Channel}
        End If

        Dim hosts = InterfaceMapper.GetImplementation(Of IOutputDeviceHosts)(True)

        If hosts Is Nothing Then
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                "Physical channel '{0}' cannot play the test tone: no output device host.", Description)
            Return
        End If

        PlayHostedTestSound(hosts, link)
        sTestToneChannels.Add(Me)
        IsActive = True
    End Sub


    ''' <summary>
    ''' Stop the test tone.
    ''' </summary>
    ''' <remarks>Runs on the UI thread; the tone fades out and leaves the device's mix by itself.</remarks>
    Public Sub StopTestSound()
        Dim input As DeviceInput

        SyncLock mTestToneLock
            mTestToneNumber += 1
            input = mTestInput
            mTestInput = Nothing
        End SyncLock

        input?.Stop()

        sTestToneChannels.RemoveAll(Function(ch) ch Is Me)
        IsActive = False
    End Sub

#End Region


#Region " Utility "

    Private Class TestSoundPlaybackInfo
        Inherits AudioPlaybackInfo

        Public Sub New()
            PanningModel = PanningModels.ConstantPower
            Panning = 0
            IsMuted = False
            Volume = 1
        End Sub

    End Class


    ''' <summary>
    ''' Generates the coefficients of the test tone from the output and the link as they are now, so a change of
    ''' their volume is heard while the tone plays.
    ''' </summary>
    Private Class TestSoundCoefficientGenerator
        Implements ICoefficientGenerator

        Private ReadOnly mInfo As TestSoundPlaybackInfo


        Private ReadOnly mLink As LinkResult(Of AudioChannelLink, AudioPhysicalChannel)


        Public Sub New(info As TestSoundPlaybackInfo, link As AudioChannelLink, physical As AudioPhysicalChannel)
            mInfo = info
            mLink = New LinkResult(Of AudioChannelLink, AudioPhysicalChannel) With {.Link = link, .Physical = physical}
        End Sub


        Public Function Generate(phChNr As Integer) As ChannelModifierCollection Implements ICoefficientGenerator.Generate
            ' 1 source to 1 destination
            Dim panList As New List(Of SourcePanningInfo(Of Single)) From {CreatePanningInfo(1, mLink, 0F)}

            Return New PanningCoefficientGenerator(mInfo, mInfo, panList).Generate(phChNr)
        End Function

    End Class


    ''' <summary>
    ''' The playback information of a test tone through the link.
    ''' </summary>
    Private Function CreateTestSoundInfo(link As AudioChannelLink) As TestSoundPlaybackInfo
        Dim info As New TestSoundPlaybackInfo()
        info.CoefficientGenerator = New TestSoundCoefficientGenerator(info, link, Me)

        Return info
    End Function


    ''' <summary>
    ''' Open the device host in the background and add the tone to its mix, unless the tone was stopped meanwhile.
    ''' </summary>
    ''' <remarks>UI thread; the host is acquired on a pool thread. A device failure is shown in the message list.</remarks>
    Private Sub PlayHostedTestSound(hosts As IOutputDeviceHosts, link As AudioChannelLink)
        Dim number As Integer

        SyncLock mTestToneLock
            mTestToneNumber += 1
            number = mTestToneNumber
        End SyncLock

        Task.Run(
            Sub()
                Dim host As OutputDeviceHost

                Try
                    host = hosts.Acquire(Me)

                Catch ex As Exception
                    InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                        "Physical channel '{0}' cannot play the test tone: {1}", Description, ex.Message)
                    EndFailedTestTone(number)
                    Return
                End Try

                Dim input As New DeviceInput(host.WaveFormat, "Test tone")

                ' Generated at the device's rate: no resampler
                input.AddSource(New SignalGenerator(host.WaveFormat.SampleRate, 1), CreateTestSoundInfo(link), Me, link)
                AddHandler input.Ended,
                    Sub(sender, errorMessage)
                        sender.DetachProviders()

                        ' The device failed while the tone played
                        If errorMessage IsNot Nothing Then
                            EndFailedTestTone(number)
                        End If
                    End Sub

                SyncLock mTestToneLock
                    If number <> mTestToneNumber Then
                        input.DetachProviders()
                        hosts.Release(host)
                        Return
                    End If

                    Try
                        host.Attach(input)
                        input.Play()
                        mTestInput = input

                    Catch ex As Exception
                        input.DetachProviders()
                        hosts.Release(host)
                        InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogAudioError(
                            "Physical channel '{0}' cannot play the test tone: {1}", Description, ex.Message)
                        EndFailedTestTone(number)
                    End Try
                End SyncLock
            End Sub)
    End Sub


    ''' <summary>
    ''' The tone of the given number failed: the output shows no tone any more, unless another one was asked for since.
    ''' </summary>
    ''' <remarks>Any thread; the stop runs on the UI thread when there is one.</remarks>
    Private Sub EndFailedTestTone(number As Integer)
        Dim stopIfCurrent As Action =
            Sub()
                Dim isCurrent As Boolean

                SyncLock mTestToneLock
                    isCurrent = number = mTestToneNumber
                End SyncLock

                If isCurrent Then
                    StopTestSound()
                End If
            End Sub

        Dim dispatcher = System.Windows.Application.Current?.Dispatcher

        If dispatcher Is Nothing Then
            stopIfCurrent()
        Else
            dispatcher.BeginInvoke(stopIfCurrent)
        End If
    End Sub

#End Region

End Class
