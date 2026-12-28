Imports System.IO
Imports Common


''' <summary>
''' The unexpected errors of a session: the first occurrence of an error is reported, its repeats are only counted.
''' </summary>
''' <remarks>
''' Thread-safe: dispatcher errors come on the UI thread, unobserved task errors on the finalizer thread, the failures
''' the workers report (<see cref="IUnexpectedErrorReport"/>) on their own threads.
''' </remarks>
Public Class UnexpectedErrorLog

#Region " Constants "

    ''' <summary>
    ''' The most errors the closing text names.
    ''' </summary>
    Public Const MaxListedErrors = 5


    ''' <summary>
    ''' The longest error message shown to the user, in characters.
    ''' </summary>
    Public Const MaxMessageLength = 150

#End Region


#Region " Fields "

    Private ReadOnly mLock As New Object()


    ''' <summary>
    ''' The keys of the errors in the order of their first occurrence.
    ''' </summary>
    Private ReadOnly mKeys As New List(Of String)()


    ''' <summary>
    ''' The first occurrence of each error, by key.
    ''' </summary>
    Private ReadOnly mFirstErrors As New Dictionary(Of String, Exception)()


    ''' <summary>
    ''' How often each error occurred, by key.
    ''' </summary>
    Private ReadOnly mCounts As New Dictionary(Of String, Integer)()


    ''' <summary>
    ''' The site key (see <see cref="GetSiteKey"/>) and the key of the error added last.
    ''' </summary>
    Private mLastSiteKey, mLastKey As String

#End Region


#Region " Properties "

    ''' <summary>
    ''' The number of different errors.
    ''' </summary>
    Public ReadOnly Property DistinctCount As Integer
        Get
            SyncLock mLock
                Return mKeys.Count
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' The number of errors, repeats included.
    ''' </summary>
    Public ReadOnly Property TotalCount As Integer
        Get
            SyncLock mLock
                Return mCounts.Values.Sum()
            End SyncLock
        End Get
    End Property


    ''' <summary>
    ''' Whether any error occurred.
    ''' </summary>
    Public ReadOnly Property HasErrors As Boolean
        Get
            Return DistinctCount > 0
        End Get
    End Property

#End Region


