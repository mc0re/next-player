Imports System.IO
Imports Common


Public Class SkinEditorControl
    Inherits Control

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
        New PropertyMetadata(InterfaceMapper.GetImplementation(Of IConfiguration)(True)?.Skin))


    Public Property Skin As SkinConfiguration
        Get
            Return CType(GetValue(SkinProperty), SkinConfiguration)
        End Get
        Set(value As SkinConfiguration)
            SetValue(SkinProperty, value)
        End Set
    End Property

#End Region


#Region " Save and load commands "

    ''' <summary>
    ''' Save to a file.
    ''' </summary>
    Private Sub SaveCommandExecute(param As Object)
        Dim dlg As New Microsoft.Win32.SaveFileDialog() With {
            .DefaultExt = SkinDefaultExtension,
            .Filter = SkinExtensionFilter,
            .CheckPathExists = True,
            .CheckFileExists = False,
            .OverwritePrompt = True
        }

        SuggestFile(dlg, GetSuggestedSkinFile(mLastSkinFile,
            InterfaceMapper.GetImplementation(Of IConfiguration)(True)?.CurrentSkinPath))

        ' Show open file dialog box 
        Dim result? As Boolean = dlg.ShowDialog()

        ' Process open file dialog box results 
        If result <> True Then Return

        Try
            Using fstr = File.Create(dlg.FileName)
                Skin.Save(fstr)
            End Using

            mLastSkinFile = dlg.FileName

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog).LogFileError(ex.Message)
        End Try
    End Sub


    ''' <summary>
    ''' Load from a file.
    ''' </summary>
    Private Sub LoadCommandExecute(param As Object)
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
    ''' Check whether there is a skin to delete.
    ''' </summary>
    Private Function SetDefaultCommandCanExecute(param As Object) As Boolean
        ' Protection for design mode
        Dim conf = InterfaceMapper.GetImplementation(Of IConfiguration)(True)
        Return If(conf Is Nothing, False, Not String.IsNullOrEmpty(conf.CurrentSkinPath))
    End Function


    ''' <summary>
    ''' Clear skin setting, thereby setting default skin.
    ''' </summary>
    Private Sub SetDefaultCommandExecute(param As Object)
        mLastSkinFile = String.Empty
        InterfaceMapper.GetImplementation(Of IConfiguration).CurrentSkinPath = String.Empty
        SetDefaultSkinCommand.RaiseCanExecuteChanged()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The skin file the save dialog suggests: the one loaded or saved last in this session, else the current skin's file.
    ''' </summary>
    ''' <returns>Nothing when there is none (the default skin).</returns>
    Public Shared Function GetSuggestedSkinFile(lastFile As String, currentSkinPath As String) As String
        Dim file = If(lastFile, currentSkinPath)

        Return If(String.IsNullOrWhiteSpace(file), Nothing, file)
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

End Class
