Imports AudioPlayerLibrary


''' <summary>
''' A list of actions whose enumeration fails on demand, as a list the UI thread changes while it is enumerated.
''' </summary>
Friend Class TestFailingList
    Implements IList(Of IPlayerAction)

#Region " Fields "

    Private ReadOnly mItems As New List(Of IPlayerAction)()

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether an enumeration throws "Collection was modified".
    ''' </summary>
    Public Property IsFailing As Boolean

#End Region


#Region " Init and clean-up "

    Public Sub New(items As IEnumerable(Of IPlayerAction))
        mItems.AddRange(items)
    End Sub

#End Region


#Region " IList implementation "

    Default Public Property Item(index As Integer) As IPlayerAction Implements IList(Of IPlayerAction).Item
        Get
            Return mItems(index)
        End Get
        Set(value As IPlayerAction)
            mItems(index) = value
        End Set
    End Property


    Public ReadOnly Property Count As Integer Implements ICollection(Of IPlayerAction).Count
        Get
            Return mItems.Count
        End Get
    End Property


    Public ReadOnly Property IsReadOnly As Boolean Implements ICollection(Of IPlayerAction).IsReadOnly
        Get
            Return False
        End Get
    End Property


    Public Sub Add(item As IPlayerAction) Implements ICollection(Of IPlayerAction).Add
        mItems.Add(item)
    End Sub


    Public Sub Clear() Implements ICollection(Of IPlayerAction).Clear
        mItems.Clear()
    End Sub


    Public Sub CopyTo(array() As IPlayerAction, arrayIndex As Integer) Implements ICollection(Of IPlayerAction).CopyTo
        If IsFailing Then Throw New InvalidOperationException("Collection was modified; enumeration operation may not execute.")

        mItems.CopyTo(array, arrayIndex)
    End Sub


    Public Sub Insert(index As Integer, item As IPlayerAction) Implements IList(Of IPlayerAction).Insert
        mItems.Insert(index, item)
    End Sub


    Public Sub RemoveAt(index As Integer) Implements IList(Of IPlayerAction).RemoveAt
        mItems.RemoveAt(index)
    End Sub


    Public Function Contains(item As IPlayerAction) As Boolean Implements ICollection(Of IPlayerAction).Contains
        Return mItems.Contains(item)
    End Function


    Public Function IndexOf(item As IPlayerAction) As Integer Implements IList(Of IPlayerAction).IndexOf
        Return mItems.IndexOf(item)
    End Function


    Public Function Remove(item As IPlayerAction) As Boolean Implements ICollection(Of IPlayerAction).Remove
        Return mItems.Remove(item)
    End Function


    Public Function GetEnumerator() As IEnumerator(Of IPlayerAction) Implements IEnumerable(Of IPlayerAction).GetEnumerator
        If IsFailing Then Throw New InvalidOperationException("Collection was modified; enumeration operation may not execute.")

        Return mItems.GetEnumerator()
    End Function


    Private Function GetObjectEnumerator() As IEnumerator Implements IEnumerable.GetEnumerator
        Return GetEnumerator()
    End Function

#End Region

End Class
