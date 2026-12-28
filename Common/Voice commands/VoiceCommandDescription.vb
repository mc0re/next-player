''' <summary>
''' This class is used for defining, how commands are shown in UI.
''' </summary>
Public Class VoiceCommandDescription

    ''' <summary>
    ''' The internal command name.
    ''' </summary>
    Public Property CommandName As String


    ''' <summary>
    ''' Command parameter type.
    ''' </summary>
    Public Property ParameterType As CommandParameterTypes


    ''' <summary>
    ''' The user-friendly description.
    ''' </summary>
    Public Property Description As String


    ''' <summary>
    ''' Default text for speech recognition.
    ''' </summary>
    <IgnoreForReport()>
    Public Property DefaultText As String


    ''' <summary>
    ''' Which flags are applied for the command.
    ''' </summary>
    <IgnoreForReport()>
    Public Property Flags As CommandFlags


#Region " API "

    ''' <summary>
    ''' How many numbered phrases the command has: one per parallel, per action of the playlist or per numbered row of
    ''' the recent playlists; none for a command without an index.
    ''' </summary>
    ''' <param name="maxRecent">The numbered rows of the recent playlists while that list is shown, otherwise 0</param>
    ''' <remarks>While the recent playlists are shown the numbers belong to them: the parallels get none.</remarks>
    Public Function GetIndexCount(maxPars As Integer, maxItems As Integer, maxRecent As Integer) As Integer
        Select Case ParameterType
            Case CommandParameterTypes.ParallelIndex
                Return If(maxRecent > 0, 0, maxPars)

            Case CommandParameterTypes.ItemIndex
                Return maxItems

            Case CommandParameterTypes.RecentIndex
                Return maxRecent

            Case Else
                Return 0
        End Select
    End Function

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return String.Format("{0} [{1}]", CommandName, DefaultText)
    End Function

#End Region

End Class
