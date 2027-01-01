Imports AudioChannelLibrary


''' <summary>
''' The rules of "Maximum number of inputs" in the link editor: a lower number removes the mapping rows above it, so
''' rows the user has changed are removed only after a question.
''' </summary>
Public NotInheritable Class MappingRowsRules

#Region " API "

    ''' <summary>
    ''' Set the link's maximum number of inputs; a lower number that removes a changed mapping row is set only when
    ''' <paramref name="ask"/> answers True.
    ''' </summary>
    ''' <param name="ask">Shows the question and returns True for "Remove".</param>
    ''' <returns>Whether the number was set.</returns>
    Public Shared Function SetMaxInputs(link As AudioChannelLink, maxInputs As Integer,
                                        ask As Func(Of String, Boolean)) As Boolean
        Dim removed = link.MappingCollection.Where(Function(m) m.NofChannels > maxInputs).ToList()
        If removed.Any(Function(m) Not IsDefaultRow(link, m)) AndAlso Not ask(GetQuestion(removed)) Then Return False

        link.MaxInputs = maxInputs
        Return True
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Whether the row is the one the link creates again when the number is raised: every channel ticked, the balance of
    ''' the mono row.
    ''' </summary>
    Private Shared Function IsDefaultRow(link As AudioChannelLink, row As AudioChannelLinkMapping) As Boolean
        Dim mono = link.MappingCollection.FirstOrDefault(Function(m) m.NofChannels = 1)
        Dim panning = If(mono?.Panning, link.DefaultPanning)

        Return row.MappingList.All(Function(item) item.IsSet) AndAlso row.Panning = panning
    End Function


    ''' <summary>
    ''' The question, with the channel counts of the rows to remove.
    ''' </summary>
    Private Shared Function GetQuestion(removed As IList(Of AudioChannelLinkMapping)) As String
        Dim counts = removed.Select(Function(m) m.NofChannels).OrderBy(Function(n) n).ToList()

        Select Case counts.Count
            Case 1
                Return $"Remove the mapping row for {counts(0)} channels?"
            Case 2
                Return $"Remove the mapping rows for {counts(0)} and {counts(1)} channels?"
            Case Else
                Return $"Remove the mapping rows for {counts.First()} to {counts.Last()} channels?"
        End Select
    End Function

#End Region

End Class
