Imports System.ComponentModel
Imports Common


''' <summary>
''' Where added actions land in the playlist: the default place, and the insert index of each place for the selected
''' action and the length of the list.
''' </summary>
''' <remarks>
''' UI thread: the window passes the selection and the length in <see cref="Update"/> and adds through
''' <see cref="Insert"/>.
''' </remarks>
Public Class AddPlacement
    Implements INotifyPropertyChanged

#Region " INotifyPropertyChanged implementation "

    Public Event PropertyChanged(sender As Object, e As PropertyChangedEventArgs) Implements INotifyPropertyChanged.PropertyChanged


    Private Sub RaisePropertyChanged(propName As String)
        RaiseEvent PropertyChanged(Me, New PropertyChangedEventArgs(propName))
    End Sub


    Private Sub RaisePropertyChanged(Of T)(prop As Expressions.Expression(Of Func(Of T)))
        RaisePropertyChanged(PropertyChangedHelper.GetPropertyName(prop))
    End Sub

#End Region


#Region " DefaultPlace notifying property "

    Private mDefaultPlace As AddPlaces = AddPlaces.After


    ''' <summary>
    ''' The place of an add that names none (a flyout row, a key, a voice phrase).
    ''' </summary>
    Public Property DefaultPlace As AddPlaces
        Get
            Return mDefaultPlace
        End Get
        Set(value As AddPlaces)
            If value = mDefaultPlace Then Return

            mDefaultPlace = value
            RaisePropertyChanged(Function() DefaultPlace)
            RaisePropertyChanged(Function() DefaultIndex)
        End Set
    End Property

#End Region


#Region " SelectedIndex read-only notifying property "

    Private mSelectedIndex As Integer = -1


    ''' <summary>
    ''' The index of the selected action, -1 when nothing is selected.
    ''' </summary>
    Public ReadOnly Property SelectedIndex As Integer
        Get
            Return mSelectedIndex
        End Get
    End Property

#End Region


#Region " Count read-only notifying property "

    Private mCount As Integer


    ''' <summary>
    ''' The number of actions in the playlist.
    ''' </summary>
    Public ReadOnly Property Count As Integer
        Get
            Return mCount
        End Get
    End Property

#End Region


#Region " Properties "

    ''' <summary>
    ''' Whether an action is selected: "before" and "after" need one.
    ''' </summary>
    Public ReadOnly Property HasSelection As Boolean
        Get
            Return mSelectedIndex >= 0 AndAlso mSelectedIndex < mCount
        End Get
    End Property


    ''' <summary>
    ''' The index an action added before the selected action gets.
    ''' </summary>
    Public ReadOnly Property BeforeIndex As Integer
        Get
            Return GetInsertIndex(AddPlaces.Before, mSelectedIndex, mCount)
        End Get
    End Property


    ''' <summary>
    ''' The index an action added after the selected action gets.
    ''' </summary>
    Public ReadOnly Property AfterIndex As Integer
        Get
            Return GetInsertIndex(AddPlaces.After, mSelectedIndex, mCount)
        End Get
    End Property


    ''' <summary>
    ''' The index an action added at the end of the playlist gets.
    ''' </summary>
    Public ReadOnly Property EndIndex As Integer
        Get
            Return GetInsertIndex(AddPlaces.End, mSelectedIndex, mCount)
        End Get
    End Property


    ''' <summary>
    ''' The index an action added at the default place gets.
    ''' </summary>
    Public ReadOnly Property DefaultIndex As Integer
        Get
            Return GetInsertIndex(mDefaultPlace, mSelectedIndex, mCount)
        End Get
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' Take the selected index and the length of the list; raises the changed indexes.
    ''' </summary>
    Public Sub Update(selectedIndex As Integer, count As Integer)
        If selectedIndex = mSelectedIndex AndAlso count = mCount Then Return

        mSelectedIndex = selectedIndex
        mCount = count
        RaisePropertyChanged(Function() Me.SelectedIndex)
        RaisePropertyChanged(Function() Me.Count)
        RaisePropertyChanged(Function() HasSelection)
        RaisePropertyChanged(Function() BeforeIndex)
        RaisePropertyChanged(Function() AfterIndex)
        RaisePropertyChanged(Function() EndIndex)
        RaisePropertyChanged(Function() DefaultIndex)
    End Sub


    ''' <summary>
    ''' The index an action added with this command parameter gets: at the place it names, else at the default place.
    ''' </summary>
    Public Function GetIndex(parameter As Object) As Integer
        Return GetInsertIndex(If(GetPlace(parameter), mDefaultPlace), mSelectedIndex, mCount)
    End Function


    ''' <summary>
    ''' Insert the items as one block, in their order, at the place named by the parameter or else at the default
    ''' place. A named place becomes the default when anything was inserted.
    ''' </summary>
    ''' <returns>The index of the last item inserted, -1 when there was none.</returns>
    Public Function Insert(Of T)(list As IList(Of T), items As IEnumerable(Of T), parameter As Object,
                                 selectedIndex As Integer) As Integer
        Dim place = GetPlace(parameter)
        Dim idx = GetInsertIndex(If(place, mDefaultPlace), selectedIndex, list.Count)
        Dim lastIdx = -1

        For Each item In items
            list.Insert(idx, item)
            lastIdx = idx
            idx += 1
        Next

        If lastIdx >= 0 AndAlso place.HasValue Then
            DefaultPlace = place.Value
        End If

        Return lastIdx
    End Function


    ''' <summary>
    ''' The index at which an action added at the place lands.
    ''' </summary>
    ''' <param name="selectedIndex">The selected action, -1 when none</param>
    ''' <param name="count">The number of actions in the list</param>
    Public Shared Function GetInsertIndex(place As AddPlaces, selectedIndex As Integer, count As Integer) As Integer
        If selectedIndex < 0 OrElse selectedIndex >= count Then Return count

        Select Case place
            Case AddPlaces.Before
                Return selectedIndex

            Case AddPlaces.After
                Return selectedIndex + 1

            Case Else
                Return count
        End Select
    End Function


    ''' <summary>
    ''' Whether an add command with this parameter can execute: a named "before" or "after" needs a selected action.
    ''' </summary>
    Public Shared Function CanAdd(parameter As Object, selectedIndex As Integer, count As Integer) As Boolean
        Dim place = GetPlace(parameter)
        If Not place.HasValue OrElse place.Value = AddPlaces.End Then Return True

        Return selectedIndex >= 0 AndAlso selectedIndex < count
    End Function


    ''' <summary>
    ''' The place named by a command parameter, Nothing when it names none.
    ''' </summary>
    Public Shared Function GetPlace(parameter As Object) As AddPlaces?
        If TypeOf parameter Is AddPlaces Then Return CType(parameter, AddPlaces)

        Return Nothing
    End Function

#End Region

End Class
