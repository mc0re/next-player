Imports System.Windows.Controls
Imports System.Windows.Controls.Primitives
Imports System.Windows.Input


''' <summary>
''' A key with modifiers that does not match while an editable text box has the keyboard focus, so that the text box
''' still receives the character.
''' </summary>
''' <remarks>A <see cref="KeyGesture"/> cannot be used: its constructors refuse a letter with Shift or no modifier.</remarks>
Public Class OutsideTextKeyGesture
    Inherits InputGesture

#Region " Properties "

    ''' <summary>
    ''' The key.
    ''' </summary>
    Public Property Key As Key


    ''' <summary>
    ''' The modifier keys that must be pressed, exactly.
    ''' </summary>
    Public Property Modifiers As ModifierKeys

#End Region


#Region " InputGesture implementation "

    Public Overrides Function Matches(targetElement As Object, inputEventArgs As InputEventArgs) As Boolean
        Dim args = TryCast(inputEventArgs, KeyEventArgs)
        If args Is Nothing OrElse IsTextInput(args.OriginalSource) Then Return False

        Dim realKey = If(args.Key = Input.Key.System, args.SystemKey, args.Key)
        Return realKey = Key AndAlso args.KeyboardDevice.Modifiers = Modifiers
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' Whether the element takes typed text: an editable text box or a password box.
    ''' </summary>
    Public Shared Function IsTextInput(element As Object) As Boolean
        If TypeOf element Is PasswordBox Then Return True

        Dim box = TryCast(element, TextBoxBase)
        Return box IsNot Nothing AndAlso Not box.IsReadOnly
    End Function

#End Region

End Class
