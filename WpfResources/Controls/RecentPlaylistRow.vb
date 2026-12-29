Imports System.ComponentModel
Imports System.Windows.Controls.Primitives
Imports System.Windows.Media


''' <summary>
''' A row of the recent playlists flyout: the row loads its playlist; a pin switch and a "remove" button on the right.
''' </summary>
''' <remarks>
''' Column 0 is the row (<c>PART_Row</c>), 1 the pin (<c>PART_Pin</c>), 2 "remove" (<c>PART_Remove</c>); the template
''' shows the pin and "remove" only when their commands are set. They share <see cref="CommandParameter"/>. The row
''' never takes the keyboard focus; the flyout's keyboard cursor is <see cref="CursorColumn"/>.
''' </remarks>
<TemplatePart(Name:="PART_Row", Type:=GetType(ButtonBase))>
<TemplatePart(Name:="PART_Pin", Type:=GetType(ButtonBase))>
<TemplatePart(Name:="PART_Remove", Type:=GetType(ButtonBase))>
Public Class RecentPlaylistRow
    Inherits Control

#Region " Constants "

    Public Const RowColumn = 0


    Public Const PinColumn = 1


    Public Const RemoveColumn = 2


    ''' <summary>
    ''' The number of columns: the row, the pin and "remove".
    ''' </summary>
    Public Const ColumnCount = 3

#End Region


#Region " Fields "

    ''' <summary>
    ''' The parts of the template by column; empty before the template is applied.
    ''' </summary>
    Private ReadOnly mParts(ColumnCount - 1) As ButtonBase

#End Region


#Region " Command dependency property "

    Public Shared ReadOnly CommandProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Command), GetType(ICommand), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The command of the row: load the playlist")>
    Public Property Command As ICommand
        Get
            Return CType(GetValue(CommandProperty), ICommand)
        End Get
        Set(value As ICommand)
            SetValue(CommandProperty, value)
        End Set
    End Property

#End Region


#Region " CommandParameter dependency property "

    Public Shared ReadOnly CommandParameterProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(CommandParameter), GetType(Object), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The parameter of the row's, the pin's and the remove command")>
    Public Property CommandParameter As Object
        Get
            Return GetValue(CommandParameterProperty)
        End Get
        Set(value As Object)
            SetValue(CommandParameterProperty, value)
        End Set
    End Property

#End Region


#Region " PinCommand dependency property "

    Public Shared ReadOnly PinCommandProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(PinCommand), GetType(ICommand), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The command of the pin switch; no pin without it")>
    Public Property PinCommand As ICommand
        Get
            Return CType(GetValue(PinCommandProperty), ICommand)
        End Get
        Set(value As ICommand)
            SetValue(PinCommandProperty, value)
        End Set
    End Property

#End Region


#Region " RemoveCommand dependency property "

    Public Shared ReadOnly RemoveCommandProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(RemoveCommand), GetType(ICommand), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The command of the remove button; no button without it")>
    Public Property RemoveCommand As ICommand
        Get
            Return CType(GetValue(RemoveCommandProperty), ICommand)
        End Get
        Set(value As ICommand)
            SetValue(RemoveCommandProperty, value)
        End Set
    End Property

#End Region


#Region " Text dependency property "

    Public Shared ReadOnly TextProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Text), GetType(String), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The first line, the name; also the automation name of the row")>
    Public Property Text As String
        Get
            Return CStr(GetValue(TextProperty))
        End Get
        Set(value As String)
            SetValue(TextProperty, value)
        End Set
    End Property

#End Region


#Region " Detail dependency property "

    Public Shared ReadOnly DetailProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Detail), GetType(String), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The second line, the folder; none when Nothing")>
    Public Property Detail As String
        Get
            Return CStr(GetValue(DetailProperty))
        End Get
        Set(value As String)
            SetValue(DetailProperty, value)
        End Set
    End Property

#End Region


#Region " KeyText dependency property "

    Public Shared ReadOnly KeyTextProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(KeyText), GetType(String), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The key of the row's command, as written at the right")>
    Public Property KeyText As String
        Get
            Return CStr(GetValue(KeyTextProperty))
        End Get
        Set(value As String)
            SetValue(KeyTextProperty, value)
        End Set
    End Property

#End Region


#Region " Number dependency property "

    Public Shared ReadOnly NumberProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Number), GetType(Integer), GetType(RecentPlaylistRow),
        New PropertyMetadata(0))


    <Category("Common Properties"), Description("The number spoken to load the row; 0 for none")>
    Public Property Number As Integer
        Get
            Return CInt(GetValue(NumberProperty))
        End Get
        Set(value As Integer)
            SetValue(NumberProperty, value)
        End Set
    End Property

#End Region


#Region " Image dependency property "

    Public Shared ReadOnly ImageProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Image), GetType(ImageSource), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Appearance"), Description("The image at the left of the row")>
    Public Property Image As ImageSource
        Get
            Return CType(GetValue(ImageProperty), ImageSource)
        End Get
        Set(value As ImageSource)
            SetValue(ImageProperty, value)
        End Set
    End Property

