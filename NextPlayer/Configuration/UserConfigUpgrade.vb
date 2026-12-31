Imports System.IO
Imports Common
Imports Serilog


''' <summary>
''' Takes a section of <c>user.config</c> over from the file of an older version of the player: <c>My.Settings.Upgrade</c>
''' carries only the settings of its own section.
''' </summary>
''' <remarks>
''' The files are <c>&lt;company&gt;\&lt;exe&gt;_Url_&lt;hash of the exe path&gt;\&lt;version&gt;\user.config</c> under the
''' local application data; the older file is the one of the newest version folder below the current version, the one
''' <c>Upgrade</c> reads.
''' </remarks>
Public NotInheritable Class UserConfigUpgrade

#Region " Properties "

    Private Shared ReadOnly Property Logger As ILogger
        Get
            Return InterfaceMapper.GetImplementation(Of ILogger)(True)
        End Get
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' Copy the section from the older version's file into the current one, unless the current one has it already.
    ''' </summary>
    ''' <param name="currentPath">The <c>user.config</c> of this version; it is created when missing</param>
    ''' <param name="sectionName">The name of the section's element</param>
    ''' <param name="validate">Throws when this version cannot load the section's XML</param>
    ''' <returns>Whether the section was copied. A failure is logged as a warning, never thrown.</returns>
    Public Shared Function CarrySection(currentPath As String, sectionName As String, validate As Action(Of String)) As Boolean
        Try
            Dim previousPath = FindPreviousConfigFile(currentPath)

            If previousPath Is Nothing Then
                Logger?.Warning("User settings: no older version beside '{File}', {Section} starts with the defaults.",
                                currentPath, sectionName)
                Return False
            End If

            Return CopySection(previousPath, currentPath, sectionName, validate)

        Catch ex As Exception
            Logger?.Warning(ex, "User settings: {Section} could not be taken over from an older version, it starts with the defaults.",
                            sectionName)
            Return False
        End Try
    End Function


    ''' <summary>
    ''' The <c>user.config</c> of the newest version folder older than the one of <paramref name="currentPath"/>;
    ''' Nothing when there is none or that folder has no such file.
    ''' </summary>
    Public Shared Function FindPreviousConfigFile(currentPath As String) As String
        Dim versionFolder = Path.GetDirectoryName(currentPath)
        Dim currentVersion = ParseVersion(Path.GetFileName(versionFolder))
        Dim appFolder = Path.GetDirectoryName(versionFolder)

        If currentVersion Is Nothing OrElse Not Directory.Exists(appFolder) Then Return Nothing

        Dim previous = Directory.GetDirectories(appFolder).
            Select(Function(folder) New With {.Folder = folder, .Version = ParseVersion(Path.GetFileName(folder))}).
            Where(Function(candidate) candidate.Version IsNot Nothing AndAlso candidate.Version < currentVersion).
            OrderByDescending(Function(candidate) candidate.Version).
            FirstOrDefault()

        If previous Is Nothing Then Return Nothing

        Dim previousPath = Path.Combine(previous.Folder, Path.GetFileName(currentPath))

        Return If(File.Exists(previousPath), previousPath, Nothing)
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Copy the section from <paramref name="previousPath"/> into <paramref name="currentPath"/>, unless the current
    ''' file has it already or the older one has none.
    ''' </summary>
    ''' <remarks>Throws when a file cannot be read or written, or when <paramref name="validate"/> throws.</remarks>
    Private Shared Function CopySection(previousPath As String, currentPath As String, sectionName As String,
                                        validate As Action(Of String)) As Boolean
        Dim current = If(File.Exists(currentPath), XDocument.Load(currentPath), New XDocument(New XElement("configuration")))

        If current.Root.Element(sectionName) IsNot Nothing Then Return False

        Dim section = XDocument.Load(previousPath).Root?.Element(sectionName)

        If section Is Nothing Then
            Logger?.Warning("User settings: '{File}' has no {Section}, it starts with the defaults.", previousPath, sectionName)
            Return False
        End If

        validate?.Invoke(section.ToString())
        current.Root.AddFirst(New XElement(section))
        Directory.CreateDirectory(Path.GetDirectoryName(currentPath))
        current.Save(currentPath)
        Logger?.Information("User settings: {Section} taken over from '{File}'.", sectionName, previousPath)

        Return True
    End Function


    ''' <summary>
    ''' The version a folder is named after; Nothing for any other folder.
    ''' </summary>
    Private Shared Function ParseVersion(folderName As String) As Version
        Dim result As Version = Nothing

        Return If(Version.TryParse(folderName, result), result, Nothing)
    End Function

#End Region

End Class
