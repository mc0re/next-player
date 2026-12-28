Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave
Imports Serilog


''' <summary>
''' Holds a silent stream on each shared output device of the audio environment, so a device that sleeps when nothing
''' plays (a Bluetooth or USB link) is awake when a sound starts.
''' </summary>
''' <remarks>
''' Not thread-safe: one caller at a time (<see cref="OutputWarmUp"/> calls it under its run lock, on a pool thread).
''' Only outputs Windows mixes with other programs are held (<see cref="AudioOutputInterfaceBase.IsShared"/>). A device
''' that fails to open or whose stream stops is logged and left alone until the devices change or the setting is
''' switched on again.
''' </remarks>
Public NotInheritable Class OutputKeepAwake

#Region " Constants "

    ''' <summary>
    ''' The sample rate of the silent streams.
    ''' </summary>
    Private Const SampleRate As Integer = 44100

#End Region


#Region " Fields "

    Private ReadOnly mLogger As ILogger


    ''' <summary>
    ''' Called when a held stream stopped by itself; on the device's thread.
    ''' </summary>
    Private ReadOnly mStreamStopped As Action


    ''' <summary>
    ''' The held streams by device (<see cref="OutputWarmUp.GetDeviceKey"/>).
    ''' </summary>
    Private ReadOnly mStreams As New Dictionary(Of Object, HeldStream)()


    ''' <summary>
    ''' The devices that failed to open or whose stream stopped: not tried again until the devices change.
    ''' </summary>
    Private ReadOnly mFailedDevices As New HashSet(Of Object)()


    ''' <summary>
    ''' Whether the setting was on in the last update.
    ''' </summary>
    Private mIsEnabled As Boolean


    ''' <summary>
    ''' Whether the outputs left out because they are not shared were logged since the setting was switched on.
    ''' </summary>
    Private mIsUnsharedLogged As Boolean

#End Region


