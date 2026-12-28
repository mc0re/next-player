Imports System.ComponentModel


''' <summary>
''' Selects the axis an editor works on; X again whenever another item is shown.
''' </summary>
''' <remarks>The selection is a state of the view, not of the item.</remarks>
Public Class CoordinateAxisSelector
    Inherits Control

#Region " SelectedAxis dependency property "

    Public Shared ReadOnly SelectedAxisProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(SelectedAxis), GetType(CoordinateAxes), GetType(CoordinateAxisSelector),
        New FrameworkPropertyMetadata(CoordinateAxes.X, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))


    <Category("Common Properties"), Description("The selected axis.")>
    Public Property SelectedAxis As CoordinateAxes
        Get
            Return CType(GetValue(SelectedAxisProperty), CoordinateAxes)
        End Get
        Set(value As CoordinateAxes)
            SetValue(SelectedAxisProperty, value)
        End Set
    End Property

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' Another item is shown: start with X.
    ''' </summary>
    Private Sub DataContextChangedHandler(sender As Object, args As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
        SetCurrentValue(SelectedAxisProperty, CoordinateAxes.X)
    End Sub

#End Region

End Class
