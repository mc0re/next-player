Imports System.ComponentModel
Imports System.Windows.Automation


''' <summary>
''' A place button of an add flyout row: adds at the place named by its command parameter, drawn pressed while that
''' place is the default one.
''' </summary>
''' <remarks>
''' A <see cref="Button"/>, not a toggle: UI Automation invokes it. The default one carries the automation item status
''' <see cref="DefaultItemStatus"/>.
''' </remarks>
Public Class AddPlaceButton
    Inherits Button

#Region " Constants "

    ''' <summary>
    ''' The automation item status of the button of the default place.
    ''' </summary>
    Public Const DefaultItemStatus = "default"

#End Region


#Region " DefaultParameter dependency property "

    Public Shared ReadOnly DefaultParameterProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(DefaultParameter), GetType(Object), GetType(AddPlaceButton),
        New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf PlaceChanged)))


    ''' <summary>
    ''' The command parameter is the default place when it equals this.
    ''' </summary>
    <Category("Common Properties"), Description("The parameter of the default place")>
    Public Property DefaultParameter As Object
        Get
            Return GetValue(DefaultParameterProperty)
        End Get
        Set(value As Object)
            SetValue(DefaultParameterProperty, value)
        End Set
    End Property


    Private Shared Sub PlaceChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        CType(obj, AddPlaceButton).UpdateIsDefaultPlace()
    End Sub

#End Region


#Region " IsDefaultPlace read-only dependency property "

    Private Shared ReadOnly IsDefaultPlacePropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsDefaultPlace), GetType(Boolean), GetType(AddPlaceButton),
        New PropertyMetadata(False))


    Public Shared ReadOnly IsDefaultPlaceProperty As DependencyProperty = IsDefaultPlacePropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Whether the button's place is the default place")>
    Public Property IsDefaultPlace As Boolean
        Get
            Return CBool(GetValue(IsDefaultPlaceProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsDefaultPlacePropertyKey, value)
        End Set
    End Property

#End Region


#Region " IsCursor dependency property "

    Public Shared ReadOnly IsCursorProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsCursor), GetType(Boolean), GetType(AddPlaceButton),
        New PropertyMetadata(False))


    <Category("Appearance"), Description("Whether the keyboard cursor of the flyout is on the button")>
    Public Property IsCursor As Boolean
        Get
            Return CBool(GetValue(IsCursorProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsCursorProperty, value)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Shared Sub New()
        CommandParameterProperty.OverrideMetadata(GetType(AddPlaceButton),
            New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf PlaceChanged)))
    End Sub

#End Region


#Region " Utility "

    Private Sub UpdateIsDefaultPlace()
        IsDefaultPlace = CommandParameter IsNot Nothing AndAlso CommandParameter.Equals(DefaultParameter)
        AutomationProperties.SetItemStatus(Me, If(IsDefaultPlace, DefaultItemStatus, String.Empty))
    End Sub

#End Region

End Class
