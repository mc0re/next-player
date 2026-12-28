Imports System.Windows
Imports System.Windows.Input


''' <summary>
''' A key binding that leaves its key to an editable text box with the keyboard focus (Shift+M still types "M" there);
''' elsewhere it works as a <see cref="KeyBinding"/>.
''' </summary>
Public Class OutsideTextKeyBinding
    Inherits InputBinding

#Region " Properties "

    ''' <summary>
    ''' The key.
    ''' </summary>
    Public Property Key As Key
        Get
            Return KeyGesture.Key
        End Get
        Set(value As Key)
            KeyGesture.Key = value
        End Set
    End Property


    ''' <summary>
    ''' The modifier keys.
    ''' </summary>
    Public Property Modifiers As ModifierKeys
        Get
            Return KeyGesture.Modifiers
        End Get
        Set(value As ModifierKeys)
            KeyGesture.Modifiers = value
        End Set
    End Property


    Private ReadOnly Property KeyGesture As OutsideTextKeyGesture
        Get
            Return CType(Gesture, OutsideTextKeyGesture)
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New()
        Gesture = New OutsideTextKeyGesture()
    End Sub

#End Region


#Region " Freezable implementation "

    Protected Overrides Function CreateInstanceCore() As Freezable
        Return New OutsideTextKeyBinding()
    End Function

#End Region

End Class
