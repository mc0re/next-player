Imports System.ComponentModel
Imports System.Windows.Controls.Primitives
Imports System.Windows.Media


''' <summary>
''' A button that shows its <see cref="Note"/>, or the content of its <see cref="NoteTemplate"/>, in a pop-up under it;
''' a click, Enter or Space opens and closes it.
''' </summary>
''' <remarks>
''' The pop-up never takes the mouse capture, so the first click elsewhere still reaches its target. It closes with
''' Esc, with a click anywhere else in the window, when the button loses the keyboard focus, when the window is
''' deactivated, moved or resized, when the button is hidden and when its data context changes.
''' </remarks>
<TemplatePart(Name:="PART_Popup", Type:=GetType(Popup))>
Public Class PopupNoteButton
    Inherits Button

#Region " Fields "

    ''' <summary>
    ''' The pop-up of the template; Nothing before the template is applied.
    ''' </summary>
    Private mPopup As Popup


    ''' <summary>
    ''' The window whose events close the pop-up; Nothing while the button is not loaded.
    ''' </summary>
    Private mWindow As Window


    Private ReadOnly mWindowMouseDownHandler As New MouseButtonEventHandler(AddressOf WindowPreviewMouseDownHandler)

#End Region


#Region " Note dependency property "

    Public Shared ReadOnly NoteProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Note), GetType(String), GetType(PopupNoteButton),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("The text of the pop-up")>
    Public Property Note As String
        Get
            Return CStr(GetValue(NoteProperty))
        End Get
        Set(value As String)
            SetValue(NoteProperty, value)
        End Set
    End Property

#End Region


#Region " IsNoteOpen dependency property "

    Public Shared ReadOnly IsNoteOpenProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsNoteOpen), GetType(Boolean), GetType(PopupNoteButton),
        New FrameworkPropertyMetadata(False, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault))


    <Category("Appearance"), Description("Whether the pop-up with the note is open")>
    Public Property IsNoteOpen As Boolean
        Get
            Return CBool(GetValue(IsNoteOpenProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsNoteOpenProperty, value)
        End Set
    End Property

#End Region


#Region " NoteTemplate dependency property "

    Public Shared ReadOnly NoteTemplateProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(NoteTemplate), GetType(DataTemplate), GetType(PopupNoteButton),
        New PropertyMetadata(Nothing))


    <Category("Common Properties"), Description("Content of the pop-up below the note, for more than a text")>
    Public Property NoteTemplate As DataTemplate
        Get
            Return CType(GetValue(NoteTemplateProperty), DataTemplate)
        End Get
        Set(value As DataTemplate)
            SetValue(NoteTemplateProperty, value)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Private Sub LoadedHandler() Handles Me.Loaded
        AttachWindow(Window.GetWindow(Me))
    End Sub


    Private Sub UnloadedHandler() Handles Me.Unloaded
        CloseNote()
        AttachWindow(Nothing)
    End Sub

#End Region


#Region " Overrides "

    Public Overrides Sub OnApplyTemplate()
        MyBase.OnApplyTemplate()
        mPopup = TryCast(GetTemplateChild("PART_Popup"), Popup)

        If mPopup IsNot Nothing Then
            mPopup.Placement = PlacementMode.Custom
            mPopup.CustomPopupPlacementCallback = AddressOf PlacePopup
        End If
    End Sub


    ''' <summary>
    ''' A click, Enter or Space opens the pop-up or closes it.
    ''' </summary>
    Protected Overrides Sub OnClick()
        ToggleNote()
        MyBase.OnClick()
    End Sub


    Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
        If e.Key = Key.Escape AndAlso IsNoteOpen Then
            CloseNote()
            e.Handled = True
        End If

        MyBase.OnKeyDown(e)
    End Sub


    Protected Overrides Sub OnLostKeyboardFocus(e As KeyboardFocusChangedEventArgs)
        MyBase.OnLostKeyboardFocus(e)
        CloseNote()
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' Another item is shown: its note is not open.
    ''' </summary>
    Private Sub DataContextChangedHandler(sender As Object, args As DependencyPropertyChangedEventArgs) Handles Me.DataContextChanged
        CloseNote()
    End Sub


    Private Sub IsVisibleChangedHandler(sender As Object, args As DependencyPropertyChangedEventArgs) Handles Me.IsVisibleChanged
        If Not IsVisible Then CloseNote()
    End Sub


    ''' <summary>
    ''' A press outside the button and its pop-up closes the pop-up; the press still goes on to its target.
    ''' </summary>
    Private Sub WindowPreviewMouseDownHandler(sender As Object, args As MouseButtonEventArgs)
        If Not IsNoteOpen OrElse IsInside(args.OriginalSource) Then Return

        CloseNote()
    End Sub


    ''' <summary>
    ''' The pop-up does not follow the window: close it when the window moves or goes to the background.
    ''' </summary>
    Private Sub WindowChangedHandler(sender As Object, args As EventArgs)
        CloseNote()
    End Sub


    Private Sub WindowSizeChangedHandler(sender As Object, args As SizeChangedEventArgs)
        CloseNote()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Open the pop-up when it is closed, close it when it is open.
    ''' </summary>
    Public Sub ToggleNote()
        SetCurrentValue(IsNoteOpenProperty, Not IsNoteOpen)
    End Sub


    ''' <summary>
    ''' Close the pop-up if it is open.
    ''' </summary>
    Public Sub CloseNote()
        If IsNoteOpen Then SetCurrentValue(IsNoteOpenProperty, False)
    End Sub


    ''' <summary>
    ''' The left edge of the pop-up relative to the button's, in layout units: 0 while the pop-up fits between the
    ''' button's left edge and the window's right edge, else moved left until it ends at the window's right edge, but
    ''' never past the window's left edge.
    ''' </summary>
    Public Shared Function GetNoteOffset(noteWidth As Double, buttonLeft As Double, windowWidth As Double) As Double
        Dim overflow = buttonLeft + noteWidth - windowWidth
        If overflow <= 0 Then Return 0

        Return -Math.Min(overflow, buttonLeft)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Listen to the given window instead of the previous one; Nothing to stop listening.
    ''' </summary>
    Private Sub AttachWindow(wnd As Window)
        If wnd Is mWindow Then Return

        If mWindow IsNot Nothing Then
            mWindow.RemoveHandler(PreviewMouseDownEvent, mWindowMouseDownHandler)
            RemoveHandler mWindow.Deactivated, AddressOf WindowChangedHandler
            RemoveHandler mWindow.LocationChanged, AddressOf WindowChangedHandler
            RemoveHandler mWindow.SizeChanged, AddressOf WindowSizeChangedHandler
        End If

        mWindow = wnd

        If mWindow IsNot Nothing Then
            mWindow.AddHandler(PreviewMouseDownEvent, mWindowMouseDownHandler, True)
            AddHandler mWindow.Deactivated, AddressOf WindowChangedHandler
            AddHandler mWindow.LocationChanged, AddressOf WindowChangedHandler
            AddHandler mWindow.SizeChanged, AddressOf WindowSizeChangedHandler
        End If
    End Sub


    ''' <summary>
    ''' The pop-up below the button, its left edge at the button's unless that would take it past the window's right
    ''' edge: "Bottom" would align it right on a system set for right-handed pen input (menu drop alignment).
    ''' </summary>
    ''' <remarks>The sizes come in the units of the pop-up (device pixels where the screen is scaled).</remarks>
    Private Function PlacePopup(popupSize As Size, targetSize As Size, offset As Point) As CustomPopupPlacement()
        Dim scale = If(ActualWidth > 0, targetSize.Width / ActualWidth, 1.0)
        Dim root = If(mWindow IsNot Nothing AndAlso VisualTreeHelper.GetChildrenCount(mWindow) > 0,
            TryCast(VisualTreeHelper.GetChild(mWindow, 0), FrameworkElement), Nothing)
        Dim x = 0.0

        If root IsNot Nothing AndAlso root.IsAncestorOf(Me) Then
            Dim left = TransformToAncestor(root).Transform(New Point()).X
            x = GetNoteOffset(popupSize.Width / scale, left, root.ActualWidth) * scale
        End If

        Return {New CustomPopupPlacement(New Point(x, targetSize.Height), PopupPrimaryAxis.Horizontal)}
    End Function


    ''' <summary>
    ''' Whether the element is the button, a part of it or a part of its pop-up.
    ''' </summary>
    Private Function IsInside(element As Object) As Boolean
        Dim vis = TryCast(element, Visual)
        If vis Is Nothing Then Return False

        Return vis Is Me OrElse IsAncestorOf(vis) OrElse
            (mPopup?.Child IsNot Nothing AndAlso (vis Is mPopup.Child OrElse mPopup.Child.IsAncestorOf(vis)))
    End Function

#End Region

End Class
