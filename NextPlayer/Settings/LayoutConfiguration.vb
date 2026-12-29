Imports Common
Imports AudioChannelLibrary
Imports System.Xml.Serialization
Imports System.IO


Public Class LayoutConfiguration

#Region " Fields "

	Private Shared Serializer As New XmlSerializer(GetType(LayoutConfiguration))

#End Region


#Region " Properties "

	Public Property Room As Room3D


	Public Property Channels As ChannelCollection(Of AudioPhysicalChannel)

#End Region


#Region " API "

	''' <summary>
	''' Write the data into the given file, replacing its content.
	''' </summary>
	Public Sub Export(fileName As String)
		Using f = File.Create(fileName)
			Serializer.Serialize(f, Me)
		End Using
	End Sub


	''' <summary>
	''' Read a layout written by <see cref="Export"/>.
	''' </summary>
	''' <remarks>Throws when the file cannot be read or holds no layout.</remarks>
	Public Shared Function Import(fileName As String) As LayoutConfiguration
		Dim layout As LayoutConfiguration

		Using f = File.OpenRead(fileName)
			layout = CType(Serializer.Deserialize(f), LayoutConfiguration)
		End Using

		If layout?.Room Is Nothing OrElse layout.Channels Is Nothing Then
			Throw New InvalidDataException("The file holds no room and outputs.")
		End If

		Return layout
	End Function


	''' <summary>
	''' Replace the outputs of the environment and its room with the ones of this layout.
	''' </summary>
	''' <remarks>
	''' Runs on the UI thread. The links to outputs whose numbers are in the layout stay, the others are deleted with their
	''' outputs; the test tones stop. The room keeps its object (the editors show it), its values are replaced.
	''' </remarks>
	Public Sub ApplyTo(storage As AudioEnvironmentStorage, environmentRoom As Room3D)
		AudioPhysicalChannel.StopAllTestSounds()
		storage.Physical.CopyFrom(Channels)
		environmentRoom.CopyFrom(Room)
		storage.CheckDevices()
	End Sub

#End Region

End Class