#End Region


#Region " IsCurrent dependency property "

    Public Shared ReadOnly IsCurrentProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsCurrent), GetType(Boolean), GetType(RecentPlaylistRow),
        New PropertyMetadata(False))


    <Category("Appearance"), Description("Whether the row is the open playlist: marked, not removable")>
    Public Property IsCurrent As Boolean
        Get
            Return CBool(GetValue(IsCurrentProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsCurrentProperty, value)
        End Set
    End Property

#End Region


#Region " IsPinned dependency property "

    Public Shared ReadOnly IsPinnedProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsPinned), GetType(Boolean), GetType(RecentPlaylistRow),
        New PropertyMetadata(False))


    <Category("Appearance"), Description("Whether the playlist is pinned: the pin switch is on")>
    Public Property IsPinned As Boolean
        Get
            Return CBool(GetValue(IsPinnedProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsPinnedProperty, value)
        End Set
    End Property

#End Region


#Region " IsAvailable dependency property "

    Public Shared ReadOnly IsAvailableProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsAvailable), GetType(Boolean?), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Appearance"), Description("Whether the file was found; False: marked, cannot be loaded; Nothing: not known")>
    Public Property IsAvailable As Boolean?
        Get
            Return CType(GetValue(IsAvailableProperty), Boolean?)
        End Get
        Set(value As Boolean?)
            SetValue(IsAvailableProperty, value)
        End Set
    End Property

#End Region


#Region " ItemId dependency property "

    Public Shared ReadOnly ItemIdProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ItemId), GetType(String), GetType(RecentPlaylistRow),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The automation id of the row; the pin and remove add Pin, Remove")>
    Public Property ItemId As String
        Get
            Return CStr(GetValue(ItemIdProperty))
        End Get
        Set(value As String)
            SetValue(ItemIdProperty, value)
        End Set
    End Property

#End Region


#Region " CursorColumn dependency property "

    Public Shared ReadOnly CursorColumnProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(CursorColumn), GetType(Integer), GetType(RecentPlaylistRow),
        New PropertyMetadata(-1, New PropertyChangedCallback(AddressOf CursorColumnChanged)))


    <Category("Appearance"), Description("The column of the flyout's keyboard cursor in this row: 0 the row, 1 the pin, 2 remove, -1 none")>
    Public Property CursorColumn As Integer
        Get
            Return CInt(GetValue(CursorColumnProperty))
        End Get
        Set(value As Integer)
            SetValue(CursorColumnProperty, value)
        End Set
    End Property


    Private Shared Sub CursorColumnChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, RecentPlaylistRow)
        this.HasCursor = CInt(args.NewValue) >= 0
    End Sub

#End Region


#Region " HasCursor read-only dependency property "

    Private Shared ReadOnly HasCursorPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(HasCursor), GetType(Boolean), GetType(RecentPlaylistRow),
        New PropertyMetadata(False))


    Public Shared ReadOnly HasCursorProperty As DependencyProperty = HasCursorPropertyKey.DependencyProperty


    <Category("Appearance"), Description("Whether the flyout's keyboard cursor is in this row")>
    Public Property HasCursor As Boolean
        Get
            Return CBool(GetValue(HasCursorProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(HasCursorPropertyKey, value)
        End Set
    End Property

#End Region


#Region " Overrides "

    Public Overrides Sub OnApplyTemplate()
        MyBase.OnApplyTemplate()
        mParts(RowColumn) = TryCast(GetTemplateChild("PART_Row"), ButtonBase)
        mParts(PinColumn) = TryCast(GetTemplateChild("PART_Pin"), ButtonBase)
        mParts(RemoveColumn) = TryCast(GetTemplateChild("PART_Remove"), ButtonBase)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The part of a column; Nothing when the template has no such part.
    ''' </summary>
    Public Function GetPart(column As Integer) As ButtonBase
        If column < 0 OrElse column >= ColumnCount Then Return Nothing

        If mParts(RowColumn) Is Nothing Then
            ApplyTemplate()
        End If

        Return mParts(column)
    End Function


    ''' <summary>
    ''' Whether the column has a part that is shown and can be pressed now.
    ''' </summary>
    Public Function IsColumnEnabled(column As Integer) As Boolean
        Dim part = GetPart(column)

        Return part IsNot Nothing AndAlso part.IsEnabled AndAlso part.Visibility = Visibility.Visible
    End Function


    ''' <summary>
    ''' Whether the element is the pin or the remove button of a row: a press on it leaves the flyout open.
    ''' </summary>
    Public Shared Function IsStayOpenPart(element As Object) As Boolean
        Dim part = TryCast(element, ButtonBase)
        Dim row = TryCast(part?.TemplatedParent, RecentPlaylistRow)
        If row Is Nothing Then Return False

        Return part Is row.GetPart(PinColumn) OrElse part Is row.GetPart(RemoveColumn)
    End Function

#End Region

End Class
