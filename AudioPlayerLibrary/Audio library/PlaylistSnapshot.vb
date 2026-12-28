''' <summary>
''' The playlist as the playback library sees it: the items in their order with the values of each, taken at once on
''' the thread that owns the items.
''' </summary>
''' <remarks>Never changed once taken; the worker may keep it as long as it likes.</remarks>
Public NotInheritable Class PlaylistSnapshot

#Region " Properties "

    ''' <summary>
    ''' The items in their order.
    ''' </summary>
    Public ReadOnly Property Items As IReadOnlyList(Of IPlayerAction)


    ''' <summary>
    ''' The values of every item, in the order of <see cref="Items"/>.
    ''' </summary>
    Public ReadOnly Property Values As IReadOnlyList(Of ActionValues)


    ''' <summary>
    ''' The global parallels (<see cref="PlaylistStructureLibrary.GetGlobalParallels"/>), in their order.
    ''' </summary>
    Public ReadOnly Property GlobalParallels As IReadOnlyList(Of IPlayerAction)

#End Region


#Region " Init and clean-up "

    Private Sub New(values As List(Of ActionValues))
        Me.Values = values
        Items = values.Select(Function(v) v.Action).ToList()
        GlobalParallels = PlaylistStructureLibrary.GetGlobalParallels(values)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Copy the given items and their values now.
    ''' </summary>
    ''' <remarks>
    ''' Call it on the thread that owns the items (the UI thread for a playlist), after the structure is arranged.
    ''' </remarks>
    Public Shared Function Take(items As IEnumerable(Of IPlayerAction)) As PlaylistSnapshot
        Return New PlaylistSnapshot(items.Select(AddressOf ActionValues.Take).ToList())
    End Function

#End Region

End Class
