Imports System.Collections.Concurrent
Imports System.IO
Imports System.Threading.Tasks


''' <summary>
''' Whether a file exists, asked on a pool thread and waited for no longer than a time-out: an unreachable network
''' path answers "not known" instead of holding the caller.
''' </summary>
''' <remarks>
''' Any thread. One check per path runs at a time: a caller that comes while a check of the same path is still
''' running waits for that one, so a path that never answers holds one pool thread, not one per call. Nothing is
''' cached: a check that has ended is forgotten, the next call asks again.
''' </remarks>
Public NotInheritable Class BoundedFileCheck

#Region " Fields "

    Private ReadOnly mCheck As Func(Of String, Boolean)


    Private ReadOnly mTimeout As TimeSpan


    ''' <summary>
    ''' The checks still running, by path.
    ''' </summary>
    Private ReadOnly mRunning As New ConcurrentDictionary(Of String, Task(Of Boolean))(StringComparer.OrdinalIgnoreCase)

#End Region


#Region " Properties "

    ''' <summary>
    ''' The check of the disk (<see cref="File.Exists"/>), waited for 250 ms.
    ''' </summary>
    Public Shared ReadOnly Property [Default] As New BoundedFileCheck(AddressOf File.Exists, TimeSpan.FromMilliseconds(250))

#End Region


#Region " Init and clean-up "

    ''' <param name="check">Whether the file at the path exists; may block</param>
    ''' <param name="timeout">How long a caller waits for the answer</param>
    Public Sub New(check As Func(Of String, Boolean), timeout As TimeSpan)
        mCheck = check
        mTimeout = timeout
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Whether the file exists.
    ''' </summary>
    ''' <returns>
    ''' Nothing when the answer did not come within the time-out (the path is not reachable); False for no path
    ''' </returns>
    Public Function Exists(path As String) As Boolean?
        If String.IsNullOrEmpty(path) Then Return False

        Dim check = mRunning.GetOrAdd(path, AddressOf StartCheck)

        Try
            If Not check.Wait(mTimeout) Then Return Nothing
        Catch ex As AggregateException
            Forget(path, check)
            Return False
        End Try

        Forget(path, check)

        Return check.Result
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Start a check of the path on a pool thread; it forgets itself when it has ended.
    ''' </summary>
    Private Function StartCheck(path As String) As Task(Of Boolean)
        Dim check = Task.Run(Function() mCheck(path))
        check.ContinueWith(Sub(t) Forget(path, t))

        Return check
    End Function


    ''' <summary>
    ''' Take an ended check out of the running ones, unless a newer check of the path has taken its place.
    ''' </summary>
    Private Sub Forget(path As String, check As Task(Of Boolean))
        DirectCast(mRunning, ICollection(Of KeyValuePair(Of String, Task(Of Boolean)))).Remove(
            New KeyValuePair(Of String, Task(Of Boolean))(path, check))
    End Sub

#End Region

End Class
