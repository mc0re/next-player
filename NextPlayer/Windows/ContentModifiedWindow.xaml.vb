Imports System.ComponentModel


Public Class ContentModifiedWindow

#Region " ShallSave property "

    Public Property ShallSave As Boolean = False

#End Region


#Region " ContentName dependency proeprty "

	Public Shared ReadOnly ContentNameProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(ContentName), GetType(String), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata("Content"))


	<Category("Common Properties"), Description("What kind of content was modified; used in user message")>
    Public Property ContentName As String
        Get
            Return CStr(GetValue(ContentNameProperty))
        End Get
        Set(value As String)
            SetValue(ContentNameProperty, value)
        End Set
    End Property

#End Region


#Region " Message dependency property "

	Public Shared ReadOnly MessageProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(Message), GetType(String), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata("Playlist was modified."))


	<Category("Common Properties"), Description("The question shown to the user")>
    Public Property Message As String
        Get
            Return CStr(GetValue(MessageProperty))
        End Get
        Set(value As String)
            SetValue(MessageProperty, value)
        End Set
    End Property

#End Region


#Region " SaveCaption dependency property "

	Public Shared ReadOnly SaveCaptionProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(SaveCaption), GetType(String), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata("Save..."))


	<Category("Common Properties"), Description("Caption of the save button")>
    Public Property SaveCaption As String
        Get
            Return CStr(GetValue(SaveCaptionProperty))
        End Get
        Set(value As String)
            SetValue(SaveCaptionProperty, value)
        End Set
    End Property

#End Region


#Region " SaveToolTip dependency property "

	Public Shared ReadOnly SaveToolTipProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(SaveToolTip), GetType(String), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata("Save the playlist first"))


	<Category("Common Properties"), Description("Tool tip of the save button")>
    Public Property SaveToolTip As String
        Get
            Return CStr(GetValue(SaveToolTipProperty))
        End Get
        Set(value As String)
            SetValue(SaveToolTipProperty, value)
        End Set
    End Property

#End Region


#Region " DiscardCaption dependency property "

	Public Shared ReadOnly DiscardCaptionProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(DiscardCaption), GetType(String), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata("Don't save"))


	<Category("Common Properties"), Description("Caption of the discard button")>
    Public Property DiscardCaption As String
        Get
            Return CStr(GetValue(DiscardCaptionProperty))
        End Get
        Set(value As String)
            SetValue(DiscardCaptionProperty, value)
        End Set
    End Property

#End Region


#Region " DiscardToolTip dependency property "

	Public Shared ReadOnly DiscardToolTipProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(DiscardToolTip), GetType(String), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata("Go on without saving"))


	<Category("Common Properties"), Description("Tool tip of the discard button")>
    Public Property DiscardToolTip As String
        Get
            Return CStr(GetValue(DiscardToolTipProperty))
        End Get
        Set(value As String)
            SetValue(DiscardToolTipProperty, value)
        End Set
    End Property

#End Region


#Region " CancelToolTip dependency property "

	Public Shared ReadOnly CancelToolTipProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(CancelToolTip), GetType(String), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata("Go back without saving"))


	<Category("Common Properties"), Description("Tool tip of the cancel button")>
    Public Property CancelToolTip As String
        Get
            Return CStr(GetValue(CancelToolTipProperty))
        End Get
        Set(value As String)
            SetValue(CancelToolTipProperty, value)
        End Set
    End Property

#End Region


#Region " IsDiscardShown dependency property "

	Public Shared ReadOnly IsDiscardShownProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(IsDiscardShown), GetType(Boolean), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata(True))


	<Category("Common Properties"), Description("Whether the discard button is shown; without it the dialog asks yes or no")>
    Public Property IsDiscardShown As Boolean
        Get
            Return CBool(GetValue(IsDiscardShownProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsDiscardShownProperty, value)
        End Set
    End Property

#End Region


#Region " IsSaveDefault dependency property "

	Public Shared ReadOnly IsSaveDefaultProperty As DependencyProperty = DependencyProperty.Register(
	 NameOf(IsSaveDefault), GetType(Boolean), GetType(ContentModifiedWindow),
	 New FrameworkPropertyMetadata(True))


	<Category("Common Properties"), Description("Whether Enter presses the save button; otherwise it presses Cancel")>
    Public Property IsSaveDefault As Boolean
        Get
            Return CBool(GetValue(IsSaveDefaultProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsSaveDefaultProperty, value)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New(owner As Window)
        ' This call is required by the designer.
        InitializeComponent()

        Me.Owner = owner
        Me.WindowStartupLocation = Windows.WindowStartupLocation.CenterOwner
    End Sub

#End Region


#Region " Button handling "

    Private Sub SaveButton_Click(sender As Object, args As RoutedEventArgs)
        Me.DialogResult = True
        ShallSave = True
        Me.Close()
    End Sub


    Private Sub DiscardButton_Click(sender As Object, args As RoutedEventArgs)
        Me.DialogResult = True
        Me.Close()
    End Sub

#End Region

End Class
