Imports System.Globalization
Imports System.Windows.Media


''' <summary>
''' Dragging a colour from one box of the skin editor to another: when a move starts a drag, what the drag carries,
''' and whether a box takes it.
''' </summary>
Public NotInheritable Class ColorDragRules

#Region " Constants "

    ''' <summary>
    ''' The data format of a dragged colour: a private one, so that text dragged from other programs is not taken.
    ''' </summary>
    Public Const DataFormatName = "NexTPlayer.SkinColor"

#End Region


#Region " Init and clean-up "

    Private Sub New()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Whether the mouse has moved from <paramref name="start"/> far enough to start a drag.
    ''' </summary>
    ''' <param name="minHorizontal">The system's drag distance, <see cref="SystemParameters.MinimumHorizontalDragDistance"/>.</param>
    ''' <param name="minVertical">The system's drag distance, <see cref="SystemParameters.MinimumVerticalDragDistance"/>.</param>
    Public Shared Function IsDragMove(start As Point, current As Point, minHorizontal As Double, minVertical As Double) As Boolean
        Return Math.Abs(current.X - start.X) > minHorizontal OrElse Math.Abs(current.Y - start.Y) > minVertical
    End Function


    ''' <summary>
    ''' The data of a drag that carries <paramref name="color"/>, alpha included.
    ''' </summary>
    Public Shared Function CreateData(color As Color) As DataObject
        Dim data As New DataObject()
        data.SetData(DataFormatName, color.ToString(CultureInfo.InvariantCulture))

        Return data
    End Function


    ''' <summary>
    ''' The colour a drag carries.
    ''' </summary>
    ''' <returns>Nothing when <paramref name="data"/> holds no colour of a box.</returns>
    Public Shared Function GetColor(data As IDataObject) As Color?
        If data Is Nothing OrElse Not data.GetDataPresent(DataFormatName) Then Return Nothing

        Dim text = TryCast(data.GetData(DataFormatName), String)
        If String.IsNullOrWhiteSpace(text) Then Return Nothing

        Try
            Return CType(ColorConverter.ConvertFromString(text), Color)

        Catch ex As FormatException
            Return Nothing
        End Try
    End Function


    ''' <summary>
    ''' What dropping <paramref name="data"/> on a box does: copy a colour of another box into an editable one, else
    ''' nothing.
    ''' </summary>
    ''' <param name="isSource">Whether the drag started from this box.</param>
    ''' <param name="isEditable">Whether the box edits its colour.</param>
    Public Shared Function GetDropEffect(data As IDataObject, isSource As Boolean, isEditable As Boolean) As DragDropEffects
        If isSource OrElse Not isEditable Then Return DragDropEffects.None
        If data Is Nothing OrElse Not data.GetDataPresent(DataFormatName) Then Return DragDropEffects.None

        Return DragDropEffects.Copy
    End Function

#End Region

End Class
