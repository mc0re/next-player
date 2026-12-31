Imports AudioChannelLibrary
Imports Common
Imports NAudio.Wave


''' <summary>
''' One link of a sound read on its own, as a device with the output's channels would read it: a
''' <see cref="DeviceInput"/> with one link, its sum clamped, measured into the output's meter and recorded by a
''' registered <see cref="ITestDataWriter"/> (what the provider of one link did before the device mixer).
''' </summary>
''' <remarks>
''' Plays from the start: <see cref="Pause"/> and <see cref="[Resume]"/> are the input's requests. A read returns the
''' frames the input produced; fewer than asked at the end, then none.
''' </remarks>
Public Class TestLinkProvider
    Implements ISampleProvider

#Region " Fields "

    Private ReadOnly mInput As DeviceInput


    Private ReadOnly mWriter As LinkWriter


    Private mPhysical As AudioPhysicalChannel


    Private ReadOnly mTestWriter As ITestDataWriter


    Private mMix As Single() = {}

#End Region


#Region " Properties "

    ''' <summary>
    ''' The source's rate, the output device's channels.
    ''' </summary>
    Public ReadOnly Property WaveFormat As WaveFormat Implements ISampleProvider.WaveFormat


    ''' <summary>
    ''' Whether nothing is left to hear (<see cref="DeviceInput.IsFadedOut"/>).
    ''' </summary>
    Public ReadOnly Property IsFadedOut As Boolean
        Get
            Return mInput.IsFadedOut
        End Get
    End Property


    Public Property PlaybackInfo As AudioPlaybackInfo
        Get
            Return mWriter.PlaybackInfo
        End Get
        Set(value As AudioPlaybackInfo)
            mWriter.PlaybackInfo = value
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New(source As ISampleProvider, info As AudioPlaybackInfo, physical As AudioPhysicalChannel, link As AudioChannelLink,
                   Optional heldReads As Integer = DeviceMixer.DefaultHeldReads)
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(source.WaveFormat.SampleRate, physical.AudioInterface.Channels)
        mPhysical = physical
        mInput = New DeviceInput(WaveFormat, "Test", source)
        mWriter = mInput.AddLink(info, physical, link)
        mInput.Prepare(4410, heldReads)
        mInput.Play()
        mTestWriter = InterfaceMapper.GetImplementation(Of ITestDataWriter)(True)
    End Sub


    ''' <summary>
    ''' Stop listening to the link, the output and the playback information.
    ''' </summary>
    Public Sub Detach()
        mWriter.Detach()
        mPhysical = Nothing
    End Sub

#End Region


#Region " ISampleProvider implementation "

    Public Function Read(buffer As Single(), offset As Integer, count As Integer) As Integer Implements ISampleProvider.Read
        Dim channels = WaveFormat.Channels
        Dim frames = count \ channels

        If mMix.Length < frames * channels Then
            mMix = New Single(frames * channels - 1) {}
        End If

        Array.Clear(mMix, 0, mMix.Length)

        Dim producedFrames As Integer
        mInput.Read(mMix, frames, channels, producedFrames)

        Dim samples = producedFrames * channels

        ' Sample by sample: the buffer may be a byte array seen as floats
        For idx = 0 To count - 1
            buffer(offset + idx) = If(idx < samples, SoundPositionUtility.TrimSample(mMix(idx)), 0)
        Next

        Dim physical = mPhysical
        If physical Is Nothing Then Return samples

        MeasureLevel(buffer, offset, producedFrames, physical)
        mTestWriter?.Write(physical, buffer, offset, count, samples)

        Return samples
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' Fade to silence and hold the source there.
    ''' </summary>
    Public Sub Pause()
        mInput.Pause()
    End Sub


    ''' <summary>
    ''' Go on where <see cref="Pause"/> held the source.
    ''' </summary>
    Public Sub [Resume]()
        mInput.Play()
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Add the level of the output's channel in the frames produced to the output's meter.
    ''' </summary>
    Private Sub MeasureLevel(buffer As Single(), offset As Integer, frames As Integer, physical As AudioPhysicalChannel)
        If frames <= 0 Then Return

        Dim channels = WaveFormat.Channels
        Dim column = physical.DeviceChannel - 1
        Dim peak = 0F
        Dim sumOfSquares = 0.0

        If column >= 0 AndAlso column < channels Then
            For frameIdx = 0 To frames - 1
                Dim sample = buffer(offset + frameIdx * channels + column)
                peak = Math.Max(peak, Math.Abs(sample))
                sumOfSquares += CDbl(sample) * sample
            Next
        End If

        physical.LevelMeter.Add(peak, sumOfSquares, frames)
    End Sub

#End Region

End Class
