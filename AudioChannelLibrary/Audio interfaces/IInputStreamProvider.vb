Imports NAudio.Wave


Public Interface IInputStreamProvider

	''' <summary>
	''' Create a new stream each time, as the read position is not to be reused.
	''' </summary>
	Function CreateStream(fileName As String) As WaveStream


	''' <summary>
	''' A reader of the file read into memory, not into the cache: for a measurement that reads it once.
	''' </summary>
	''' <returns>Nothing for a file of an unknown type</returns>
	''' <remarks>Any thread; the caller disposes the reader.</remarks>
	Function CreateFileStream(fileName As String) As WaveStream


	''' <summary>
	''' The sample rate and the channel count of an audio file, read from the file itself, not from the cache.
	''' </summary>
	''' <returns>Nothing when the file cannot be read as audio</returns>
	''' <remarks>Any thread; reads the file's header (of an mp3 file: all its frame headers).</remarks>
	Function ReadFormat(fileName As String) As AudioFileFormat

End Interface
