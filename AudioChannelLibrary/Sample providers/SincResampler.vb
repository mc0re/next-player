Imports NAudio.Dsp
Imports NAudio.Wave


''' <summary>
''' Converts a source to another sample rate with a windowed sinc filter (NAudio's WDL resampler in sinc mode): flat
''' to 18 kHz within 0.1 dB, unlike NAudio's default resampling provider, which loses the highs.
''' </summary>
''' <remarks>
''' Read on one thread at a time (the audio thread); allocates nothing after the first reads. The output lags the
''' source by half the filter (<see cref="Taps"/> / 2 source frames); the last half filter of the source is not
''' played.
''' </remarks>
Public NotInheritable Class SincResampler
    Implements ISampleProvider

#Region " Constants "

    ''' <summary>
    ''' The length of the sinc filter of <see cref="ResamplingQualities.High"/> in source frames: flat to 20 kHz, about
    ''' 4 % of a core per stereo file.
    ''' </summary>
    Public Const HighQualityTaps As Integer = 64


    ''' <summary>
    ''' The length of the sinc filter of <see cref="ResamplingQualities.Fast"/>: about 2 % of a core per stereo file,
    ''' -2.5 dB at 20 kHz.
    ''' </summary>
    Public Const FastTaps As Integer = 16


    ''' <summary>
    ''' The number of interpolated steps between two filter taps.
    ''' </summary>
    Private Const SincInterpolationSteps As Integer = 32

#End Region


#Region " Fields "

    Private ReadOnly mSource As ISampleProvider


    Private ReadOnly mResampler As New WdlResampler()


    Private ReadOnly mChannels As Integer


    ''' <summary>
    ''' Whether the source has no more samples.
    ''' </summary>
    Private mIsSourceEnded As Boolean

#End Region


#Region " Properties "

    Public ReadOnly Property WaveFormat As WaveFormat Implements ISampleProvider.WaveFormat


    ''' <summary>
    ''' The length of the sinc filter in source frames.
    ''' </summary>
    Public ReadOnly Property Taps As Integer

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Convert <paramref name="source"/> (IEEE float) to <paramref name="sampleRate"/>.
    ''' </summary>
    Public Sub New(
        source As ISampleProvider, sampleRate As Integer, Optional quality As ResamplingQualities = ResamplingQualities.High
    )
        If source Is Nothing Then Throw New ArgumentNullException(NameOf(source))

        mSource = source
        mChannels = source.WaveFormat.Channels
        WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, mChannels)
        Taps = If(quality = ResamplingQualities.Fast, FastTaps, HighQualityTaps)

        mResampler.SetMode(True, 0, True, Taps, SincInterpolationSteps)
        mResampler.SetFeedMode(False)
        mResampler.SetRates(source.WaveFormat.SampleRate, sampleRate)
    End Sub

#End Region


#Region " ISampleProvider implementation "

    ''' <summary>
    ''' Fill the buffer with converted samples; less only when the source has ended.
    ''' </summary>
    Public Function Read(buffer As Single(), offset As Integer, count As Integer) As Integer Implements ISampleProvider.Read
        Dim written = 0

        Do While written + mChannels <= count
            Dim framesWanted = (count - written) \ mChannels
            Dim inBuffer As Single() = Nothing
            Dim inOffset As Integer
            Dim framesNeeded = mResampler.ResamplePrepare(framesWanted, mChannels, inBuffer, inOffset)
            Dim framesIn = ReadSource(inBuffer, inOffset, framesNeeded)
            Dim framesOut = mResampler.ResampleOut(buffer, offset + written, framesIn, framesWanted, mChannels)

            written += framesOut * mChannels

            If framesOut = 0 Then Exit Do
        Loop

        Return written
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' Forget the source samples held in the filter: the source was moved (a seek).
    ''' </summary>
    ''' <remarks>Call it on the thread that reads, before the next read.</remarks>
    Public Sub Reset()
        mResampler.Reset()
        mIsSourceEnded = False
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Read up to <paramref name="frames"/> frames of the source; fewer only at its end.
    ''' </summary>
    Private Function ReadSource(inBuffer As Single(), inOffset As Integer, frames As Integer) As Integer
        Dim samplesWanted = frames * mChannels
        Dim samplesRead = 0

        Do While Not mIsSourceEnded AndAlso samplesRead < samplesWanted
            Dim count = mSource.Read(inBuffer, inOffset + samplesRead, samplesWanted - samplesRead)

            If count <= 0 Then
                mIsSourceEnded = True
            Else
                samplesRead += count
            End If
        Loop

        Return samplesRead \ mChannels
    End Function

#End Region

End Class
