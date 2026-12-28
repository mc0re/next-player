Imports System.Globalization
Imports System.Text
Imports System.Threading
Imports AudioChannelLibrary
Imports Common
Imports Serilog


''' <summary>
''' For test runs: writes the level of every physical channel to the log a few times a second.
''' </summary>
''' <remarks>
''' Off unless the application setting <see cref="IntervalSetting"/> of <c>NextPlayer.exe.config</c> holds an interval
''' in milliseconds (a test copy's); off, nothing runs. A line is written while something sounds and once after it has
''' fallen silent. It is the one reader of <see cref="OutputLevelMeter.ReadAndReset"/>; a level shown on screen reads
''' its own peak (<see cref="OutputLevelMeter.ReadDisplayPeak"/>).
''' </remarks>
Public NotInheritable Class OutputLevelLog
    Implements IDisposable

#Region " Constants "

    ''' <summary>
    ''' The application setting with the interval of the lines [ms].
    ''' </summary>
    Public Const IntervalSetting = "outputLevels:logIntervalMs"

#End Region


#Region " Fields "

    Private ReadOnly mLogger As ILogger


    Private ReadOnly mTimer As Timer


    ''' <summary>
    ''' Taken while a line is written: a tick that comes meanwhile is left out.
    ''' </summary>
    Private ReadOnly mWriteLock As New Object()


    ''' <summary>
    ''' Whether the last line written had a level above zero; True at first, so the first line is written.
    ''' </summary>
    Private mWasSounding As Boolean = True

#End Region


#Region " Init and clean-up "

    Private Sub New(logger As ILogger, intervalMs As Integer)
        mLogger = logger
        mTimer = New Timer(AddressOf WriteLevels, Nothing, intervalMs, intervalMs)
    End Sub


    ''' <summary>
    ''' Start the log when the application setting asks for it.
    ''' </summary>
    ''' <returns>Nothing when the setting is missing or not a positive number</returns>
    Public Shared Function StartIfConfigured(logger As ILogger) As OutputLevelLog
        Dim text = System.Configuration.ConfigurationManager.AppSettings(IntervalSetting)
        Dim intervalMs As Integer
        If Not Integer.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, intervalMs) Then Return Nothing
        If intervalMs <= 0 Then Return Nothing

        logger.Information("Output levels are logged every {Interval} ms (peak/rms per physical channel).", intervalMs)

        Return New OutputLevelLog(logger, intervalMs)
    End Function


    Public Sub Dispose() Implements IDisposable.Dispose
        mTimer.Dispose()
    End Sub

#End Region


#Region " Utility "

    ''' <summary>
    ''' Write the levels since the last line: "Output levels: 1 'Left' 0.5000/0.3536; 2 'Right' 0.0250/0.0177".
    ''' </summary>
    ''' <remarks>Runs on a thread pool thread.</remarks>
    <CodeAnalysis.SuppressMessage("Design", "CC0004:Catch block cannot be empty", Justification:="The next line has them")>
    Private Sub WriteLevels(state As Object)
        If Not Monitor.TryEnter(mWriteLock) Then Return

        Try
            Dim storage = InterfaceMapper.GetImplementation(Of IAudioEnvironmentStorage)(True)
            If storage Is Nothing Then Return

            Dim line As New StringBuilder()
            Dim isSounding = False

            For Each phys In storage.Physical.ToList()
                Dim level = phys.LevelMeter.ReadAndReset()
                isSounding = isSounding OrElse level.Peak > 0
                line.Append(If(line.Length > 0, "; ", String.Empty)).
                     Append(phys.Channel.ToString(CultureInfo.InvariantCulture)).
                     Append(" '").Append(phys.Description).Append("' ").
                     Append(level.ToString())
            Next

            If isSounding OrElse mWasSounding Then
                mLogger.Debug("Output levels: {Levels:l}", line.ToString())
            End If

            mWasSounding = isSounding

        Catch ex As InvalidOperationException
            ' The settings dialog changed the channels meanwhile: the next line has them

        Finally
            Monitor.Exit(mWriteLock)
        End Try
    End Sub

#End Region

End Class
