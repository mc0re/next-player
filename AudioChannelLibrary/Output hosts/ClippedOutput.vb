''' <summary>
''' An output whose mix clipped during the show, with what was playing on it when that was found.
''' </summary>
''' <remarks>Immutable.</remarks>
Public NotInheritable Class ClippedOutput

#Region " Constants "

    ''' <summary>
    ''' The most item names <see cref="ItemText"/> lists before "...".
    ''' </summary>
    Public Const MaxNamesShown As Integer = 3

#End Region


#Region " Properties "

    ''' <summary>
    ''' The output (its number is <c>Channel</c>, its name <c>Description</c>).
    ''' </summary>
    Public ReadOnly Property Output As AudioPhysicalChannel


    ''' <summary>
    ''' The names of what played on it when the clipping was found (playlist items, "Test tone", "Voice feedback");
    ''' empty when not known.
    ''' </summary>
    Public ReadOnly Property ItemNames As IReadOnlyList(Of String)


    ''' <summary>
    ''' <see cref="ItemNames"/> for a message: quoted, comma-separated, at most <see cref="MaxNamesShown"/>, then "...";
    ''' empty when none are known.
    ''' </summary>
    Public ReadOnly Property ItemText As String

#End Region


#Region " Init and clean-up "

    Public Sub New(output As AudioPhysicalChannel, itemNames As IEnumerable(Of String))
        Me.Output = output
        Me.ItemNames = If(itemNames, Enumerable.Empty(Of String)()).ToList().AsReadOnly()
        ItemText = FormatNames(Me.ItemNames)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The names quoted and comma-separated, at most <see cref="MaxNamesShown"/>, then "..."; empty for none.
    ''' </summary>
    Public Shared Function FormatNames(names As IReadOnlyList(Of String)) As String
        Dim shown = names.Take(MaxNamesShown).Select(Function(n) $"'{n}'")
        Dim text = String.Join(", ", shown)

        Return If(names.Count > MaxNamesShown, text & ", ...", text)
    End Function

#End Region


#Region " ToString "

    Public Overrides Function ToString() As String
        Return If(ItemText.Length = 0, Output?.Description, $"{Output?.Description}: {ItemText}")
    End Function

#End Region

End Class
