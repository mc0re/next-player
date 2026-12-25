Imports System.Threading.Tasks
Imports System.Windows.Threading
Imports Common
Imports Serilog
Imports WpfResources


Class Application

#Region " Constants "

    ''' <summary>
    ''' The setting in <c>app.config</c> that names the log file.
    ''' </summary>
    Private Const LogPathSetting = "serilog:write-to:File.path"

#End Region


#Region " Fields "

    Private mLogger As ILogger

#End Region


#Region " Properties "

    ''' <summary>
    ''' The unexpected errors of this session, which the player survived.
    ''' </summary>
    Public ReadOnly Property UnexpectedErrors As New UnexpectedErrorLog()

#End Region


#Region " Init and clean-up "

    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        mLogger = New LoggerConfiguration().
            ReadFrom.AppSettings().
            CreateLogger()
        mLogger.Information("Starting NextPlayer")
        InterfaceMapper.SetInstance(mLogger)
        MyBase.OnStartup(e)
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf UnhandledAppDomainException
        AddHandler TaskScheduler.UnobservedTaskException, AddressOf UnhandledTaskException
    End Sub


    Protected Overrides Sub OnExit(e As ExitEventArgs)
        If UnexpectedErrors.HasErrors Then
            mLogger.Warning("Unexpected errors this session: {Distinct} different, {Total} in all: {Summary:l}",
                            UnexpectedErrors.DistinctCount, UnexpectedErrors.TotalCount, UnexpectedErrors.GetSummary())
        End If

        MyBase.OnExit(e)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The log file the player writes to now, or the configured name when it cannot be found.
    ''' </summary>
    Public Function GetLogFile() As String
        Dim configured = System.Configuration.ConfigurationManager.AppSettings(LogPathSetting)
        If String.IsNullOrWhiteSpace(configured) Then Return $"(the file set in {LogPathSetting} of NextPlayer.exe.config)"

        Return UnexpectedErrorLog.FindLogFile(configured)
    End Function


    ''' <summary>
    ''' Count an error the player survived; log it and show it in the message list the first time only.
    ''' </summary>
    ''' <remarks>
    ''' Any thread.
    ''' </remarks>
    ''' <param name="source">Where it was caught, for the log.</param>
    Public Sub ReportUnexpectedError(ex As Exception, source As String)
        If Not UnexpectedErrors.Add(ex) Then Return

        mLogger.Error(ex, "{Source:l}; repeats of this error are counted, not logged", source)

        Dim line = UnexpectedErrorLog.GetMessageLine(ex)
        Dispatcher.BeginInvoke(
            Sub()
                Dim messageList = TryCast(InterfaceMapper.GetImplementation(Of IMessageLog)(True), MessageLogControl)
                messageList?.LogUnexpectedError(line)
            End Sub)
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' An error on the UI thread is logged and shown, and the player keeps running; playback has its own thread.
    ''' </summary>
    Private Sub UnhandledDispatcherException(sender As Object, e As DispatcherUnhandledExceptionEventArgs) Handles Me.DispatcherUnhandledException
        ReportUnexpectedError(e.Exception, NameOf(UnhandledDispatcherException))
        e.Handled = True
        If Debugger.IsAttached Then Debugger.Break()
    End Sub


    Private Sub UnhandledAppDomainException(sender As Object, e As UnhandledExceptionEventArgs)
        mLogger.Error(TryCast(e.ExceptionObject, Exception), "UnhandledAppDomainException")
        If Debugger.IsAttached Then Debugger.Break()
    End Sub


    ''' <remarks>
    ''' Runs on the finalizer thread.
    ''' </remarks>
    Private Sub UnhandledTaskException(sender As Object, e As UnobservedTaskExceptionEventArgs)
        ReportUnexpectedError(e.Exception, NameOf(UnhandledTaskException))
        e.SetObserved()
        If Debugger.IsAttached Then Debugger.Break()
    End Sub

#End Region

End Class
