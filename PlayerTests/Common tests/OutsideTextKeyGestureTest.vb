Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports WpfResources


<TestClass>
<TestCategory("Controls")>
Public Class OutsideTextKeyGestureTest

#Region " Tests "

    <TestMethod>
    Public Sub IsTextInput_Elements_Ok()
        RunOnSta(
            Sub()
                Assert.IsTrue(OutsideTextKeyGesture.IsTextInput(New TextBox()))
                Assert.IsFalse(OutsideTextKeyGesture.IsTextInput(New TextBox() With {.IsReadOnly = True}))
                Assert.IsTrue(OutsideTextKeyGesture.IsTextInput(New RichTextBox()))
                Assert.IsTrue(OutsideTextKeyGesture.IsTextInput(New PasswordBox()))
                Assert.IsFalse(OutsideTextKeyGesture.IsTextInput(New Button()))
                Assert.IsFalse(OutsideTextKeyGesture.IsTextInput(New ListBox()))
                Assert.IsFalse(OutsideTextKeyGesture.IsTextInput(Nothing))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub Matches_TextBoxFocused_False()
        RunOnSta(
            Sub()
                Dim gesture = CreateGesture()
                Dim box As New TextBox()

                Assert.IsFalse(gesture.Matches(box, CreateKeyArgs(Key.M, box)))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub Matches_ButtonFocused_True()
        RunOnSta(
            Sub()
                Dim gesture = CreateGesture()
                Dim btn As New Button()

                Assert.IsTrue(gesture.Matches(btn, CreateKeyArgs(Key.M, btn)))
            End Sub)
    End Sub


    <TestMethod>
    Public Sub Matches_OtherKey_False()
        RunOnSta(
            Sub()
                Dim gesture = CreateGesture()
                Dim btn As New Button()

                Assert.IsFalse(gesture.Matches(btn, CreateKeyArgs(Key.N, btn)))
            End Sub)
    End Sub

#End Region


#Region " Utility "

    ' No modifiers, so that the real keyboard state of the test thread matches.
    Private Shared Function CreateGesture() As OutsideTextKeyGesture
        Return New OutsideTextKeyGesture() With {.Key = Key.M, .Modifiers = ModifierKeys.None}
    End Function


    Private Shared Function CreateKeyArgs(pressed As Key, element As UIElement) As KeyEventArgs
        Dim args As New KeyEventArgs(Keyboard.PrimaryDevice, New TestPresentationSource(), 0, pressed) With {
            .RoutedEvent = Keyboard.KeyDownEvent}
        args.Source = element
        Return args
    End Function


    ' WPF elements need an STA thread and the MSTest threads are MTA.
    Private Shared Sub RunOnSta(action As Action)
        Dim failure As Exception = Nothing
        Dim worker As New Thread(
            Sub()
                Try
                    action()
                Catch ex As Exception
                    failure = ex
                End Try
            End Sub)

        worker.SetApartmentState(ApartmentState.STA)
        worker.Start()
        worker.Join()

        If failure IsNot Nothing Then ExceptionDispatchInfo.Capture(failure).Throw()
    End Sub

#End Region

End Class
