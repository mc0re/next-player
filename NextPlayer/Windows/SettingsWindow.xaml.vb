Imports System.ComponentModel
Imports AudioChannelLibrary
Imports PlayerActions
Imports VoiceControlLibrary
Imports Common
Imports TextChannelLibrary
Imports WpfResources


Partial Public Class SettingsWindow
    Inherits Window

#Region " OnAccept property "

    Public Property OnAccept As Action

#End Region


#Region " CopyEnvironment command "

    Public Property CopyEnvironmentCommand As New DelegateCommand(AddressOf CreateCopyOfCurrentExecuted)


    ''' <summary>
    ''' Copy the current environment under a free name, the local settings and the playlist's outputs, links and room,
    ''' and make the copy current.
    ''' </summary>
    Private Sub CreateCopyOfCurrentExecuted(param As Object)
        Dim curConf = CType(AppConfiguration.Instance.CurrentEnvironment, AppEnvironmentConfiguration)
        Dim newName = ConfigurationManager.GetCopyName(curConf.Name, AddressOf ConfigurationManager.Exists)
        AppConfiguration.Instance.CloneCurrentEnvironment(newName)
        AppConfiguration.Instance.CurrentActionCollectionTyped?.CloneCurrentEnvironment(newName)

        AppConfiguration.Instance.EnvironmentName = newName
    End Sub

#End Region


#Region " ManageEnvironment command "

    Public Property ManageEnvironmentCommand As New DelegateCommand(AddressOf ManageEnvironmentCommandExecuted)


    ''' <remarks>The dialog opens after the drop-down has handled the choice: the drop-down shows the environment again,
    ''' and the call that chose "Manage..." (a click, UI Automation) returns instead of waiting for the dialog.</remarks>
    Private Sub ManageEnvironmentCommandExecuted(param As Object)
        Dispatcher.BeginInvoke(New Action(
            Sub()
                Dim wnd As New ManageEnvironmentsWindow() With {
                    .Owner = Me
                }
                wnd.ShowDialog()
            End Sub))
    End Sub

#End Region


