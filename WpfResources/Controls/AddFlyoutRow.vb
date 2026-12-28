Imports System.ComponentModel
Imports System.Windows.Controls.Primitives
Imports System.Windows.Media


''' <summary>
''' A row of an add flyout: the row itself adds its item at the default place, its three place buttons add it at
''' their places.
''' </summary>
''' <remarks>
''' Column 0 is the row (<c>PART_Row</c>), columns 1 to 3 are the place buttons (<c>PART_Place1</c> to
''' <c>PART_Place3</c>). The row never takes the keyboard focus; the flyout's keyboard cursor is
''' <see cref="CursorColumn"/>.
''' </remarks>
<TemplatePart(Name:="PART_Row", Type:=GetType(ButtonBase))>
<TemplatePart(Name:="PART_Place1", Type:=GetType(ButtonBase))>
<TemplatePart(Name:="PART_Place2", Type:=GetType(ButtonBase))>
<TemplatePart(Name:="PART_Place3", Type:=GetType(ButtonBase))>
Public Class AddFlyoutRow
    Inherits Control

#Region " Constants "

    ''' <summary>
    ''' The number of columns: the row itself and its three place buttons.
    ''' </summary>
    Public Const ColumnCount = 4

#End Region


#Region " Fields "

    ''' <summary>
    ''' The row part and the place buttons of the template, by column; empty before the template is applied.
    ''' </summary>
    Private ReadOnly mParts(ColumnCount - 1) As ButtonBase

#End Region


#Region " Command dependency property "

    Public Shared ReadOnly CommandProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Command), GetType(ICommand), GetType(AddFlyoutRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The add command of the row and of its place buttons")>
    Public Property Command As ICommand
        Get
            Return CType(GetValue(CommandProperty), ICommand)
        End Get
        Set(value As ICommand)
            SetValue(CommandProperty, value)
        End Set
    End Property

#End Region


#Region " Image dependency property "

    Public Shared ReadOnly ImageProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Image), GetType(ImageSource), GetType(AddFlyoutRow),
        New PropertyMetadata(Nothing))


    <Category("Appearance"), Description("The image of the item, drawn on a round button")>
    Public Property Image As ImageSource
        Get
            Return CType(GetValue(ImageProperty), ImageSource)
        End Get
        Set(value As ImageSource)
            SetValue(ImageProperty, value)
        End Set
    End Property

#End Region


#Region " Text dependency property "

    Public Shared ReadOnly TextProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Text), GetType(String), GetType(AddFlyoutRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The name shown in the row, also its automation name")>
    Public Property Text As String
        Get
            Return CStr(GetValue(TextProperty))
        End Get
        Set(value As String)
            SetValue(TextProperty, value)
        End Set
    End Property

#End Region


#Region " KeyText dependency property "

    Public Shared ReadOnly KeyTextProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(KeyText), GetType(String), GetType(AddFlyoutRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The key that adds the item, as written in the row")>
    Public Property KeyText As String
        Get
            Return CStr(GetValue(KeyTextProperty))
        End Get
        Set(value As String)
            SetValue(KeyTextProperty, value)
        End Set
    End Property

#End Region


#Region " ItemName dependency property "

    Public Shared ReadOnly ItemNameProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ItemName), GetType(String), GetType(AddFlyoutRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The item in the tool tips of the place buttons: ""Add <item> before selected action""")>
    Public Property ItemName As String
        Get
            Return CStr(GetValue(ItemNameProperty))
        End Get
        Set(value As String)
            SetValue(ItemNameProperty, value)
        End Set
    End Property

#End Region


#Region " ItemId dependency property "

    Public Shared ReadOnly ItemIdProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ItemId), GetType(String), GetType(AddFlyoutRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The automation id of the row; the place buttons add Before, After, End")>
    Public Property ItemId As String
        Get
            Return CStr(GetValue(ItemIdProperty))
        End Get
        Set(value As String)
            SetValue(ItemIdProperty, value)
        End Set
    End Property

#End Region


#Region " DefaultParameter dependency property "

    Public Shared ReadOnly DefaultParameterProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(DefaultParameter), GetType(Object), GetType(AddFlyoutRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The command parameter of the default place: its button is drawn pressed")>
    Public Property DefaultParameter As Object
        Get
            Return GetValue(DefaultParameterProperty)
        End Get
        Set(value As Object)
            SetValue(DefaultParameterProperty, value)
        End Set
    End Property

#End Region


#Region " CursorColumn dependency property "

    Public Shared ReadOnly CursorColumnProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(CursorColumn), GetType(Integer), GetType(AddFlyoutRow),
        New PropertyMetadata(-1))


    <Category("Appearance"), Description("The column of the flyout's keyboard cursor in this row: 0 the row, 1 to 3 a place button, -1 none")>
    Public Property CursorColumn As Integer
        Get
            Return CInt(GetValue(CursorColumnProperty))
        End Get
        Set(value As Integer)
            SetValue(CursorColumnProperty, value)
        End Set
    End Property

#End Region


#Region " Overrides "

    Public Overrides Sub OnApplyTemplate()
        MyBase.OnApplyTemplate()
        mParts(0) = TryCast(GetTemplateChild("PART_Row"), ButtonBase)

        For column = 1 To ColumnCount - 1
            mParts(column) = TryCast(GetTemplateChild("PART_Place" & column), ButtonBase)
        Next
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The row part (column 0) or a place button (1 to 3); Nothing when the template has no such part.
    ''' </summary>
    Public Function GetPart(column As Integer) As ButtonBase
        If column < 0 OrElse column >= ColumnCount Then Return Nothing

        If mParts(0) Is Nothing Then
            ApplyTemplate()
        End If

        Return mParts(column)
    End Function


    ''' <summary>
    ''' Whether the column has a part that can be pressed now.
    ''' </summary>
    Public Function IsColumnEnabled(column As Integer) As Boolean
        Dim part = GetPart(column)

        Return part IsNot Nothing AndAlso part.IsEnabled
    End Function


    ''' <summary>
    ''' The column of the place button of the default place; 0 when none is.
    ''' </summary>
    Public Function GetDefaultColumn() As Integer
        For column = 1 To ColumnCount - 1
            Dim place = TryCast(GetPart(column), AddPlaceButton)
            If place IsNot Nothing AndAlso place.IsDefaultPlace Then Return column
        Next

        Return 0
    End Function


    ''' <summary>
    ''' The command parameter of the enabled place button under the pointer; Nothing when there is none.
    ''' </summary>
    Public Function GetHoveredPlaceParameter() As Object
        For column = 1 To ColumnCount - 1
            Dim part = GetPart(column)
            If part IsNot Nothing AndAlso part.IsEnabled AndAlso part.IsMouseOver Then Return part.CommandParameter
        Next

        Return Nothing
    End Function

#End Region

End Class
