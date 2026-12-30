Imports System.Collections.Concurrent
Imports System.IO
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Threading.Tasks


''' <summary>
''' The last write time of a file, as <see cref="File.GetLastWriteTime"/> gives it, without holding the caller for an
''' unreachable place: a network path is asked on a pool thread and waited for no longer than a time-out, and a place (the
''' root of a path: a share or a drive) that did not answer or failed is not asked again until it is forgotten.
''' </summary>
''' <remarks>
''' Any thread. A missing file gives the time of a missing file (1601), as <see cref="File.GetLastWriteTime"/> does; no
''' permission and a path too long throw as there. A playlist load forgets all places first, so a share that is back is
''' found again.
''' </remarks>
Public NotInheritable Class FileTimestampCheck

#Region " Fields "

    Private ReadOnly mGetTime As Func(Of String, Date)


    Private ReadOnly mTimeout As TimeSpan


    Private ReadOnly mIsNetworkPath As Func(Of String, Boolean)


    ''' <summary>
    ''' The roots of the places that did not answer or failed.
    ''' </summary>
    Private ReadOnly mUnreachable As New ConcurrentDictionary(Of String, Boolean)(StringComparer.OrdinalIgnoreCase)

#End Region


#Region " Properties "

    ''' <summary>
    ''' The check of the disk: a network path is waited for 5 s.
    ''' </summary>
    ''' <remarks>Tests replace it and put it back.</remarks>
    Public Shared Property [Default] As New FileTimestampCheck(
        AddressOf File.GetLastWriteTime, TimeSpan.FromSeconds(5), AddressOf IsNetworkPath)

#End Region


#Region " Init and clean-up "

    ''' <param name="getTime">The last write time of the file at the path; may block or throw</param>
    ''' <param name="timeout">How long a caller waits for the answer for a network path</param>
    ''' <param name="isNetworkPath">Whether the path is on the network (only those are waited for on a pool thread)</param>
    Public Sub New(getTime As Func(Of String, Date), timeout As TimeSpan, isNetworkPath As Func(Of String, Boolean))
        mGetTime = getTime
        mTimeout = timeout
        mIsNetworkPath = isNetworkPath
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The last write time of the file.
    ''' </summary>
    ''' <returns>
    ''' Nothing when its place did not answer in time or failed (a network path not found, a device not ready), now or
    ''' since it was last forgotten
    ''' </returns>
    Public Function GetLastWriteTime(path As String) As Date?
        Dim root = GetRoot(path)
        If root IsNot Nothing AndAlso mUnreachable.ContainsKey(root) Then Return Nothing

        Try
            If Not mIsNetworkPath(path) Then Return mGetTime(path)

            Dim check = Task.Run(Function() mGetTime(path))

            ' Not Task.Wait: on the UI thread (STA) it would pump COM and UI Automation calls into a playlist load
            If Not SpinWait.SpinUntil(Function() check.IsCompleted, mTimeout) Then
                ' A failure that comes later is observed here
                check.ContinueWith(Function(t) t.Exception, TaskContinuationOptions.OnlyOnFaulted)
                Remember(root)
                Return Nothing
            End If

            Return check.Result

        Catch ex As AggregateException When IsUnreachableFailure(ex.InnerException)
            Remember(root)
            Return Nothing

        Catch ex As AggregateException
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw()
            Throw

        Catch ex As IOException When IsUnreachableFailure(ex)
            Remember(root)
            Return Nothing
        End Try
    End Function


    ''' <summary>
    ''' Ask every place again.
    ''' </summary>
    Public Sub Forget()
        mUnreachable.Clear()
    End Sub


    ''' <summary>
    ''' Ask the place of the path again (a file of it was just chosen).
    ''' </summary>
    Public Sub Forget(path As String)
        Dim root = GetRoot(path)
        If root Is Nothing Then Return

        Dim removed As Boolean
        mUnreachable.TryRemove(root, removed)
    End Sub


    ''' <summary>
    ''' The root of the path: "\\server\share" or "C:\"; Nothing for a relative or invalid path.
    ''' </summary>
    Public Shared Function GetRoot(path As String) As String
        If String.IsNullOrWhiteSpace(path) Then Return Nothing

        Try
            Dim root = IO.Path.GetPathRoot(path)
            Return If(String.IsNullOrEmpty(root), Nothing, root)
        Catch ex As ArgumentException
            Return Nothing
        End Try
    End Function


    ''' <summary>
    ''' Whether the path is a UNC path or on a network drive.
    ''' </summary>
    Public Shared Function IsNetworkPath(path As String) As Boolean
        Dim root = GetRoot(path)
        If root Is Nothing Then Return False
        If root.StartsWith("\\", StringComparison.Ordinal) Then Return True

        Try
            Return New DriveInfo(root).DriveType = DriveType.Network
        Catch ex As ArgumentException
            Return False
        End Try
    End Function

#End Region


#Region " Utility "

    Private Sub Remember(root As String)
        If root Is Nothing Then Return

        mUnreachable(root) = True
    End Sub


    ''' <summary>
    ''' Whether the failure says the place cannot be reached (any I/O error but a path too long).
    ''' </summary>
    Private Shared Function IsUnreachableFailure(ex As Exception) As Boolean
        Return TypeOf ex Is IOException AndAlso Not TypeOf ex Is PathTooLongException
    End Function

#End Region

End Class
