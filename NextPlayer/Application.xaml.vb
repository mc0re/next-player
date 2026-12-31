Imports System.Threading.Tasks
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports Common
Imports Serilog
Imports WpfResources


Class Application
    Implements IUnexpectedErrorReport

#Region " Constants "

    ''' <summary>
    ''' The setting in <c>app.config</c> that names the log file.
    ''' </summary>
    Private Const LogPathSetting = "serilog:write-to:File.path"

#End Region


#Region " Fields "

    Private mLogger As ILogger


    ''' <summary>
    ''' The configured log file, read at start: a damaged <c>user.config</c> breaks the configuration for every later
    ''' reader.
    ''' </summary>
    Private mLogPath As String


    ''' <summary>
    ''' Whether the main window has loaded: from then on an error on the UI thread is survived.
    ''' </summary>
    Private mIsStarted As Boolean


    ''' <summary>
    ''' The log of the output levels for test runs; Nothing unless the configuration asks for it.
    ''' </summary>
    Private mLevelLog As OutputLevelLog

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
        mLogPath = System.Configuration.ConfigurationManager.AppSettings(LogPathSetting)
        mLogger.Information("Starting NextPlayer {Version:l}", AboutWindow.GetVersionText())
        InterfaceMapper.SetInstance(mLogger)
        InterfaceMapper.SetInstance(Of IUnexpectedErrorReport)(Me)
        EventManager.RegisterClassHandler(GetType(PlayerWindow), FrameworkElement.LoadedEvent,
                                          New RoutedEventHandler(Sub() mIsStarted = True))
        MyBase.OnStartup(e)
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf UnhandledAppDomainException
        AddHandler TaskScheduler.UnobservedTaskException, AddressOf UnhandledTaskException
        mLevelLog = OutputLevelLog.StartIfConfigured(mLogger)
        InterfaceMapper.SetInstance(Of IOutputDeviceHosts)(New OutputDeviceHosts(AddressOf LogOutputDevice))
        OutputWarmUp.Start(mLogger)
    End Sub


    Protected Overrides Sub OnExit(e As ExitEventArgs)
        mLevelLog?.Dispose()
        OutputWarmUp.Shutdown()
        InterfaceMapper.GetImplementation(Of IOutputDeviceHosts)(True)?.CloseAll()

        If UnexpectedErrors.HasErrors Then
            mLogger.Warning("Unexpected errors this session: {Distinct} different, {Total} in all: {Summary:l}",
                            UnexpectedErrors.DistinctCount, UnexpectedErrors.TotalCount, UnexpectedErrors.GetSummary())
        End If

        MyBase.OnExit(e)
    End Sub

#End Region


#Region " IUnexpectedErrorReport implementation "

    ''' <summary>
    ''' Count a failure a worker caught; log it the first time only.
    ''' </summary>
    ''' <remarks>Any thread. Adds no line to the message list: the worker shows its own message.</remarks>
    Public Sub Report(ex As Exception, source As String) Implements IUnexpectedErrorReport.Report
        AddUnexpectedError(ex, source)
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The log file the player writes to now, or the configured name when it cannot be found.
    ''' </summary>
    Public Function GetLogFile() As String
        If String.IsNullOrWhiteSpace(mLogPath) Then Return $"(the file set in {LogPathSetting} of NextPlayer.exe.config)"

        Return UnexpectedErrorLog.FindLogFile(mLogPath)
    End Function


    ''' <summary>
    ''' Count an error the player survived; log it and show it in the message list the first time only.
    ''' </summary>
    ''' <remarks>
    ''' Any thread.
    ''' </remarks>
    ''' <param name="source">Where it was caught, for the log.</param>
    Public Sub ReportUnexpectedError(ex As Exception, source As String)
        If Not AddUnexpectedError(ex, source) Then Return

        Dim messageList = TryCast(InterfaceMapper.GetImplementation(Of IMessageLog)(True), MessageLogControl)
        messageList?.LogUnexpectedError(UnexpectedErrorLog.GetMessageLine(ex))
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' An error on the UI thread is logged and shown, and the player keeps running; playback has its own thread.
    ''' </summary>
    ''' <remarks>
    ''' Before the main window has loaded there is no player to keep: the error is logged and shown in a message box,
    ''' and the process ends at once, without closing the half-built window (which would save its settings).
    ''' A fatal error (see <see cref="UnexpectedErrorLog.IsFatal"/>) is never marked handled.
    ''' </remarks>
    Private Sub UnhandledDispatcherException(sender As Object, e As DispatcherUnhandledExceptionEventArgs) Handles Me.DispatcherUnhandledException
        If Not mIsStarted Then
            mLogger?.Fatal(e.Exception, "{Source:l}: the player could not start", NameOf(UnhandledDispatcherException))
            MessageBox.Show(UnexpectedErrorLog.GetStartupFailureText(e.Exception, GetLogFile()), AppConfiguration.AppName,
                            MessageBoxButton.OK, MessageBoxImage.Error)
            If Debugger.IsAttached Then Debugger.Break()
            TryCast(mLogger, IDisposable)?.Dispose()
            Environment.Exit(1)
        End If

        ' Left unhandled, it ends the process and is logged by UnhandledAppDomainException
        If UnexpectedErrorLog.IsFatal(e.Exception) Then Return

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


#Region " Utility "

    ''' <summary>
    ''' Log what the output device hosts report: an error with its exception, a note without one.
    ''' </summary>
    ''' <remarks>Any thread.</remarks>
    Private Sub LogOutputDevice(ex As Exception, message As String)
        If ex Is Nothing Then
            mLogger.Information(message)
        Else
            mLogger.Error(ex, message)
        End If
    End Sub


    ''' <summary>
    ''' Count an error and log it the first time.
    ''' </summary>
    ''' <returns>Whether it is the first of its kind</returns>
    ''' <remarks>Any thread.</remarks>
    Private Function AddUnexpectedError(ex As Exception, source As String) As Boolean
        If Not UnexpectedErrors.Add(ex) Then Return False

        mLogger.Error(ex, "{Source:l}; repeats of this error are counted, not logged", source)
        Return True
    End Function

#End Region

End Class
