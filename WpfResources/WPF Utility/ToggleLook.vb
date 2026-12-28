Imports System.Windows.Media


''' <summary>
''' Looks of a toggle button that its template reads.
''' </summary>
Public NotInheritable Class ToggleLook

#Region " LitBackground attached dependency property "

    Public Shared ReadOnly LitBackgroundProperty As DependencyProperty = DependencyProperty.RegisterAttached(
        "LitBackground", GetType(Brush), GetType(ToggleLook), New PropertyMetadata(Nothing))


    ''' <summary>
    ''' The fill of a raised toggle that is on; its content is drawn over it in the toggle's own background.
    ''' </summary>
    Public Shared Function GetLitBackground(elem As DependencyObject) As Brush
        Return CType(elem.GetValue(LitBackgroundProperty), Brush)
    End Function


    Public Shared Sub SetLitBackground(elem As DependencyObject, value As Brush)
        elem.SetValue(LitBackgroundProperty, value)
    End Sub

#End Region


#Region " Init and clean-up "

    Private Sub New()
    End Sub

#End Region

End Class
