Imports System.IO
Imports System.Collections.Concurrent
Imports NAudio.Wave
Imports Common
Imports AudioChannelLibrary


''' <summary>
''' Keeps requested files in memory, so the access is faster
''' and does not involve hard disk operations.
''' </summary>
Public Class FileCache
	Implements IInputStreamProvider

#Region " Helper class DataCache "

    ''' <summary>
    ''' Actual storage and trivial API.
    ''' </summary>
    Private NotInheritable Class DataCache

        Private ReadOnly mDataCollection As New ConcurrentDictionary(Of String, Byte())


        Private mDataSize As Integer


        Private Function CreateEntry(filename As String) As Byte()
            Dim bytes = File.ReadAllBytes(filename)

            mDataSize = mDataCollection.Select(Function(m) m.Value.Length).Sum() + bytes.Length
            InterfaceMapper.GetImplementation(Of IMessageLog)().LogFileCacheInfo(mDataSize)

            Return bytes
        End Function


        Public Function GetStreamInternal(filename As String) As Stream
            Dim content = mDataCollection.GetOrAdd(filename, AddressOf CreateEntry)
            Return New MemoryStream(content, False)
        End Function


        Public Sub EraseEntry(filename As String)
            If String.IsNullOrWhiteSpace(filename) Then Return

            mDataCollection.TryRemove(filename, Nothing)

            mDataSize = mDataCollection.Select(Function(m) m.Value.Length).Sum()
            InterfaceMapper.GetImplementation(Of IMessageLog)().LogFileCacheInfo(mDataSize)
        End Sub


        Public Sub Clear()
            mDataCollection.Clear()

            mDataSize = 0
            InterfaceMapper.GetImplementation(Of IMessageLog)().LogFileCacheInfo(mDataSize)
        End Sub

    End Class

#End Region


#Region " Fields "

    Private ReadOnly mDataCache As New DataCache()

#End Region


#Region " Singleton "

    ''' <summary>
    ''' The one and only instance.
    ''' </summary>
    Public Shared ReadOnly Property Instance As FileCache = New FileCache()


    Private Sub New()
        ' Do nothing
    End Sub

#End Region


#Region " Utility methods "

    Private Function CreateReaderStream(fileName As String) As WaveStream
        Dim strm = mDataCache.GetStreamInternal(fileName)

		Try
			Dim res = CreateReader(strm, fileName)

			If res Is Nothing Then
				EraseEntry(fileName)
				Throw New ArgumentException($"Unknown file extension for '{fileName}'")
			End If

			Return res

		Catch
			strm.Dispose()
			Throw
		End Try
	End Function


    ''' <summary>
    ''' A reader of the stream by the file's extension, converted to PCM where NAudio cannot read it as samples;
    ''' Nothing for an unknown extension.
    ''' </summary>
    ''' <remarks>On a failure the readers made are disposed, the stream is not.</remarks>
    Private Shared Function CreateReader(strm As Stream, fileName As String) As WaveStream
        Dim res As WaveStream = Nothing

		Try
			Select Case Path.GetExtension(fileName).ToLowerInvariant()
				Case ".wav"
					res = New WaveFileReader(strm)
					If res.WaveFormat.Encoding <> WaveFormatEncoding.Pcm AndAlso res.WaveFormat.Encoding <> WaveFormatEncoding.IeeeFloat Then
						res = WaveFormatConversionStream.CreatePcmStream(res)
						res = New BlockAlignReductionStream(res)
					End If

				Case ".mp3"
					res = New Mp3FileReader(strm)

				Case ".aiff"
					res = New AiffFileReader(strm)
			End Select

			Return res

		Catch
			' Release what was opened before the failure; the reader disposes the readers it wraps
			res?.Dispose()
			Throw
		End Try
	End Function


    ''' <summary>
    ''' A reader of the file itself (not the cache) by its extension; Nothing for an unknown extension.
    ''' </summary>
    Private Shared Function CreateFileReader(fileName As String) As WaveStream
        Select Case Path.GetExtension(fileName).ToLowerInvariant()
            Case ".wav"
                Return New WaveFileReader(fileName)

            Case ".mp3"
                Return New Mp3FileReader(fileName)

            Case ".aiff"
                Return New AiffFileReader(fileName)

            Case Else
                Return Nothing
        End Select
    End Function

#End Region


#Region " Public API "

	''' <remarks>Any thread. The file is not added to the cache.</remarks>
	Public Function ReadFormat(fileName As String) As AudioFileFormat Implements IInputStreamProvider.ReadFormat
		Try
			Using reader = CreateFileReader(fileName)
				If reader Is Nothing Then Return Nothing

				Return New AudioFileFormat(reader.WaveFormat.SampleRate, reader.WaveFormat.Channels)
			End Using

		Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
			Return Nothing
		End Try
	End Function


	Public Function CreateStream(fileName As String) As WaveStream Implements IInputStreamProvider.CreateStream
		Return CreateReaderStream(fileName)
	End Function


	''' <remarks>Any thread. The file's bytes are read into memory at once (decoding from memory is faster).</remarks>
	Public Function CreateFileStream(fileName As String) As WaveStream Implements IInputStreamProvider.CreateFileStream
		Dim strm As New MemoryStream(File.ReadAllBytes(fileName), False)

		Try
			Dim res = CreateReader(strm, fileName)

			If res Is Nothing Then
				strm.Dispose()
			End If

			Return res

		Catch
			strm.Dispose()
			Throw
		End Try
	End Function


	Public Sub EraseEntry(filename As String)
		mDataCache.EraseEntry(filename)
	End Sub


	Public Sub Clear()
		mDataCache.Clear()
	End Sub

#End Region

End Class
