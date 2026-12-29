Imports System.ComponentModel
Imports System.IO
Imports Common


Public Class SkinEditorControl
    Inherits Control

#Region " SkinReplacing event "

    ''' <summary>
    ''' Raised before "Load skin from file" or "Set default skin" replaces the skin; a handler sets <c>Cancel</c> to keep it.
    ''' </summary>
    Public Event SkinReplacing As EventHandler(Of CancelEventArgs)

#End Region


#Region " Constants "

    Private Const SkinExtensionFilter = "NexTPlayer skins|*.tps|All files|*.*"

    Private Const SkinDefaultExtension = ".tps"

#End Region


#Region " Fields "

    ''' <summary>
    ''' The skin file loaded or saved last in this session; empty after "Set default skin", Nothing before any of them.
    ''' </summary>
    Private Shared mLastSkinFile As String

#End Region


#Region " Command definitions "

    Public Property LoadSkinCommand As New DelegateCommand(AddressOf LoadCommandExecute)

    Public Property SaveSkinCommand As New DelegateCommand(AddressOf SaveCommandExecute)

    Public Property SetDefaultSkinCommand As New DelegateCommand(AddressOf SetDefaultCommandExecute, AddressOf SetDefaultCommandCanExecute)

#End Region


#Region " Skin dependency property "

    ''' <summary>
    ''' Initializer should also be okay in design mode.
    ''' </summary>
    Public Shared ReadOnly SkinProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Skin), GetType(SkinConfiguration), GetType(SkinEditorControl),
        New PropertyMetadata(InterfaceMapper.GetImplementation(Of IConfiguration)(True)?.Skin, AddressOf SkinChanged))


    Private Shared Sub SkinChanged(d As DependencyObject, e As DependencyPropertyChangedEventArgs)
        CType(d, SkinEditorControl).ListenToSkin(TryCast(e.OldValue, SkinConfiguration), TryCast(e.NewValue, SkinConfiguration))
    End Sub


    Public Property Skin As SkinConfiguration
        Get
            Return CType(GetValue(SkinProperty), SkinConfiguration)
        End Get
        Set(value As SkinConfiguration)
            SetValue(SkinProperty, value)
        End Set
    End Property

#End Region


#Region " Init and clean-up "

    Public Sub New()
        ' The default value raises no change
        ListenToSkin(Nothing, Skin)
    End Sub

#End Region


#Region " Save and load commands "

    ''' <summary>
    ''' Save to a file, which becomes the current skin.
    ''' </summary>
    Private Sub SaveCommandExecute(param As Object)
        If SaveToFile(Skin, Window.GetWindow(Me)) Then
            SetDefaultSkinCommand.RaiseCanExecuteChanged()
        End If
    End Sub


    ''' <summary>
    ''' Load from a file, once the handlers of <see cref="SkinReplacing"/> let it go on.
    ''' </summary>
    Private Sub LoadCommandExecute(param As Object)
        If Not ConfirmReplace() Then Return

        Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
            .DefaultExt = SkinDefaultExtension,
            .Filter = SkinExtensionFilter,
            .CheckPathExists = True,
            .CheckFileExists = True
        }

        ' Show open file dialog box 
        Dim result? As Boolean = dlg.ShowDialog()

        ' Process open file dialog box results 
        If result <> True Then Return

        Try
            InterfaceMapper.GetImplementation(Of IConfiguration).CurrentSkinPath = dlg.FileName
            mLastSkinFile = dlg.FileName
            SetDefaultSkinCommand.RaiseCanExecuteChanged()

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog).LogFileError(ex.Message)
        End Try
    End Sub


    ''' <summary>
    ''' Check whether there is a skin file or an edit to replace by the default skin.
    ''' </summary>
    Private Function SetDefaultCommandCanExecute(param As Object) As Boolean
        ' Protection for design mode
        Dim conf = InterfaceMapper.GetImplementation(Of IConfiguration)(True)
        If conf Is Nothing Then Return False

        Return CanSetDefaultSkin(conf.CurrentSkinPath, If(Skin?.HasUnsavedChanges, False))
    End Function


    ''' <summary>
    ''' Clear the skin setting, which loads the default skin, once the handlers of <see cref="SkinReplacing"/> let it go on.
    ''' </summary>
    Private Sub SetDefaultCommandExecute(param As Object)
        If Not ConfirmReplace() Then Return

        mLastSkinFile = String.Empty
        InterfaceMapper.GetImplementation(Of IConfiguration).CurrentSkinPath = String.Empty
        SetDefaultSkinCommand.RaiseCanExecuteChanged()
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' The skin was edited, loaded or saved: "Set default skin" may have become possible or impossible.
    ''' </summary>
    Private Sub SkinUnsavedChangesHandler(sender As Object, args As PropertyChangedEventArgs)
        SetDefaultSkinCommand.RaiseCanExecuteChanged()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Whether "Set default skin" has something to replace: a skin file, or edits of the default skin.
    ''' </summary>
    Public Shared Function CanSetDefaultSkin(currentSkinPath As String, hasUnsavedChanges As Boolean) As Boolean
        Return Not String.IsNullOrEmpty(currentSkinPath) OrElse hasUnsavedChanges
    End Function


    ''' <summary>
    ''' Ask for a file, save <paramref name="skin"/> to it and make that file the current skin.
    ''' </summary>
    ''' <param name="owner">Owner of the file dialog; Nothing for the active window.</param>
    ''' <returns>False when the dialog was cancelled or the file could not be written.</returns>
    Public Shared Function SaveToFile(skin As SkinConfiguration, owner As Window) As Boolean
        Dim dlg As New Microsoft.Win32.SaveFileDialog() With {
            .DefaultExt = SkinDefaultExtension,
            .Filter = SkinExtensionFilter,
            .CheckPathExists = True,
            .CheckFileExists = False,
            .OverwritePrompt = True
        }

        SuggestFile(dlg, GetSuggestedSkinFile(mLastSkinFile,
            InterfaceMapper.GetImplementation(Of IConfiguration)(True)?.CurrentSkinPath,
            AppDomain.CurrentDomain.BaseDirectory,
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)))

        Dim result? As Boolean = If(owner Is Nothing, dlg.ShowDialog(), dlg.ShowDialog(owner))
        If result <> True Then Return False

        Try
            Using fstr = File.Create(dlg.FileName)
                skin.Save(fstr)
            End Using

            mLastSkinFile = dlg.FileName
            InterfaceMapper.GetImplementation(Of IConfiguration).CurrentSkinPath = dlg.FileName
            Return True

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog).LogFileError(ex.Message)
            Return False
        End Try
    End Function


    ''' <summary>
    ''' The skin file the save dialog suggests: the one loaded or saved last in this session, else the current skin's
    ''' file. A file in the application's folder (a skin installed with the player) is suggested under its name in
    ''' <paramref name="userFolder"/>, so that it is not replaced by mistake.
    ''' </summary>
    ''' <returns>Nothing when there is none (the default skin).</returns>
    Public Shared Function GetSuggestedSkinFile(lastFile As String, currentSkinPath As String, appFolder As String,
                                                userFolder As String) As String
        Dim file = If(lastFile, currentSkinPath)
        If String.IsNullOrWhiteSpace(file) Then Return Nothing
        If Not IsInFolder(file, appFolder) Then Return file

        Return Path.Combine(If(userFolder, String.Empty), Path.GetFileName(file))
    End Function


    ''' <summary>
    ''' Fill in the name of <paramref name="file"/> and open the dialog in its folder, if that folder exists.
    ''' </summary>
    Public Shared Sub SuggestFile(dlg As Microsoft.Win32.FileDialog, file As String)
        If String.IsNullOrWhiteSpace(file) OrElse file.IndexOfAny(Path.GetInvalidPathChars()) >= 0 Then Return

        dlg.FileName = Path.GetFileName(file)
        Dim folder = Path.GetDirectoryName(file)

        If Not String.IsNullOrEmpty(folder) AndAlso Directory.Exists(folder) Then
            dlg.InitialDirectory = folder
        End If
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Whether <paramref name="file"/> lies in <paramref name="folder"/> or below it.
    ''' </summary>
    Private Shared Function IsInFolder(file As String, folder As String) As Boolean
        If String.IsNullOrWhiteSpace(folder) Then Return False

        Try
            Dim root = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) &
                Path.DirectorySeparatorChar

            Return Path.GetFullPath(file).StartsWith(root, StringComparison.OrdinalIgnoreCase)

        Catch ex As Exception When TypeOf ex Is ArgumentException OrElse TypeOf ex Is NotSupportedException OrElse
                                   TypeOf ex Is PathTooLongException
            Return False
        End Try
    End Function


    ''' <summary>
    ''' Follow <see cref="SkinConfiguration.HasUnsavedChanges"/> of <paramref name="newSkin"/> instead of
    ''' <paramref name="oldSkin"/>; weakly, since the skin outlives the editor.
    ''' </summary>
    Private Sub ListenToSkin(oldSkin As SkinConfiguration, newSkin As SkinConfiguration)
        If oldSkin IsNot Nothing Then
            PropertyChangedEventManager.RemoveHandler(oldSkin, AddressOf SkinUnsavedChangesHandler, NameOf(SkinConfiguration.HasUnsavedChanges))
        End If

        If newSkin IsNot Nothing Then
            PropertyChangedEventManager.AddHandler(newSkin, AddressOf SkinUnsavedChangesHandler, NameOf(SkinConfiguration.HasUnsavedChanges))
        End If

        SetDefaultSkinCommand.RaiseCanExecuteChanged()
    End Sub


    ''' <summary>
    ''' Raise <see cref="SkinReplacing"/>.
    ''' </summary>
    ''' <returns>False when a handler cancelled the replacement.</returns>
    Private Function ConfirmReplace() As Boolean
        Dim args As New CancelEventArgs()
        RaiseEvent SkinReplacing(Me, args)

        Return Not args.Cancel
    End Function

#End Region

End Class