#Region " VoiceCommands dependency property "

    Public Shared ReadOnly VoiceCommandsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(VoiceCommands), GetType(VoiceCommandSettingItemCollection), GetType(SettingsWindow))


    <Category("Common Properties"), Description("A list of available voice commands and their settings")>
    Public Property VoiceCommands As VoiceCommandSettingItemCollection
        Get
            Return CType(GetValue(VoiceCommandsProperty), VoiceCommandSettingItemCollection)
        End Get
        Set(value As VoiceCommandSettingItemCollection)
            SetValue(VoiceCommandsProperty, value)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New()
        MyBase.New()

        InitializeComponent()
    End Sub


    ''' <summary>
    ''' Unsaved skin edits: ask whether to save them; the window stays open when the answer is "Cancel".
    ''' </summary>
    Private Sub ClosingHandler(sender As Object, args As CancelEventArgs) Handles Me.Closing
        If Not ResolveSkinChanges() Then
            args.Cancel = True
        End If
    End Sub


    Private Sub ClosedHandler() Handles Me.Closed
        Dim textPhysical = InterfaceMapper.GetImplementation(Of ITextEnvironmentStorage)()
        textPhysical.HideAll()
        Dim textLogical = InterfaceMapper.GetImplementation(Of ITextChannelStorage)()
        textLogical.HideAll()

        Dim audioPhysical = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)()
        audioPhysical.StopAllTests()
        Dim audioLogical = InterfaceMapper.GetImplementation(Of IAudioChannelStorage)()
        audioLogical.StopAllTests()

        ' Execute always so that voice command settings match the actual engine configuration
        OnAccept.Invoke()

        AppConfiguration.Instance.LoadSkinFromAppConfig()
    End Sub

#End Region


#Region " XAML-bound commands "

    ''' <summary>
    ''' Save the settings and close this window.
    ''' </summary>
    ''' <remarks>
    ''' The window is shown with <c>Show()</c>: setting <c>DialogResult</c> would throw.
    ''' </remarks>
    Private Sub CloseSettingsWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        AppConfiguration.Instance.SaveSettings()
        Close()
    End Sub


    ''' <summary>
    ''' Close this window; nothing is undone, since the settings apply as they are changed.
    ''' </summary>
    Private Sub CancelSettingsWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        Close()
    End Sub


    ''' <summary>
    ''' Choose a presentation file.
    ''' </summary>
    Private Sub ReplacePptFileCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = True
    End Sub


    ''' <summary>
    ''' Choose a presentation file.
    ''' </summary>
    Private Sub ReplaceFileCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
            .DefaultExt = PlayerWindow.PresentationDefaultExtension,
            .Filter = PlayerWindow.PresentationExtensionFilter
        }

        Dim presConf = InterfaceMapper.GetImplementation(Of IPresenterConfiguration)()
        If presConf Is Nothing Then
            InterfaceMapper.GetImplementation(Of IMessageLog)().LogPowerPointError(
                    "No presentation handler found.")
            Return
        End If

        Dim pres = presConf.PresentationFile

        If String.IsNullOrWhiteSpace(pres?.FileName) Then
            dlg.InitialDirectory = InterfaceMapper.GetImplementation(Of IPlaylist)().LastRootPath
        Else
            dlg.InitialDirectory = System.IO.Path.GetDirectoryName(pres.FileName)
            dlg.FileName = System.IO.Path.GetFileNameWithoutExtension(pres.FileName)
        End If

        ' Show open file dialog box 
        Dim result? As Boolean = dlg.ShowDialog()

        ' Process open file dialog box results 
        If result <> True Then Return

        Try
            Mouse.OverrideCursor = Cursors.Wait
            presConf.SetPresentation(dlg.FileName)
        Finally
            Mouse.OverrideCursor = Nothing
        End Try
    End Sub


    ''' <summary>
    ''' Check whether there is a file to update.
    ''' </summary>
    Private Sub HasPptFileCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        Dim pres = InterfaceMapper.GetImplementation(Of IPresenterConfiguration)()?.PresentationFile
        args.CanExecute = Not String.IsNullOrWhiteSpace(pres?.FileName)
    End Sub


    ''' <summary>
    ''' Open PowerPoint with the given file.
    ''' </summary>
    Private Sub OpenPptCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        Dim pres = PresenterFactory.GetReference(0)
        pres.OpenApplication()
    End Sub


    ''' <summary>
    ''' Refresh file info.
    ''' </summary>
    Private Sub UpdateFileCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        Dim pres = PresenterFactory.GetReference(0)
        pres.UpdateThumbnails(True)
    End Sub


    ''' <summary>
    ''' Show link editor for the given channel link.
    ''' </summary>
    Private Sub ShowLinkEditorCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        Dim args = CType(e.Parameter, ShowLinkEditorCommandArgs)
        Dim wnd As New ChannelLinkEditorWindow() With {
            .Owner = Me,
            .Link = args.Link,
            .LogicalChannel = args.LogicalChannel,
            .PhysicalChannel = args.PhysicalChannel,
            .LinkEditorTemplate = args.Template,
            .DeleteLinkCommand = args.DeleteCommand
        }
        wnd.Show()
    End Sub


    ''' <summary>
    ''' The voice feedback can be tested while voice control is on.
    ''' </summary>
    Private Sub TestVoiceFeedbackCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        Dim config = InterfaceMapper.GetImplementation(Of IVoiceConfiguration)()
        args.CanExecute = config.IsVoiceControlEnabled
    End Sub


    ''' <summary>
    ''' Speak the voice's name on the feedback channel; without a channel, ask for one in the message list.
    ''' </summary>
    Private Sub TestVoiceFeedbackCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim synth = InterfaceMapper.GetImplementation(Of ISpeechSynthesizer)()
        Dim config = InterfaceMapper.GetImplementation(Of IVoiceConfiguration)()

        If config.VoiceControlFeedbackChannel <= 0 Then
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogInformation(
                "Choose a feedback channel first: without one the voice feedback is not spoken.")
            Return
        End If

        synth?.Speak(config.VoiceControlFeedbackVoice)
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' A skin is about to be loaded or the default restored: unsaved skin edits may be saved first; "Cancel" keeps the
    ''' skin as it is. "Discard" leaves the edits to the replacement, so a cancelled file dialog still keeps them.
    ''' </summary>
    Private Sub SkinReplacingHandler(sender As Object, args As CancelEventArgs) Handles SkinEditor.SkinReplacing
        If Not AskToSaveSkin("Save the skin to a file first", "Go on without saving the skin changes",
                             "Keep the current skin") Then
            args.Cancel = True
        End If
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' If the skin has unsaved edits, ask whether to save them to a file, and save or discard them.
    ''' </summary>
    ''' <returns>False when the user keeps the settings window open: the question or the file dialog was cancelled.</returns>
    ''' <remarks>Also called by the main window when it closes: an owned window gets no <c>Closing</c> then.</remarks>
    Public Function ResolveSkinChanges() As Boolean
        If Not AskToSaveSkin("Save the skin to a file and use it", "Close without saving the skin changes",
                             "Keep the settings open") Then Return False

        ' "Discard": the edits are given up now
        If AppConfiguration.Instance.Skin.HasUnsavedChanges Then
            AppConfiguration.Instance.LoadSkinFromAppConfig()
        End If

        Return True
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' If the skin has unsaved edits, ask whether to save them to a file, and save them on "Save".
    ''' </summary>
    ''' <returns>False when the question or the file dialog was cancelled or the file could not be written.</returns>
    Private Function AskToSaveSkin(saveToolTip As String, discardToolTip As String, cancelToolTip As String) As Boolean
        Dim skin = AppConfiguration.Instance.Skin
        If Not skin.HasUnsavedChanges Then Return True

        Dim dlg As New ContentModifiedWindow(Me) With {
            .Message = "Save the skin changes to a file?",
            .SaveCaption = "Save",
            .SaveToolTip = saveToolTip,
            .DiscardCaption = "Discard",
            .DiscardToolTip = discardToolTip,
            .CancelToolTip = cancelToolTip
        }
        dlg.ShowDialog()

        If dlg.DialogResult <> True Then Return False
        If dlg.ShallSave Then Return SkinEditorControl.SaveToFile(skin, Me)

        Return True
    End Function

#End Region

End Class
