Imports System.Threading
Imports AudioChannelLibrary
Imports Common


''' <summary>
''' Reads the sample rate and the channel count of the files of file actions, one file at a time on a thread of its own,
''' and gives each action the format of its file.
''' </summary>
''' <remarks>
''' The result is applied on the synchronization context of the request (the UI thread), or at once without one; a
''' result for a file the action no longer plays is dropped. The files are read by the registered
''' <see cref="IInputStreamProvider"/> (their headers, not into the cache).
''' </remarks>
Friend NotInheritable Class AudioFileFormatProbe

#Region " Helper class ProbeRequest "

    ''' <summary>
    ''' One request: the action, the file it had when asked, where to apply the result.
    ''' </summary>
    Private NotInheritable Class ProbeRequest

        Public ReadOnly Property Action As PlayerActionFile


        Public ReadOnly Property FileName As String


        Public ReadOnly Property Context As SynchronizationContext


        Public Sub New(action As PlayerActionFile, fileName As String, context As SynchronizationContext)
            Me.Action = action
            Me.FileName = fileName
            Me.Context = context
        End Sub

    End Class

#End Region


#Region " Fields "

    ''' <summary>
    ''' The thread that reads the files, started with the first request.
    ''' </summary>
    Private Shared ReadOnly sWorker As New Lazy(Of BackgroundWorkerPool(Of ProbeRequest))(
        Function() New BackgroundWorkerPool(Of ProbeRequest)(1, AddressOf Probe))

#End Region


#Region " Init and clean-up "

    Private Sub New()
        ' Shared members only
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Read the format of the action's file in the background.
    ''' </summary>
    ''' <remarks>
    ''' Any thread; the result comes on the synchronization context current here. A request for the same action and
    ''' file that waits or runs already is not queued again.
    ''' </remarks>
    Public Shared Sub Request(action As PlayerActionFile)
        Dim fileName = action?.AbsFileToPlay
        If String.IsNullOrEmpty(fileName) Then Return

        sWorker.Value.QueueWorkItem(
            New ProbeRequest(action, fileName, SynchronizationContext.Current),
            Function(r) r.Action Is action AndAlso String.Equals(r.FileName, fileName, StringComparison.OrdinalIgnoreCase))
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Read one file's format and give it to the action.
    ''' </summary>
    ''' <remarks>The worker's thread.</remarks>
    Private Shared Sub Probe(request As ProbeRequest, token As CancellationToken)
        Dim provider = InterfaceMapper.GetImplementation(Of IInputStreamProvider)(True)
        If provider Is Nothing Then Return

        Dim format = provider.ReadFormat(request.FileName)
        If format Is Nothing Then Return

        If request.Context Is Nothing Then
            request.Action.SetFileFormat(request.FileName, format)
        Else
            request.Context.Post(Sub(state) request.Action.SetFileFormat(request.FileName, format), Nothing)
        End If
    End Sub

#End Region

End Class
