Imports System.IO


Public Class FileUtility

	''' <summary>
	''' Convert relative path to absolute.
	''' Also check the last modification timestamp.
	''' </summary>
	''' <param name="relPath">File name and relative path (e.g. "..\mp3\audio.mp3")</param>
	''' <param name="rootPath">
	''' Root path (where the playlist file resides; e.g. "C:\Playlists\Perf\Player"); empty for a file just chosen: an
	''' absolute path then gets its date, a relative one is returned as it is
	''' </param>
	''' <param name="modifDate">OUT. Last modification date. If file not found, set to '12:00 midnight, January 1, 1601 A.D. (C.E.) Coordinated Universal Time (UTC), adjusted to local time.'</param>
	''' <param name="isReachable">
	''' OUT. False when the file's place did not answer or failed (<see cref="FileTimestampCheck"/>); the date is then
	''' not set.
	''' </param>
	''' <returns>Absolute path (e.g. "C:\Playlists\Perf\mp3\audio.mp3")</returns>
	''' <remarks>
	''' A file saved by an older version as a URI ("file://server/share/a.mp3", "file:///E:/a.mp3") gives its path.
	''' </remarks>
	Public Shared Function RelPathToAbsolute(
		relPath As String, rootPath As String, ByRef modifDate As DateTime, ByRef isReachable As Boolean
	) As String
		isReachable = True
		If String.IsNullOrWhiteSpace(relPath) Then Return String.Empty
		If String.IsNullOrEmpty(rootPath) AndAlso Not Path.IsPathRooted(relPath) Then Return relPath

		Dim savedUri As Uri = Nothing

		If relPath.StartsWith("file:", StringComparison.OrdinalIgnoreCase) AndAlso
			Uri.TryCreate(relPath, UriKind.Absolute, savedUri) AndAlso savedUri.IsFile Then
			relPath = savedUri.LocalPath
		End If

		Dim absPath = Path.GetFullPath(Path.Combine(If(rootPath, String.Empty), relPath))

		Try
			Dim time = FileTimestampCheck.Default.GetLastWriteTime(absPath)
			isReachable = time.HasValue

			If isReachable Then
				modifDate = time.Value
			End If

		Catch ex As UnauthorizedAccessException
			InterfaceMapper.GetImplementation(Of IMessageLog)().LogFileError(
				"No permission to open '{0}': {1}", absPath, ex.Message)

		Catch ex As PathTooLongException
			InterfaceMapper.GetImplementation(Of IMessageLog)().LogFileError(
				"Path too long (max 260 chars): '{0}'", absPath)
		End Try

		Return absPath
	End Function


	''' <summary>
	''' Convert absolute path to relative (relative to rootPath).
	''' </summary>
	''' <remarks>
	''' A file the root reaches by no relative path (another share) stays its absolute path (a URI would not load); one
	''' on another drive is saved as "E:/a.mp3".
	''' </remarks>
	Public Shared Function AbsPathToRelative(absPath As String, rootPath As String) As String
		Static ds As String = Path.DirectorySeparatorChar

		If String.IsNullOrWhiteSpace(absPath) Then Return String.Empty

		If Not rootPath.EndsWith(ds) Then rootPath = rootPath & ds
		Dim uriRoot As New Uri(rootPath)
		Dim uriFile As New Uri(absPath)
		Dim relativeUri = uriRoot.MakeRelativeUri(uriFile)
		If relativeUri.IsAbsoluteUri Then Return absPath

		Return Uri.UnescapeDataString(relativeUri.ToString())
	End Function

End Class
