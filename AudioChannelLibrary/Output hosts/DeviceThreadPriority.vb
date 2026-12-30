Imports System.Runtime.InteropServices
Imports System.Threading
Imports NAudio.Wave


''' <summary>
''' What a device player reads: the mixer, on a thread raised at its first read to the MMCSS task "Pro Audio" (or to
''' <see cref="ThreadPriority.Highest"/> where MMCSS refuses), so the device is fed in time on a busy computer.
''' </summary>
''' <remarks>
''' The reads come on the device's thread: Wave Out's is a thread pool thread, DirectSound and WASAPI have one of NAudio's
''' own, ASIO calls on its driver's thread. A thread found at <see cref="ThreadPriority.Highest"/> or above (a driver's,
''' or one MMCSS registered already) is left alone. <see cref="Restore"/> gives every raised thread its priority back.
''' </remarks>
Friend NotInheritable Class DeviceThreadPriority
    Implements IWaveProvider

#Region " Constants "

    ''' <summary>
    ''' The MMCSS task of the device threads.
    ''' </summary>
    Friend Const TaskName As String = "Pro Audio"


    Private Const ThreadPriorityHighest As Integer = 2

#End Region


#Region " Fields "

    Private ReadOnly mSource As IWaveProvider


    ''' <summary>
    ''' Receives one line per raised thread; called on a pool thread.
    ''' </summary>
    Private ReadOnly mLog As Action(Of String)


    ''' <summary>
    ''' The managed id of the thread that read last; audio thread only.
    ''' </summary>
    Private mThreadId As Integer


    Private ReadOnly mRaised As New List(Of RaisedThread)()


    ''' <summary>
    ''' Guards <see cref="mRaised"/> and <see cref="mIsRestored"/>.
    ''' </summary>
    Private ReadOnly mLock As New Object()


    Private mIsRestored As Boolean

#End Region


#Region " Properties "

    ''' <summary>
    ''' What the first read of each thread found and did, in order.
    ''' </summary>
    Friend ReadOnly Property Results As New List(Of String)()


    Public ReadOnly Property WaveFormat As WaveFormat Implements IWaveProvider.WaveFormat
        Get
            Return mSource.WaveFormat
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <param name="log">Receives one line per raised thread; Nothing for none</param>
    Friend Sub New(source As IWaveProvider, Optional log As Action(Of String) = Nothing)
        mSource = source
        mLog = log
    End Sub

#End Region


#Region " IWaveProvider implementation "

    ''' <summary>
    ''' Raise a thread new to this stream, then read the source.
    ''' </summary>
    ''' <remarks>Device thread. Only the first read of a thread does more than compare its id.</remarks>
    Public Function Read(buffer As Byte(), offset As Integer, count As Integer) As Integer Implements IWaveProvider.Read
        If Thread.CurrentThread.ManagedThreadId <> mThreadId Then
            RaiseCurrent()
        End If

        Return mSource.Read(buffer, offset, count)
    End Function

#End Region


#Region " API "

    ''' <summary>
    ''' Give every raised thread its priority back; a thread that reads afterwards is not raised again.
    ''' </summary>
    ''' <remarks>Any thread; the host calls it after it released the device. MMCSS accepts the revert from another thread.</remarks>
    Friend Sub Restore()
        Dim raised As RaisedThread()

        SyncLock mLock
            mIsRestored = True
            raised = mRaised.ToArray()
            mRaised.Clear()
        End SyncLock

        For Each item In raised
            item.Restore()
        Next
    End Sub


    ''' <summary>
    ''' The Windows priority of the calling thread (<c>GetThreadPriority</c>: 2 = highest, 15 = time critical, which
    ''' MMCSS reports).
    ''' </summary>
    Friend Shared Function GetCurrentPriority() As Integer
        Return GetThreadPriority(GetCurrentThread())
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Raise the calling thread unless it runs high already, and record how.
    ''' </summary>
    ''' <remarks>Device thread, once per thread.</remarks>
    Private Sub RaiseCurrent()
        Dim current = Thread.CurrentThread
        mThreadId = current.ManagedThreadId

        Dim found = GetCurrentPriority()
        Dim kind = If(current.IsThreadPoolThread, "pool thread", "thread")
        Dim raised As RaisedThread = Nothing
        Dim result As String

        SyncLock mLock
            If mIsRestored Then Return

            If found >= ThreadPriorityHighest Then
                result = $"{kind} left at priority {found}"
            Else
                Dim taskIndex = 0
                Dim handle = AvSetMmThreadCharacteristics(TaskName, taskIndex)

                If handle <> IntPtr.Zero Then
                    raised = New RaisedThread(current, handle, current.Priority)
                    result = $"{kind} raised to MMCSS '{TaskName}' (priority {found} -> {GetCurrentPriority()})"
                Else
                    Dim errorCode = Marshal.GetLastWin32Error()
                    raised = New RaisedThread(current, IntPtr.Zero, current.Priority)
                    current.Priority = ThreadPriority.Highest
                    result = $"{kind} raised to Highest, MMCSS refused (error {errorCode})"
                End If

                mRaised.Add(raised)
            End If

            Results.Add(result)
        End SyncLock

        Dim log = mLog
        If log Is Nothing Then Return

        ThreadPool.QueueUserWorkItem(Sub(state) log(result))
    End Sub

#End Region


#Region " RaisedThread class "

    ''' <summary>
    ''' A thread raised by MMCSS (with its task handle) or by its managed priority (with the one it had).
    ''' </summary>
    Private NotInheritable Class RaisedThread

        Private ReadOnly mThread As Thread


        Private ReadOnly mHandle As IntPtr


        Private ReadOnly mPriority As ThreadPriority


        Public Sub New(thread As Thread, handle As IntPtr, priority As ThreadPriority)
            mThread = thread
            mHandle = handle
            mPriority = priority
        End Sub


        ''' <summary>
        ''' Revert the MMCSS task, or set the old priority; a thread that has ended is skipped.
        ''' </summary>
        Public Sub Restore()
            If mHandle <> IntPtr.Zero Then
                AvRevertMmThreadCharacteristics(mHandle)
                Return
            End If

            Try
                mThread.Priority = mPriority
            Catch ex As ThreadStateException
                ' Ended meanwhile
            End Try
        End Sub

    End Class

#End Region


#Region " Native methods "

    <DllImport("avrt.dll", EntryPoint:="AvSetMmThreadCharacteristicsW", CharSet:=CharSet.Unicode, SetLastError:=True)>
    Private Shared Function AvSetMmThreadCharacteristics(taskName As String, ByRef taskIndex As Integer) As IntPtr
    End Function


    <DllImport("avrt.dll", SetLastError:=True)>
    Private Shared Function AvRevertMmThreadCharacteristics(handle As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
    End Function


    <DllImport("kernel32.dll")>
    Private Shared Function GetCurrentThread() As IntPtr
    End Function


    <DllImport("kernel32.dll")>
    Private Shared Function GetThreadPriority(thread As IntPtr) As Integer
    End Function

#End Region

End Class
