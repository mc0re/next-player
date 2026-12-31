Imports AudioChannelLibrary


''' <summary>
''' Information about a single connection channel -> output device.
''' </summary>
Friend Class AudioPlayerInfo

#Region " Public properties "

	''' <summary>
	''' The writer of the link in the input of its device.
	''' </summary>
	Public Property Writer As LinkWriter

	Public Property Channel As AudioPhysicalChannel

	Public Property Link As AudioChannelLink

	''' <summary>
	''' The input of the file on the device host the output plays through; it holds the device's reader of the file.
	''' </summary>
	Public Property Input As DeviceInput

	Public Property HasStopped As Boolean

#End Region


#Region " ToString "

	Public Overrides Function ToString() As String
		Return $"{Channel.Description}"
	End Function

#End Region

End Class