#Region " API "

    ''' <summary>
    ''' Count an error; True when it is the first of its kind (see <see cref="GetKey"/>).
    ''' </summary>
    ''' <remarks>
    ''' A storm of repeats stays cheap: an error thrown at the same site as the one added last (see
    ''' <see cref="GetSiteKey"/>) is counted as a repeat of it without building its key, even when it came from other
    ''' callers.
    ''' </remarks>
    Public Function Add(ex As Exception) As Boolean
        If ex Is Nothing Then Throw New ArgumentNullException(NameOf(ex))

        Dim siteKey = GetSiteKey(ex)

        SyncLock mLock
            If siteKey = mLastSiteKey Then
                mCounts(mLastKey) += 1
                Return False
            End If
        End SyncLock

        Dim key = GetKey(ex)

        SyncLock mLock
            mLastSiteKey = siteKey
            mLastKey = key

            Dim count As Integer
            If mCounts.TryGetValue(key, count) Then
                mCounts(key) = count + 1
                Return False
            End If

            mKeys.Add(key)
            mFirstErrors.Add(key, ex)
            mCounts.Add(key, 1)
            Return True
        End SyncLock
    End Function


    ''' <summary>
    ''' The text of the message box shown when the player closes after errors.
    ''' </summary>
    ''' <param name="logFile">The log file to name, see <see cref="FindLogFile"/>.</param>
    Public Function GetClosingText(logFile As String) As String
        Dim entries = GetEntries()
        Dim total = entries.Sum(Function(en) en.Count)

        Dim header As String
        If entries.Count = 1 Then
            header = If(total = 1,
                        "An unexpected error occurred during this session.",
                        $"An unexpected error occurred {total} times during this session.")
        Else
            header = $"{entries.Count} unexpected errors occurred during this session, {total} times in all."
        End If

        Dim lines As New List(Of String) From {header & " The player kept running.", String.Empty}
        lines.AddRange(entries.Take(MaxListedErrors).Select(
            Function(en) "- " & GetShortMessage(en.First) & If(en.Count > 1, $" ({en.Count} times)", String.Empty)))

        If entries.Count > MaxListedErrors Then
            lines.Add($"- and {entries.Count - MaxListedErrors} more")
        End If

        lines.Add(String.Empty)
        lines.Add("Details are in the log:")
        lines.Add(logFile)
        Return String.Join(Environment.NewLine, lines)
    End Function


    ''' <summary>
    ''' The text of the message box shown when the player cannot start.
    ''' </summary>
    ''' <param name="logFile">The log file to name, see <see cref="FindLogFile"/>.</param>
    Public Shared Function GetStartupFailureText(ex As Exception, logFile As String) As String
        Return String.Join(Environment.NewLine,
                           $"The player could not start: {GetShortMessage(ex)}.",
                           String.Empty,
                           "Details are in the log:",
                           logFile)
    End Function


    ''' <summary>
    ''' One line per error for the log: count, exception type and message.
    ''' </summary>
    Public Function GetSummary() As String
        Return String.Join("; ", GetEntries().Select(
            Function(en) $"{en.Count} x {en.First.GetBaseException().GetType().FullName}: {GetShortMessage(en.First)}"))
    End Function


    ''' <summary>
    ''' What makes two errors the same: type and stack trace of each exception in the chain of inner exceptions
    ''' (the message where an exception was never thrown). Messages are left out, since they may carry changing values.
    ''' </summary>
    Public Shared Function GetKey(ex As Exception) As String
        Dim parts As New List(Of String)()
        Dim current = ex

        While current IsNot Nothing
            parts.Add(current.GetType().FullName)
            parts.Add(If(String.IsNullOrEmpty(current.StackTrace), current.Message, current.StackTrace))
            current = current.InnerException
        End While

        Return String.Join(vbLf, parts)
    End Function


    ''' <summary>
    ''' Where an error was thrown: type and throwing method of each exception in the chain of inner exceptions (the
    ''' message where an exception was never thrown). About ten times cheaper than <see cref="GetKey"/>.
    ''' </summary>
    Public Shared Function GetSiteKey(ex As Exception) As String
        Dim parts As New List(Of String)()
        Dim current = ex

        While current IsNot Nothing
            Dim site = current.TargetSite
            parts.Add(current.GetType().FullName)
            parts.Add(If(site Is Nothing, current.Message, $"{site.DeclaringType?.FullName}.{site.Name}#{site.MetadataToken}"))
            current = current.InnerException
        End While

        Return String.Join(vbLf, parts)
    End Function


    ''' <summary>
    ''' Whether the error or one of its inner errors must end the process
    ''' (see <see cref="RepeatedErrorFilter.IsFatal"/>).
    ''' </summary>
    Public Shared Function IsFatal(ex As Exception) As Boolean
        Return RepeatedErrorFilter.IsFatal(ex)
    End Function


    ''' <summary>
    ''' The line shown in the message list for the first occurrence of an error.
    ''' </summary>
    Public Shared Function GetMessageLine(ex As Exception) As String
        Return $"Unexpected error: {GetShortMessage(ex)}. See the log."
    End Function


    ''' <summary>
    ''' The message of the innermost exception: its first line, without the final full stop, shortened to
    ''' <see cref="MaxMessageLength"/>; the type name when there is no message.
    ''' </summary>
    Public Shared Function GetShortMessage(ex As Exception) As String
        Dim root = ex.GetBaseException()
        Dim firstLine = If(root.Message, String.Empty).
            Split({vbCr(0), vbLf(0)}, StringSplitOptions.RemoveEmptyEntries).
            Select(Function(ln) ln.Trim()).
            FirstOrDefault(Function(ln) ln.Length > 0)

        Dim text = If(firstLine, root.GetType().Name).TrimEnd("."c)
        If text.Length > MaxMessageLength Then
            text = text.Substring(0, MaxMessageLength - 3).TrimEnd() & "..."
        End If

        Return text
    End Function


    ''' <summary>
    ''' The file the log is written to now: the newest of the configured file and its rolled successors
    ''' (<c>NextPlayer_001.log</c>, ...), or the configured path when none can be found.
    ''' </summary>
    Public Shared Function FindLogFile(configuredPath As String) As String
        If String.IsNullOrWhiteSpace(configuredPath) Then Return configuredPath

        Try
            Dim folder As New DirectoryInfo(Path.GetDirectoryName(configuredPath))
            Dim pattern = Path.GetFileNameWithoutExtension(configuredPath) & "*" & Path.GetExtension(configuredPath)
            Dim newest = folder.GetFiles(pattern).OrderByDescending(Function(fi) fi.LastWriteTimeUtc).FirstOrDefault()
            Return If(newest?.FullName, configuredPath)

        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse
                                   TypeOf ex Is ArgumentException OrElse TypeOf ex Is NotSupportedException
            Return configuredPath
        End Try
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' The errors in the order of their first occurrence, with their counts.
    ''' </summary>
    Private Function GetEntries() As List(Of (First As Exception, Count As Integer))
        SyncLock mLock
            Return mKeys.Select(Function(key) (mFirstErrors(key), mCounts(key))).ToList()
        End SyncLock
    End Function

#End Region

End Class
