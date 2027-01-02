Imports System.IO
Imports System.Threading
Imports AudioChannelLibrary
Imports NAudio.Wave


Public Class TestInputStreamProvider
	Implements IInputStreamProvider

#Region " Fields "

	Private ReadOnly mChannels As Integer


	Private ReadOnly mSampleDef As String


	Private mCreatedCount As Integer


	Private mFileStreamCount As Integer

#End Region


#Region " Init and clean-up "

	''' <summary>
	''' Throw an expcetion when a stream is requested.
	''' </summary>
	Public Sub New()
		' Do nothing
	End Sub


	''' <summary>
	''' Return a new stream with the given characteristics.
	''' </summary>
	Public Sub New(channels As Integer, sampleDef As String)
		mChannels = channels
		mSampleDef = sampleDef
	End Sub

#End Region


#Region " Properties "

	''' <summary>
	''' The rate <see cref="ReadFormat"/> tells (the streams themselves are always 44.1 kHz).
	''' </summary>
	Public Property SampleRate As Integer = 44100


	''' <summary>
	''' How long <see cref="ReadFormat"/> takes (ms).
	''' </summary>
	Public Property ReadFormatDelayMilliseconds As Integer


	''' <summary>
	''' The number of streams created so far.
	''' </summary>
	Public ReadOnly Property CreatedCount As Integer
		Get
			Return Volatile.Read(mCreatedCount)
		End Get
	End Property


	''' <summary>
	''' The number of file streams created so far (<see cref="CreateFileStream"/>).
	''' </summary>
	Public ReadOnly Property FileStreamCount As Integer
		Get
			Return Volatile.Read(mFileStreamCount)
		End Get
	End Property


	''' <summary>
	''' Run in <see cref="CreateFileStream"/> before the stream is made (on the caller's thread): a measurement that
	''' takes long.
	''' </summary>
	Public Property FileStreamHook As Action

#End Region


#Region " API "

	''' <returns>Nothing when the provider throws for streams</returns>
	Public Function ReadFormat(fileName As String) As AudioFileFormat Implements IInputStreamProvider.ReadFormat
		If ReadFormatDelayMilliseconds > 0 Then
			Thread.Sleep(ReadFormatDelayMilliseconds)
		End If

		If mChannels = 0 Then Return Nothing

		Return New AudioFileFormat(SampleRate, mChannels)
	End Function


	Public Function CreateStream(fileName As String) As WaveStream Implements IInputStreamProvider.CreateStream
		If mChannels = 0 Then
			Throw New FileNotFoundException()
		End If

		Interlocked.Increment(mCreatedCount)
		Return New TestInputStream(mChannels, mSampleDef)
	End Function


	''' <summary>
	''' A stream like <see cref="CreateStream"/>; counted in <see cref="FileStreamCount"/>, not in <see cref="CreatedCount"/>.
	''' </summary>
	Public Function CreateFileStream(fileName As String) As WaveStream Implements IInputStreamProvider.CreateFileStream
		If mChannels = 0 Then
			Throw New FileNotFoundException()
		End If

		Interlocked.Increment(mFileStreamCount)
		FileStreamHook?.Invoke()

		Return New TestInputStream(mChannels, mSampleDef)
	End Function

#End Region

End Class