#Region " Properties "

    ''' <summary>
    ''' The devices a silent stream is held on.
    ''' </summary>
    Public ReadOnly Property Devices As IEnumerable(Of Object)
        Get
            Return mStreams.Keys.ToList()
        End Get
    End Property


    ''' <summary>
    ''' The devices that failed to open or whose stream stopped.
    ''' </summary>
    Public ReadOnly Property FailedDevices As IEnumerable(Of Object)
        Get
            Return mFailedDevices.ToList()
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <param name="streamStopped">Called on the device's thread when a held stream stopped by itself; the next
    ''' <see cref="Update"/> closes it.</param>
    Public Sub New(logger As ILogger, Optional streamStopped As Action = Nothing)
        mLogger = logger
        mStreamStopped = streamStopped
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Hold a silent stream on each shared device the enabled physical channels use, and close the others.
    ''' </summary>
    ''' <param name="storage">The current audio environment; Nothing: close all.</param>
    ''' <param name="isEnabled">The setting; False: close all.</param>
    ''' <param name="isRenewed">The devices changed: open every stream again (the new one before the old one is closed)
    ''' and try the failed devices again.</param>
    ''' <remarks>Waits for each open and close.</remarks>
    Public Sub Update(storage As IAudioEnvironmentStorage, isEnabled As Boolean, Optional isRenewed As Boolean = False)
        ' Read the channels first: a change on the UI thread may throw here, before anything is changed
        Dim channels = If(isEnabled AndAlso storage IsNot Nothing,
                          storage.Physical.Where(Function(ph) ph.IsEnabled AndAlso ph.AudioInterface IsNot Nothing).ToList(),
                          New List(Of AudioPhysicalChannel)())

        If isEnabled <> mIsEnabled Then
            mIsEnabled = isEnabled
            mLogger?.Information("Keep outputs awake: {State:l}", If(isEnabled, "on", "off"))

            If isEnabled Then
                mFailedDevices.Clear()
                mIsUnsharedLogged = False
            End If
        End If

        If isRenewed Then
            mFailedDevices.Clear()
        End If

        DropStoppedStreams()

        Dim wanted = GetWantedDevices(channels)
        Dim toClose = mStreams.Where(Function(s) isRenewed OrElse Not wanted.ContainsKey(s.Key)).ToList()

        For Each stream In toClose
            mStreams.Remove(stream.Key)
        Next

        Dim opened = 0

        For Each device In wanted
            If mStreams.ContainsKey(device.Key) OrElse mFailedDevices.Contains(device.Key) Then Continue For
            If Open(device.Key, device.Value) Then opened += 1
        Next

        For Each stream In toClose
            stream.Value.Close(mLogger)
        Next

        If opened > 0 Then
            mLogger?.Information("Keep outputs awake: a silent stream opened on {Count} output device(s)", opened)
        End If
    End Sub


    ''' <summary>
    ''' Close every held stream.
    ''' </summary>
    ''' <remarks>Waits for each close; the streams play silence, so nothing clicks.</remarks>
    Public Sub Close()
        Dim streams = mStreams.Values.ToList()
        mStreams.Clear()

        For Each stream In streams
            stream.Close(mLogger)
        Next
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' The shared devices of the given channels, each with the first channel that uses it; the others are logged once.
    ''' </summary>
    Private Function GetWantedDevices(channels As IList(Of AudioPhysicalChannel)) As Dictionary(Of Object, AudioPhysicalChannel)
        Dim unshared = channels.Where(Function(ph) Not ph.AudioInterface.IsShared).ToList()

        If unshared.Count > 0 AndAlso Not mIsUnsharedLogged Then
            mIsUnsharedLogged = True
            mLogger?.Information(
                "Keep outputs awake: {PhysicalChannels} left out: an ASIO output is not shared with other programs, " &
                "a silent stream would only block it", String.Join(", ", unshared.Select(Function(ph) ph.Description)))
        End If

        Dim wanted As New Dictionary(Of Object, AudioPhysicalChannel)()

        For Each ph In channels.Where(Function(c) c.AudioInterface.IsShared)
            Dim key = OutputWarmUp.GetDeviceKey(ph.AudioInterface)

            If Not wanted.ContainsKey(key) Then
                wanted.Add(key, ph)
            End If
        Next

        Return wanted
    End Function


    ''' <summary>
    ''' Open and start a silent stream on the device of the given channel.
    ''' </summary>
    ''' <returns>Whether it plays; a failure is logged and the device marked failed</returns>
    Private Function Open(key As Object, ph As AudioPhysicalChannel) As Boolean
        Dim player As IWavePlayer = Nothing

        Try
            player = ph.AudioInterface.CreatePlayer()

            If player Is Nothing Then
                mLogger?.Warning("Keep outputs awake: physical channel {PhysicalChannel} is not available", ph.Description)
                mFailedDevices.Add(key)
                Return False
            End If

            player.Init(New SilenceProvider(
                WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, Math.Max(1, ph.AudioInterface.Channels))))
            Dim stream As New HeldStream(player, ph.Description, mStreamStopped)
            mStreams.Add(key, stream)
            player = Nothing
            stream.Play()
            Return True

        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            mLogger?.Warning(ex, "Keep outputs awake: physical channel {PhysicalChannel} cannot be opened", ph.Description)
            mFailedDevices.Add(key)

            Dim stream As HeldStream = Nothing

            If mStreams.TryGetValue(key, stream) Then
                mStreams.Remove(key)
                stream.Close(Nothing)
            End If

            DisposeQuietly(player)
            Return False
        End Try
    End Function


    ''' <summary>
    ''' Close the streams that stopped by themselves (a device unplugged or failing) and mark their devices failed.
    ''' </summary>
    Private Sub DropStoppedStreams()
        For Each stream In mStreams.Where(Function(s) s.Value.HasStopped).ToList()
            mLogger?.Warning(stream.Value.StopError,
                             "Keep outputs awake: the stream on {PhysicalChannel} stopped; the device is left alone until the devices change",
                             stream.Value.Name)
            mStreams.Remove(stream.Key)
            mFailedDevices.Add(stream.Key)
            stream.Value.Close(mLogger)
        Next
    End Sub


    Private Shared Sub DisposeQuietly(player As IWavePlayer)
        Try
            player?.Dispose()
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            ' The device is gone anyway
        End Try
    End Sub

#End Region


#Region " HeldStream class "

    ''' <summary>
    ''' A silent stream on one device and whether it stopped by itself.
    ''' </summary>
    Private NotInheritable Class HeldStream

        ''' <summary>
        ''' 1 once the stream stopped by itself.
        ''' </summary>
        Private mHasStopped As Integer


        Private ReadOnly mStopped As Action


        Private ReadOnly mPlayer As IWavePlayer


        ''' <summary>
        ''' The physical channel the device was opened for, for the log.
        ''' </summary>
        Public ReadOnly Property Name As String


        ''' <summary>
        ''' Why the stream stopped by itself; Nothing when no error was given.
        ''' </summary>
        Public Property StopError As Exception


        Public ReadOnly Property HasStopped As Boolean
            Get
                Return Volatile.Read(mHasStopped) = 1
            End Get
        End Property


        Public Sub New(player As IWavePlayer, name As String, stopped As Action)
            mPlayer = player
            Me.Name = name
            mStopped = stopped
            AddHandler player.PlaybackStopped, AddressOf PlaybackStoppedHandler
        End Sub


        Public Sub Play()
            mPlayer.Play()
        End Sub


        ''' <summary>
        ''' Stop and release the device; a failure is logged.
        ''' </summary>
        Public Sub Close(logger As ILogger)
            RemoveHandler mPlayer.PlaybackStopped, AddressOf PlaybackStoppedHandler

            Try
                Try
                    mPlayer.Stop()
                Finally
                    mPlayer.Dispose()
                End Try

            Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
                logger?.Warning(ex, "Keep outputs awake: the stream on {PhysicalChannel} cannot be closed", Name)
            End Try
        End Sub


        ''' <remarks>Runs on the device's thread.</remarks>
        Private Sub PlaybackStoppedHandler(sender As Object, args As StoppedEventArgs)
            StopError = args.Exception
            Volatile.Write(mHasStopped, 1)
            mStopped?.Invoke()
        End Sub

    End Class

#End Region

End Class
