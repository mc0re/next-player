
Imports System.Reflection


Public Class AboutWindow
    Inherits Window

#Region " Constants "

    Private Const AboutUri = "pack://application:,,,/Resources/About.rtf"

    Private Const HelpUri = "pack://application:,,,/Resources/LocalHelp.rtf"

#End Region


#Region " AppName read-only property "

    Public ReadOnly Property AppName As String
        Get
            Return Assembly.GetExecutingAssembly().GetCustomAttribute(Of AssemblyProductAttribute)().Product
        End Get
    End Property

#End Region


#Region " Version read-only property "

    Public ReadOnly Property Version As String
        Get
            Return GetVersionText()
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Private Sub AboutWindow_Loaded(sender As Object, e As RoutedEventArgs) Handles Me.Loaded
        Dim aboutStrm = Application.GetResourceStream(New Uri(AboutUri))
        Dim range As New TextRange(AboutText.Document.ContentStart, AboutText.Document.ContentEnd)
        range.Load(aboutStrm.Stream, DataFormats.Rtf)
        aboutStrm.Stream.Close()

        Dim helpStrm = Application.GetResourceStream(New Uri(HelpUri))
        range = New TextRange(HelpText.Document.ContentStart, HelpText.Document.ContentEnd)
        range.Load(helpStrm.Stream, DataFormats.Rtf)
        helpStrm.Stream.Close()
    End Sub

#End Region


#Region " Command handlers "

    ''' <summary>
    ''' Close this window.
    ''' </summary>
    Private Sub CloseWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        DialogResult = True
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The version with the commit it was built from, "3.0.0 (85f75cc)", "+" after the hash when the build had local
    ''' changes; the version alone when the build could not stamp it.
    ''' </summary>
    Public Shared Function GetVersionText() As String
        Dim asm = Assembly.GetExecutingAssembly()
        Dim stamped = asm.GetCustomAttribute(Of AssemblyInformationalVersionAttribute)()?.InformationalVersion

        Return If(stamped, asm.GetName().Version.ToString(3))
    End Function

#End Region

End Class
