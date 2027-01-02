Imports System.Collections.Specialized
Imports System.ComponentModel
Imports System.Globalization
Imports System.IO
Imports System.Reflection
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows.Controls.Primitives
Imports System.Windows.Threading
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports Serilog
Imports TextChannelLibrary
Imports VoiceControlLibrary
Imports WpfResources


Class PlayerWindow
    Inherits Window

#Region " RecentPlaylistsShowRequested event "

    ''' <summary>
    ''' The recent playlists are to be shown for the keyboard (key, voice); <see cref="IsRecentPlaylistsOpen"/> is set
    ''' right after.
    ''' </summary>
    Public Event RecentPlaylistsShowRequested As EventHandler

#End Region


#Region " Constants "

    Private Const PlaylistExtensionFilter = "NexTPlayer playlists (.tpl)|*.tpl|All files (.*)|*.*"


    Private Const AudiofileExtensionFilter =
        "MP3 files (.mp3)|*.mp3|WAV files (.wav)|*.wav|Audio files|*.mp3;*.wav;*.aiff|All files (.*)|*.*"

    Private Const AudiofileDefaultExtension = ".mp3"


    Friend Const PresentationExtensionFilter = "PowerPoint files (.pptx)|*.pptx|All files (.*)|*.*"

    Friend Const PresentationDefaultExtension = ".pptx"


    Private Shared ReadOnly mVoiceRecognitionCulture As New CultureInfo("en-GB")


    ''' <summary>
    ''' How long the playlist marks the default place after a key or a voice command changed it.
    ''' </summary>
    Private Shared ReadOnly AddMarkAfterChange As TimeSpan = TimeSpan.FromSeconds(2)

#End Region


#Region " Fields "

    ''' <summary>
    ''' Keep track of the opened dialogs to close them upon exit.
    ''' </summary>
    Private ReadOnly mDialogWindows As New List(Of Window)()


    ''' <summary>
    ''' Speech recognition controller.
    ''' </summary>
    Private WithEvents mVoiceControl As SpeechRecognitionControl


    Private mSynthesizer As ISpeechSynthesizer


    ''' <summary>
    ''' Audio manager to handle multiple playbacks.
    ''' </summary>
    Private WithEvents mAudioMgr As IAudioManager


    ''' <summary>
    ''' Keeps the computer and the display awake while the playlist clock runs.
    ''' </summary>
    Private ReadOnly mKeepAwake As New PlaybackKeepAwake(New PowerRequest())


    ''' <summary>
    ''' Runs while the playlist marks the default place after a change by key or voice.
    ''' </summary>
    Private WithEvents mAddMarkTimer As New DispatcherTimer() With {.Interval = AddMarkAfterChange}


    ''' <summary>
    ''' The loading steps under way (<see cref="BeginPlaylistLoading"/>); <see cref="IsPlaylistLoading"/> while above 0.
    ''' </summary>
    Private mLoadingCount As Integer


    ''' <summary>
    ''' The numbers of recent playlists the speech recognition was last given.
    ''' </summary>
    Private mRecentVoiceCount As Integer


    ''' <summary>
    ''' Logger.
    ''' </summary>
    Private ReadOnly mLogger As ILogger


    ''' <summary>
    ''' Logs how long each playlist load takes.
    ''' </summary>
    Private ReadOnly mLoadTiming As PlaylistLoadTiming

#End Region


#Region " Properties "

#Region " AppName read-only property "

    Public ReadOnly Property AppName As String
        Get
            Return Assembly.GetExecutingAssembly().GetCustomAttribute(Of AssemblyProductAttribute)().Product
        End Get
    End Property

#End Region


#Region " ActionList read-only dependency property "

    Private Shared ReadOnly ActionListPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(ActionList), GetType(PlayerActionCollection), GetType(PlayerWindow),
        New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf ActionListChanged),
                             New CoerceValueCallback(AddressOf ActionListNotNull)))

    Public Shared ReadOnly ActionListProperty As DependencyProperty = ActionListPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Currently loaded playlist")>
    Public Property ActionList As PlayerActionCollection
        Get
            Return CType(GetValue(ActionListProperty), PlayerActionCollection)
        End Get
        Private Set(value As PlayerActionCollection)
            AppConfiguration.Instance.CurrentActionCollection = value
            SetValue(ActionListPropertyKey, value)
        End Set
    End Property


    Private WithEvents mActionList As PlayerActionCollection = CType(ActionListProperty.DefaultMetadata.DefaultValue, PlayerActionCollection)


    Private Shared Sub ActionListChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, PlayerWindow)
        Dim value = CType(args.NewValue, PlayerActionCollection)

        this.mActionList = value
        this.mAudioMgr.SetPlaylist(value)
        this.RestartVoiceControl()
        this.Dispatcher.BeginInvoke(New Action(AddressOf this.UpdateAddPlacement))
    End Sub


    Private Shared Function ActionListNotNull(d As DependencyObject, baseValue As Object) As Object
        If baseValue Is Nothing Then
            Return New PlayerActionCollection()
        End If

        Return baseValue
    End Function

#End Region


#Region " IsListModified read-only dependency property "

    Private Shared ReadOnly IsListModifiedPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsListModified), GetType(Boolean), GetType(PlayerWindow),
        New PropertyMetadata(False))


    Public Shared ReadOnly IsListModifiedProperty As DependencyProperty = IsListModifiedPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Whether the playlist was modified since last save")>
    Public Property IsListModified As Boolean
        Get
            Return CBool(GetValue(IsListModifiedProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsListModifiedPropertyKey, value)
        End Set
    End Property

#End Region


#Region " ActiveMainAction read-only dependency property "

    Private Shared ReadOnly ActiveMainActionPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(ActiveMainAction), GetType(IPlayerAction), GetType(PlayerWindow),
        New PropertyMetadata(Nothing))


    Public Shared ReadOnly ActiveMainActionProperty As DependencyProperty = ActiveMainActionPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Currently active action on the main line")>
    Public Property ActiveMainAction As IPlayerAction
        Get
            Return CType(GetValue(ActiveMainActionProperty), IPlayerAction)
        End Get
        Private Set(value As IPlayerAction)
            SetValue(ActiveMainActionPropertyKey, value)
        End Set
    End Property

#End Region


#Region " ActiveTime read-only dependency property "

    Private Shared ReadOnly ActiveTimePropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(ActiveTime), GetType(TimeSpan), GetType(PlayerWindow),
        New PropertyMetadata(New TimeSpan()))


    Public Shared ReadOnly ActiveTimeProperty As DependencyProperty = ActiveTimePropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Playback time")>
    Public Property ActiveTime As TimeSpan
        Get
            Return CType(GetValue(ActiveTimeProperty), TimeSpan)
        End Get
        Private Set(value As TimeSpan)
            SetValue(ActiveTimePropertyKey, value)
        End Set
    End Property

#End Region


#Region " ActiveMainProducer read-only dependency property "

    Private Shared ReadOnly ActiveMainProducerPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(ActiveMainProducer), GetType(IPlayerAction), GetType(PlayerWindow),
        New PropertyMetadata(Nothing))


    Public Shared ReadOnly ActiveMainProducerProperty As DependencyProperty = ActiveMainProducerPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Current producer on the main line")>
    Public Property ActiveMainProducer As IPlayerAction
        Get
            Return CType(GetValue(ActiveMainProducerProperty), IPlayerAction)
        End Get
        Private Set(value As IPlayerAction)
            SetValue(ActiveMainProducerPropertyKey, value)
        End Set
    End Property

#End Region


#Region " ManualParallels read-only dependency property "

    Private Shared ReadOnly ManualParallelsPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(ManualParallels), GetType(ICollection(Of IPlayerAction)), GetType(PlayerWindow),
        New PropertyMetadata(Enumerable.Empty(Of IPlayerAction), New PropertyChangedCallback(AddressOf ManualParallelsChanged)))


    Public Shared ReadOnly ManualParallelsProperty As DependencyProperty = ManualParallelsPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Available manual parallel actions")>
    Public Property ManualParallels As ICollection(Of IPlayerAction)
        Get
            Return CType(GetValue(ManualParallelsProperty), ICollection(Of IPlayerAction))
        End Get
        Private Set(value As ICollection(Of IPlayerAction))
            SetValue(ManualParallelsPropertyKey, value)
        End Set
    End Property


    Private Shared Sub ManualParallelsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim oldList = TryCast(args.OldValue, ICollection(Of IPlayerAction))
        Dim newList = TryCast(args.NewValue, ICollection(Of IPlayerAction))

        For Each oldItem In oldList.Except(newList)
            oldItem.IsActiveParallel = False
        Next

        For Each newItem In newList
            newItem.IsActiveParallel = True
        Next
    End Sub

#End Region


#Region " ReplayAction read-only dependency property "

    Private Shared ReadOnly ReplayActionPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(ReplayAction), GetType(IPlayerAction), GetType(PlayerWindow),
        New PropertyMetadata(Nothing))


    Public Shared ReadOnly ReplayActionProperty As DependencyProperty = ReplayActionPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Action for Play Again command")>
    Public Property ReplayAction As IPlayerAction
        Get
            Return CType(GetValue(ReplayActionProperty), IPlayerAction)
        End Get
        Private Set(value As IPlayerAction)
            SetValue(ReplayActionPropertyKey, value)
        End Set
    End Property

#End Region


#Region " NextAction read-only dependency property "

    Private Shared ReadOnly NextActionPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(NextAction), GetType(IPlayerAction), GetType(PlayerWindow),
        New PropertyMetadata(Nothing, New PropertyChangedCallback(AddressOf NextActionChanged)))


    Public Shared ReadOnly NextActionProperty As DependencyProperty = NextActionPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Action to be executed next")>
    Public Property NextAction As IPlayerAction
        Get
            Return CType(GetValue(NextActionProperty), IPlayerAction)
        End Get
        Private Set(value As IPlayerAction)
            SetValue(NextActionPropertyKey, value)
        End Set
    End Property


    Private Shared Sub NextActionChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim oldNext = CType(args.OldValue, IPlayerAction)
        If oldNext IsNot Nothing Then
            oldNext.IsNext = False
        End If

        Dim newNext = CType(args.NewValue, IPlayerAction)
        If newNext IsNot Nothing Then
            newNext.IsNext = True
            Dim this = CType(obj, PlayerWindow)
            this.Playlist.BringItemToView(newNext)
        End If
    End Sub

#End Region


#Region " FollowActionType dependency property "

    Private Shared ReadOnly FollowActionTypeProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(FollowActionType), GetType(FollowActionTypes), GetType(PlayerWindow),
        New PropertyMetadata(New PropertyChangedCallback(AddressOf FollowActionTypeChanged)))


    <Category("Common Properties"), Description("Whether the details view follows the playlist during playback")>
    Public Property FollowActionType As FollowActionTypes
        Get
            Return CType(GetValue(FollowActionTypeProperty), FollowActionTypes)
        End Get
        Private Set(value As FollowActionTypes)
            SetValue(FollowActionTypeProperty, value)
        End Set
    End Property


    Private Shared Sub FollowActionTypeChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, PlayerWindow)
        this.AssignFollowedAction()
        this.SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Set the followed action.
    ''' </summary>
    Private Sub AssignFollowedAction()
        Select Case FollowActionType
            Case FollowActionTypes.ActiveAction
                ActionControl.Action = ActiveMainAction

            Case FollowActionTypes.ActiveProducer
                ActionControl.Action = ActiveMainProducer

            Case FollowActionTypes.NextAction
                ActionControl.Action = NextAction
        End Select
    End Sub

#End Region


#Region " IsSoundComing read-only dependency property "

    Private Shared ReadOnly IsSoundComingPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsSoundComing), GetType(Boolean), GetType(PlayerWindow),
        New PropertyMetadata(False))


    Public Shared ReadOnly IsSoundComingProperty As DependencyProperty = IsSoundComingPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Whether any sound is coming to speech recognizer")>
    Public Property IsSoundComing As Boolean
        Get
            Return CType(GetValue(IsSoundComingProperty), Boolean)
        End Get
        Private Set(value As Boolean)
            SetValue(IsSoundComingPropertyKey, value)
        End Set
    End Property

#End Region


#Region " AddPlacement read-only property "

    Private WithEvents mAddPlacement As New AddPlacement()


    ''' <summary>
    ''' Where added actions land: the default place and the insert index of each place for the selection.
    ''' </summary>
    Public ReadOnly Property AddPlacement As AddPlacement
        Get
            Return mAddPlacement
        End Get
    End Property


    ''' <summary>
    ''' Store a new default place in the settings; move the mark of the next add.
    ''' </summary>
    Private Sub AddPlacementChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles mAddPlacement.PropertyChanged
        If args.PropertyName = NameOf(AddPlacement.DefaultPlace) Then
            AppConfiguration.Instance.AddPlace = mAddPlacement.DefaultPlace
        End If

        UpdateAddMark()
    End Sub

#End Region


#Region " IsShowRunning read-only dependency property "

    Private Shared ReadOnly IsShowRunningPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsShowRunning), GetType(Boolean), GetType(PlayerWindow),
        New PropertyMetadata(False, New PropertyChangedCallback(AddressOf IsShowRunningChanged)))


    Public Shared ReadOnly IsShowRunningProperty As DependencyProperty = IsShowRunningPropertyKey.DependencyProperty


    ''' <summary>
    ''' Whether the show runs: something plays, is paused or waits to start (the audio manager is active, until a
    ''' reset). Loading, a new playlist and the recent playlists are locked meanwhile.
    ''' </summary>
    <Category("Common Properties"), Description("Whether the show runs; the playlist cannot be replaced meanwhile")>
    Public Property IsShowRunning As Boolean
        Get
            Return CBool(GetValue(IsShowRunningProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsShowRunningPropertyKey, value)
        End Set
    End Property


    Private Shared Sub IsShowRunningChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, PlayerWindow)
        this.PlaybackLockNote = If(CBool(args.NewValue), " (not during playback)", String.Empty)
        this.CoerceValue(IsRecentPlaylistsOpenProperty)
        this.UpdatePlaylistLocked()
    End Sub

#End Region


#Region " IsPlaylistLoading read-only dependency property "

    Private Shared ReadOnly IsPlaylistLoadingPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsPlaylistLoading), GetType(Boolean), GetType(PlayerWindow),
        New PropertyMetadata(False, New PropertyChangedCallback(AddressOf IsPlaylistLoadingChanged)))


    Public Shared ReadOnly IsPlaylistLoadingProperty As DependencyProperty = IsPlaylistLoadingPropertyKey.DependencyProperty


    ''' <summary>
    ''' Whether a playlist is being loaded: from the command (or the start) until its rows are shown. The playlist,
    ''' editing and settings commands are disabled meanwhile.
    ''' </summary>
    <Category("Common Properties"), Description("Whether a playlist is being loaded")>
    Public Property IsPlaylistLoading As Boolean
        Get
            Return CBool(GetValue(IsPlaylistLoadingProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsPlaylistLoadingPropertyKey, value)
        End Set
    End Property


    Private Shared Sub IsPlaylistLoadingChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        CType(obj, PlayerWindow).UpdatePlaylistLocked()
    End Sub

#End Region


#Region " IsPlaylistLocked read-only dependency property "

    Private Shared ReadOnly IsPlaylistLockedPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(IsPlaylistLocked), GetType(Boolean), GetType(PlayerWindow),
        New PropertyMetadata(False))


    Public Shared ReadOnly IsPlaylistLockedProperty As DependencyProperty = IsPlaylistLockedPropertyKey.DependencyProperty


    ''' <summary>
    ''' Whether the playlist cannot be replaced: the show runs (<see cref="IsShowRunning"/>) or a playlist is being
    ''' loaded (<see cref="IsPlaylistLoading"/>).
    ''' </summary>
    <Category("Common Properties"), Description("Whether the playlist cannot be replaced now")>
    Public Property IsPlaylistLocked As Boolean
        Get
            Return CBool(GetValue(IsPlaylistLockedProperty))
        End Get
        Private Set(value As Boolean)
            SetValue(IsPlaylistLockedPropertyKey, value)
        End Set
    End Property


    Private Sub UpdatePlaylistLocked()
        IsPlaylistLocked = IsShowRunning OrElse IsPlaylistLoading
    End Sub

#End Region


#Region " PlaybackLockNote read-only dependency property "

    Private Shared ReadOnly PlaybackLockNotePropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(PlaybackLockNote), GetType(String), GetType(PlayerWindow),
        New PropertyMetadata(String.Empty))


    Public Shared ReadOnly PlaybackLockNoteProperty As DependencyProperty = PlaybackLockNotePropertyKey.DependencyProperty


    ''' <summary>
    ''' The end of the tool tips of the locked commands: " (not during playback)" while the show runs, else empty.
    ''' </summary>
    <Category("Common Properties"), Description("Appended to the tool tips of the commands locked during playback")>
    Public Property PlaybackLockNote As String
        Get
            Return CStr(GetValue(PlaybackLockNoteProperty))
        End Get
        Private Set(value As String)
            SetValue(PlaybackLockNotePropertyKey, value)
        End Set
    End Property

#End Region


#Region " IsRecentPlaylistsOpen dependency property "

    Public Shared ReadOnly IsRecentPlaylistsOpenProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsRecentPlaylistsOpen), GetType(Boolean), GetType(PlayerWindow),
        New FrameworkPropertyMetadata(False, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                                      New PropertyChangedCallback(AddressOf IsRecentPlaylistsOpenChanged),
                                      New CoerceValueCallback(AddressOf CoerceIsRecentPlaylistsOpen)))


    ''' <summary>
    ''' Whether the recent playlists are shown. Opening reads the list again and looks for the files; while open, a
    ''' spoken number loads the playlist of that number.
    ''' </summary>
    ''' <remarks>Always False while the show runs: a list that is open closes when it starts.</remarks>
    <Category("Common Properties"), Description("Whether the recent playlists are shown")>
    Public Property IsRecentPlaylistsOpen As Boolean
        Get
            Return CBool(GetValue(IsRecentPlaylistsOpenProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsRecentPlaylistsOpenProperty, value)
        End Set
    End Property


    Private Shared Sub IsRecentPlaylistsOpenChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, PlayerWindow)

        If CBool(args.NewValue) Then
            this.RecentPlaylists.Refresh()
            this.RecentPlaylists.CheckAvailability(AddressOf BoundedFileCheck.Default.Exists)
        End If

        this.UpdateRecentVoiceNumbers()
    End Sub


    Private Shared Function CoerceIsRecentPlaylistsOpen(obj As DependencyObject, baseValue As Object) As Object
        Dim this = CType(obj, PlayerWindow)

        Return CBool(baseValue) AndAlso Not this.IsShowRunning
    End Function

#End Region


#Region " RecentPlaylists read-only property "

    ''' <summary>
    ''' The playlists loaded or saved lately.
    ''' </summary>
    Public ReadOnly Property RecentPlaylists As RecentPlaylists
        Get
            Return AppConfiguration.Instance.RecentPlaylists
        End Get
    End Property

#End Region


#Region " MessageLog property "

    Private mMessageLog As IMessageLog


    Private ReadOnly Property MessageLog As IMessageLog
        Get
            If mMessageLog Is Nothing Then
                mMessageLog = InterfaceMapper.GetImplementation(Of IMessageLog)(True)
            End If

            Return mMessageLog
        End Get
    End Property

#End Region

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' Process configuration options.
    ''' </summary>
    Public Sub New()
        mLogger = InterfaceMapper.GetImplementation(Of ILogger)()
        mLoadTiming = New PlaylistLoadTiming(mLogger, Dispatcher, Function() MessageLogger.IsDurationBusy)
        InterfaceMapper.SetInstance(Of ISpeechSynthesizer)(New SpeechSynthesizerControl)

        ' Assume that configuration files are loaded
        AppConfiguration.SetUpAudioLib()
        AppConfiguration.SetUpTextLib()
        InterfaceMapper.SetInstance(Of IConfiguration)(AppConfiguration.Instance)
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(AppConfiguration.Instance)
        InterfaceMapper.SetInstance(Of IEffectDurationConfiguration)(AppConfiguration.Instance)
        InterfaceMapper.SetInstance(Of IPresenterStaticConfiguration)(AppConfiguration.Instance)
        InterfaceMapper.SetInstance(Of IInputStreamProvider)(FileCache.Instance)
        InterfaceMapper.SetInstance(Of ITimeService)(New TimeService())
        InterfaceMapper.SetInstance(Of IEffectGenerator)(New EffectGenerator())

        ' The place of new actions is stored per computer
        mAddPlacement.DefaultPlace = AppConfiguration.Instance.AddPlace

        ' Initialize audio library
        mAudioMgr = New AudioManager(AppConfiguration.Instance.PlaybackTick, ActionList)

        ' Initally empty playlist - to avoid a lot of Null-checks
        ActionList = PlayerActionCollection.CreateEmpty()

        ' This call is required by the designer.
        InitializeComponent()
    End Sub


    ''' <summary>
    ''' Start up non-UI modules such as license module, voice recognition.
    ''' </summary>
    Private Sub OnWindowInitialized() Handles Me.Initialized

        ' Set up interface mappings
        InterfaceMapper.SetInstance(Of IMessageLog)(MessageLogger)
        InterfaceMapper.SetInstance(Of IDurationPlayer)(New NAudioPlayer())
        AddHandler TruePeakCache.Default.MeasurementsEnded, AddressOf TruePeaksMeasuredHandler

        ' Start recognizer
        mVoiceControl = New SpeechRecognitionControl(Me)

        ' Add extra serialized types
        PlayerActionCollection.AddSerializedType(GetType(RenderTextInterface))
    End Sub


    ''' <summary>
    ''' Set the culture of the speech recognition; load the last playlist after the first frame.
    ''' </summary>
    ''' <remarks>
    ''' <c>Loaded</c> is raised before the first frame is rendered. At Background priority the loading follows the
    ''' rendering and <c>ContentRendered</c> (<c>WindowFrame</c> shows the window there), and it also runs when the
    ''' window starts minimized and renders nothing. The first frame already shows the loading look (commands disabled,
    ''' wait cursor).
    ''' </remarks>
    Private Sub LoadedHandler() Handles Me.Loaded
        Thread.CurrentThread.CurrentCulture = mVoiceRecognitionCulture
        Thread.CurrentThread.CurrentUICulture = mVoiceRecognitionCulture

        BeginPlaylistLoading()
        Mouse.OverrideCursor = Cursors.Wait
        Dispatcher.BeginInvoke(DispatcherPriority.Background, New Action(AddressOf LoadStartPlaylist))
    End Sub


    ''' <summary>
    ''' Read the recent playlists, load the last file or the one on the command line, and start the speech recognition
    ''' engine.
    ''' </summary>
    ''' <remarks>
    ''' A start playlist that cannot be loaded is forgotten as the last playlist, but stays in the recent playlists.
    ''' Ends the loading step that <see cref="LoadedHandler"/> began.
    ''' </remarks>
    Private Async Sub LoadStartPlaylist()
        Try
            Dim fileToOpen = AppConfiguration.Instance.LastPlaylistFile
            RecentPlaylists.Load(fileToOpen)

            Dim cmdArgs = Environment.GetCommandLineArgs().Skip(1).ToList()
            If cmdArgs.Any() Then
                fileToOpen = cmdArgs.First()
            End If

            Try
                If Not String.IsNullOrWhiteSpace(fileToOpen) AndAlso Not Await LoadPlaylistAsync(fileToOpen) Then
                    AppConfiguration.Instance.LastPlaylistFile = String.Empty
                End If

            Catch ex As Exception
                Mouse.OverrideCursor = Nothing
                MessageBox.Show(String.Format("Error when loading file '{1}'.{0}{2}",
                                              vbCrLf, fileToOpen, ex.Message),
                                AppConfiguration.AppName,
                                MessageBoxButton.OK, MessageBoxImage.Error)
            End Try

            SetPlaylistInFocus()

            Dim vc = InterfaceMapper.GetImplementation(Of IVoiceConfiguration)()
            If vc.IsVoiceControlEnabled Then
                mVoiceControl.StartListening(ActionList.MaxParallels, ActionList.Items.Count)
            End If

        Finally
            EndPlaylistLoading()
        End Try
    End Sub


    ''' <summary>
    ''' Clean-up: each step runs even when one before it failed.
    ''' </summary>
    ''' <remarks>
    ''' The note about unexpected errors comes last, so that it counts the errors of the clean-up; the sound has
    ''' stopped by then. The save is only queued here: for a playlist without a file its "Save As" dialog opens
    ''' inside the note's message loop. An open settings window with unsaved skin edits asks first; its "Cancel" keeps
    ''' the player open.
    ''' </remarks>
    Private Sub OnWindowClosing(sender As Object, args As CancelEventArgs) Handles Me.Closing
        If Not mDialogWindows.OfType(Of SettingsWindow)().ToList().All(Function(w) w.ResolveSkinChanges()) Then
            args.Cancel = True
            Return
        End If

        RunClosingStep(NameOf(SaveSilentlyOrAsk), Sub() SaveSilentlyOrAsk(True))
        RunClosingStep(NameOf(AppConfiguration.SaveSettings), Sub() AppConfiguration.Instance.SaveSettings())
        RunClosingStep(NameOf(mVoiceControl.StopListening), Sub() mVoiceControl.StopListening())
        RunClosingStep(NameOf(mVoiceControl), Sub() mVoiceControl.Dispose())
        RunClosingStep(NameOf(mAudioMgr.Reset), Sub() mAudioMgr.Reset())
        RunClosingStep(NameOf(mKeepAwake), Sub() mKeepAwake.Dispose())
        RunClosingStep(NameOf(IDurationPlayer), Sub() InterfaceMapper.GetImplementation(Of IDurationPlayer)().Dispose())
        RunClosingStep(NameOf(DurationLibrary.Shutdown), Sub() DurationLibrary.Shutdown())
        RunClosingStep(NameOf(TruePeakCache),
                       Sub() RemoveHandler TruePeakCache.Default.MeasurementsEnded, AddressOf TruePeaksMeasuredHandler)
        RunClosingStep(NameOf(WaveformStorage.Cleanup), Sub() WaveformStorage.Cleanup())
        RunClosingStep(NameOf(ShowUnexpectedErrors), AddressOf ShowUnexpectedErrors)
    End Sub


    ''' <summary>
    ''' Run one step of the clean-up; an error is reported as unexpected and does not stop the close.
    ''' </summary>
    Private Shared Sub RunClosingStep(stepName As String, closingStep As Action)
        Try
            closingStep()
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            TryCast(Application.Current, Application)?.ReportUnexpectedError(ex, $"Closing, {stepName}")
        End Try
    End Sub


    ''' <summary>
    ''' Tell the user about the unexpected errors of this session, if there were any.
    ''' </summary>
    Private Sub ShowUnexpectedErrors()
        Dim app = TryCast(Application.Current, Application)
        If app Is Nothing OrElse Not app.UnexpectedErrors.HasErrors Then Return

        MessageBox.Show(Me, app.UnexpectedErrors.GetClosingText(app.GetLogFile()), AppConfiguration.AppName,
                        MessageBoxButton.OK, MessageBoxImage.Warning)
    End Sub

#End Region


#Region " Background saving utility "

    Private WithEvents mSaveTimer As New Timers.Timer() With {.AutoReset = False}

    ''' <summary>
    ''' If the playlist is assigned to a file, save it.
    ''' Otherwise, ask for file name.
    ''' </summary>
    Private Sub SaveSilentlyOrAsk(force As Boolean)
        Dispatcher.BeginInvoke(
            Sub()
                If My.Settings.SavePlaylistOnChange Then
                    If Not ActionList.DoesNameExist OrElse String.IsNullOrWhiteSpace(AppConfiguration.Instance.LastPlaylistFile) Then
                        SavePlaylistInteractive()
                    ElseIf force Then
                        mSaveTimer.Stop()
                        If ActionList.IsSaveNeeded Then
                            SavePlaylist(AppConfiguration.Instance.LastPlaylistFile)
                        End If
                    Else
                        mSaveTimer.Interval = AppConfiguration.Instance.SaveTick
                        mSaveTimer.Start()
                    End If
                End If
            End Sub)
    End Sub


    Private Sub SaveTimerElapsedHandler() Handles mSaveTimer.Elapsed
        SaveSilentlyOrAsk(True)
    End Sub


    ''' <summary>
    ''' The true peaks asked for are measured: save the playlist once for all of them.
    ''' </summary>
    ''' <remarks>A measuring thread.</remarks>
    Private Sub TruePeaksMeasuredHandler(sender As Object, args As EventArgs)
        Dispatcher.BeginInvoke(
            Sub()
                If ActionList.IsSaveNeeded Then
                    SaveSilentlyOrAsk(True)
                End If
            End Sub)
    End Sub

#End Region


#Region " Command utility "

    ''' <summary>
    ''' Get the currently active item - from the command parameter
    ''' or from the active pane.
    ''' </summary>
    ''' <typeparam name="T">Return type</typeparam>
    ''' <param name="obj">Supplied bound command parameter</param>
    Private Function GetSelectedItem(Of T As Class)(obj As Object) As T
        ' Parameter should be the action being modified.
        Dim item = TryCast(obj, T)

        ' If not, it should be the action being viewed in the details pane.
        ' This is the case when a voice command is executed.
        If item Is Nothing Then item = TryCast(ActionControl.Action, T)

        Return item
    End Function

#End Region


#Region " Playlist load and save commands "

    ''' <summary>
    ''' Check, whether any modification was made.
    ''' If so, ask the user, whether the changes shall be saved.
    ''' If so, open the Save dialog.
    ''' </summary>
    ''' <returns>
    ''' True if the content replacement modification can be performed.
    ''' </returns>
    ''' <remarks>
    ''' With automatic saving the changes not saved yet are written to the playlist's file now (the save timer would
    ''' otherwise write them later, into the next playlist's place); the question comes only for a playlist without a
    ''' file, or when that save failed.
    ''' </remarks>
    Private Function CanProceedWithReplacement() As Boolean
        Dim isAutoSaved = My.Settings.SavePlaylistOnChange
        If isAutoSaved AndAlso SavePendingChanges() Then Return True
        If Not IsListModified AndAlso Not (isAutoSaved AndAlso ActionList.IsSaveNeeded) Then Return True

        Dim dlg As New ContentModifiedWindow(Me) With {
            .ContentName = Title
        }
        dlg.ShowDialog()

        ' Cancelled pressed, do not replace / close
        If dlg.DialogResult <> True Then Return False

        If dlg.ShallSave Then
            ' Saving cancelled, do not replace / close
            If Not SavePlaylistInteractive() Then Return False
        End If

        Return True
    End Function


    ''' <summary>
    ''' Automatic saving: write the changes the save timer has not written yet to the playlist's file.
    ''' </summary>
    ''' <returns>True when nothing is left unsaved; False for a playlist without a file or a failed save</returns>
    Private Function SavePendingChanges() As Boolean
        mSaveTimer.Stop()
        If Not ActionList.IsSaveNeeded Then Return True

        Dim fileName = AppConfiguration.Instance.LastPlaylistFile
        If Not ActionList.DoesNameExist OrElse String.IsNullOrWhiteSpace(fileName) Then Return False

        Return SavePlaylist(fileName)
    End Function


    ''' <summary>
    ''' A loading step begins: the playlist, editing and settings commands are disabled until every step has ended.
    ''' </summary>
    ''' <remarks>UI thread. Each call needs one <see cref="EndPlaylistLoading"/>.</remarks>
    Private Sub BeginPlaylistLoading()
        mLoadingCount += 1
        IsPlaylistLoading = True
        CommandManager.InvalidateRequerySuggested()
    End Sub


    ''' <summary>
    ''' A loading step has ended: after the window has drawn its result (the rows of a new playlist), the commands come
    ''' back with the last step and the wait cursor goes.
    ''' </summary>
    ''' <remarks>
    ''' UI thread; the release runs at Loaded priority: after the layout and the rendering of the rows, before input and
    ''' before the results of the background work (Background priority).
    ''' </remarks>
    Private Sub EndPlaylistLoading()
        Dispatcher.BeginInvoke(
            DispatcherPriority.Loaded,
            New Action(
                Sub()
                    mLoadingCount -= 1
                    If mLoadingCount > 0 Then Return

                    IsPlaylistLoading = False
                    Mouse.OverrideCursor = Nothing
                    CommandManager.InvalidateRequerySuggested()
                    mLogger.Debug("Playlist loading ended, the commands are enabled again.")
                    mLoadTiming.CommandsEnabled()
                End Sub))
    End Sub


    ''' <summary>
    ''' Load the given playlist with the loading look: the commands disabled, the wait cursor and the message drawn
    ''' first, then the file read on the UI thread; the look ends once the rows are shown.
    ''' </summary>
    ''' <returns>The result of <see cref="LoadPlaylist"/>.</returns>
    Private Async Function LoadPlaylistAsync(fileName As String) As Task(Of Boolean)
        BeginPlaylistLoading()
        Mouse.OverrideCursor = Cursors.Wait
        MessageLog.ClearLog("Loading " & fileName, "Loading playlist")

        Try
            ' The requery queued before (Background priority) and the render pass it causes come first
            Await Dispatcher.Yield(DispatcherPriority.Background)

            Return LoadPlaylist(fileName)
        Finally
            EndPlaylistLoading()
        End Try
    End Function


    ''' <summary>
    ''' Load the given playlist; an empty one counts as loaded. The open playlist is replaced only when the file was
    ''' read. The caches of the open playlist are emptied only when the file was read.
    ''' </summary>
    ''' <param name="fileName">
    ''' File name to load. If loaded, the name is written into the configuration file and the recent playlists.
    ''' </param>
    ''' <returns>False if the file is missing or cannot be read; the open playlist then stays.</returns>
    ''' <remarks>Blocks the UI thread; call it through <see cref="LoadPlaylistAsync"/>.</remarks>
    Private Function LoadPlaylist(fileName As String) As Boolean
        mLogger.Information($"Loading playlist '{fileName}'.")
        mLoadTiming.Begin()

        Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

        If loaded Is Nothing Then
            ' The list that failed has mapped itself as the playlist
            ActionList.RegisterAsCurrent()
            mLogger.Warning($"Loading playlist '{fileName}' failed.")
            Return False
        End If

        PlaylistCaches.Clear()
        ActionList = loaded
        ResetPlayer()
        IsListModified = False

        mLogger.Information($"Loaded playlist '{fileName}', {loaded.Items.Count} items.")
        mLoadTiming.Shown()
        AppConfiguration.Instance.LastPlaylistFile = fileName
        AddToRecentPlaylists(fileName)

        Return True
    End Function


    ''' <summary>
    ''' Put the playlist on top of the recent playlists and into the recent list of the task bar's jump list.
    ''' </summary>
    ''' <remarks>A failure is logged and never stops the load or save that called.</remarks>
    Private Sub AddToRecentPlaylists(fileName As String)
        Try
            RecentPlaylists.Add(fileName, Date.UtcNow)
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            mLogger.Warning(ex, "Adding '{File}' to the recent playlists failed.", fileName)
        End Try

        Try
            System.Windows.Shell.JumpList.AddToRecentCategory(fileName)
        Catch ex As Exception When Not RepeatedErrorFilter.IsFatal(ex)
            mLogger.Warning(ex, "Adding '{File}' to the jump list failed.", fileName)
        End Try
    End Sub


    ''' <summary>
    ''' Ask for a playlist file and load it.
    ''' </summary>
    Private Async Function LoadPlaylistInteractiveAsync() As Task
        Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
            .DefaultExt = PlayerActionCollection.PlaylistDefaultExtension,
            .Filter = PlaylistExtensionFilter
        }

        ' Show open file dialog box
        Dim result? As Boolean = dlg.ShowDialog()

        ' Process open file dialog box results; the show may have been started (by voice) meanwhile
        If result <> True OrElse IsShowRunning Then Return

        Await LoadPlaylistAsync(dlg.FileName)
    End Function


    ''' <summary>
    ''' Save the current playlist to the given file.
    ''' </summary>
    Private Function SavePlaylist(fileName As String) As Boolean
        Try
            If File.Exists(fileName) Then
                Dim backupName As String = fileName + ".bak"
                File.Delete(backupName)
                File.Move(fileName, backupName)
            End If

            Using writer = File.Open(fileName, FileMode.Create, FileAccess.Write)
                ActionList.Save(writer, fileName)
                IsListModified = False
                mLogger.Information($"Saved playlist '{fileName}', {ActionList.Items.Count} items.")

                Return True
            End Using

        Catch ex As Exception
            MessageLogger.LogFileError("Error saving playlist: {0}", ex.Message)
            mLogger.Warning(ex, $"Saving playlist '{fileName}' failed.")
        End Try

        Return False
    End Function


    ''' <summary>
    ''' Return False if saving was cancelled or failed.
    ''' </summary>
    Private Function SavePlaylistInteractive() As Boolean
        Static isSaving As Boolean = False

        ' Reentrance protection
        If isSaving Then Return False
        isSaving = True

        ' Configure save file dialog box
        Dim dlg As New Microsoft.Win32.SaveFileDialog() With {
            .FileName = ActionList.Name,
            .DefaultExt = PlayerActionCollection.PlaylistDefaultExtension,
            .Filter = PlaylistExtensionFilter
        }

        ' Show save file dialog box
        Dim result? As Boolean = dlg.ShowDialog()
        isSaving = False

        ' Process save file dialog box results
        If result <> True Then Return False

        ' The file becomes the target of the automatic save only once it holds the playlist
        If Not SavePlaylist(dlg.FileName) Then Return False

        AppConfiguration.Instance.LastPlaylistFile = dlg.FileName
        AddToRecentPlaylists(dlg.FileName)

        Return True
    End Function


    ''' <summary>
    ''' Whether the playlist may be replaced (load, new, recent playlists): not while the show runs or a playlist is
    ''' being loaded.
    ''' </summary>
    Private Sub PlaylistReplacementCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = Not IsPlaylistLocked
    End Sub


    ''' <summary>
    ''' The commands of the tool bar that need no other condition: not while a playlist is being loaded.
    ''' </summary>
    Private Sub NotLoadingCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = Not IsPlaylistLoading
    End Sub


    ''' <summary>
    ''' The save question, the file dialog and the load; the commands stay disabled from the press until the rows are
    ''' shown.
    ''' </summary>
    Private Async Sub LoadPlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If IsPlaylistLocked Then Return

        BeginPlaylistLoading()

        Try
            If Not CanProceedWithReplacement() Then Return

            Await LoadPlaylistInteractiveAsync()
            SetPlaylistInFocus()
        Finally
            EndPlaylistLoading()
        End Try
    End Sub


    Private Sub SavePlaylistCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = Not IsPlaylistLoading
    End Sub


    Private Sub SavePlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        SavePlaylistInteractive()
        SetPlaylistInFocus()
    End Sub

#End Region


#Region " Recent playlists commands "

    ''' <summary>
    ''' Show the recent playlists for the keyboard (Ctrl+Shift+O, voice "Recent playlists").
    ''' </summary>
    Private Sub ShowRecentPlaylistsCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        RaiseEvent RecentPlaylistsShowRequested(Me, EventArgs.Empty)
        IsRecentPlaylistsOpen = True
    End Sub


    ''' <summary>
    ''' Whether the recent playlist of the parameter can be loaded: not the open one, not while the show runs; a number
    ''' (voice) only while the list is shown.
    ''' </summary>
    Private Sub LoadRecentPlaylistCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        Dim item = GetRecentPlaylist(args.Parameter)
        args.CanExecute = Not IsPlaylistLocked AndAlso item IsNot Nothing AndAlso Not item.IsCurrent
    End Sub


    ''' <summary>
    ''' Load a recent playlist: the file is looked for (away from the UI thread, for a limited time), then the save
    ''' question, then the load. A file not found is told in the message list and marked; nothing is replaced.
    ''' </summary>
    ''' <remarks>
    ''' The parameter is the <see cref="RecentPlaylist"/> or its number. The commands stay disabled from the click until
    ''' the rows are shown.
    ''' </remarks>
    Private Async Sub LoadRecentPlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetRecentPlaylist(args.Parameter)
        If item Is Nothing OrElse item.IsCurrent OrElse IsPlaylistLocked Then Return

        IsRecentPlaylistsOpen = False
        BeginPlaylistLoading()

        Try
            Dim fileName = item.Path
            Dim exists = Await Task.Run(Function() BoundedFileCheck.Default.Exists(fileName))

            ' The show may have been started meanwhile
            If IsShowRunning Then Return

            If Not exists.GetValueOrDefault() Then
                item.IsAvailable = False
                MessageLog.LogFileError("Playlist not found: {0}", fileName)
                Return
            End If

            item.IsAvailable = True
            If Not CanProceedWithReplacement() OrElse IsShowRunning Then Return

            Await LoadPlaylistAsync(fileName)
            SetPlaylistInFocus()
        Finally
            EndPlaylistLoading()
        End Try
    End Sub


    Private Sub RemoveRecentPlaylistCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        Dim item = GetRecentPlaylist(args.Parameter)
        args.CanExecute = item IsNot Nothing AndAlso Not item.IsCurrent
    End Sub


    ''' <summary>
    ''' Take the playlist out of the recent playlists; the file is not touched.
    ''' </summary>
    Private Sub RemoveRecentPlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetRecentPlaylist(args.Parameter)
        If item Is Nothing OrElse item.IsCurrent Then Return

        RecentPlaylists.Remove(item.Path)
        UpdateRecentVoiceNumbers()
    End Sub


    Private Sub PinRecentPlaylistCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = GetRecentPlaylist(args.Parameter) IsNot Nothing
    End Sub


    ''' <summary>
    ''' Pin the recent playlist, or unpin a pinned one.
    ''' </summary>
    Private Sub PinRecentPlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetRecentPlaylist(args.Parameter)
        If item Is Nothing Then Return

        RecentPlaylists.Pin(item.Path, Not item.IsPinned, Date.UtcNow)
    End Sub


    ''' <summary>
    ''' The recent playlist a command acts on: the parameter itself (the view), or the playlist of the number in the
    ''' parameter while the list is shown (voice).
    ''' </summary>
    Private Function GetRecentPlaylist(parameter As Object) As RecentPlaylist
        Dim item = TryCast(parameter, RecentPlaylist)
        If item IsNot Nothing Then Return item

        Dim number As Integer
        If parameter Is Nothing OrElse Not IsRecentPlaylistsOpen Then Return Nothing
        If Not Integer.TryParse(CStr(parameter), number) Then Return Nothing

        Return RecentPlaylists.FindByNumber(number)
    End Function


    ''' <summary>
    ''' Give the speech recognition the numbers of the recent playlists while they are shown, none otherwise.
    ''' </summary>
    ''' <remarks>Only when voice control is on and the count changed: a new grammar is not free.</remarks>
    Private Sub UpdateRecentVoiceNumbers()
        Dim count = GetRecentVoiceCount()
        If count = mRecentVoiceCount Then Return

        mRecentVoiceCount = count
        If Not InterfaceMapper.GetImplementation(Of IVoiceConfiguration)().IsVoiceControlEnabled Then Return

        RestartVoiceControl()
    End Sub


    ''' <summary>
    ''' The numbers of recent playlists a spoken number can load: those shown while the list is open, else none.
    ''' </summary>
    Private Function GetRecentVoiceCount() As Integer
        Return If(IsRecentPlaylistsOpen, RecentPlaylists.NumberedCount, 0)
    End Function

#End Region


#Region " Playlist modification utility "

    ''' <summary>
    ''' Upon an action property change, save the playlist if required.
    ''' </summary>
    ''' <remarks>
    ''' Can come from a non-UI thread.
    ''' </remarks>
    Private Sub ActionListPropertyChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles mActionList.PropertyChanged
        Dim pargs = CType(args, PlayerNotifyPropertyChangedEventArgs)
        If Not PlayerActionCollection.CanAffectXml(pargs) Then Return

        Dispatcher.BeginInvoke(Sub()
                                   If My.Settings.SavePlaylistOnChange Then
                                       SaveSilentlyOrAsk(False)
                                   Else
                                       IsListModified = True
                                   End If
                               End Sub)
    End Sub


    ''' <summary>
    ''' Upon any change, save the playlist if required and adjust it.
    ''' </summary>
    ''' <remarks>
    ''' Can come from a non-UI thread.
    ''' </remarks>
    Private Sub ActionListChangedHandler(sender As Object, args As NotifyCollectionChangedEventArgs) Handles mActionList.CollectionChanged
        Dim pargs = CType(args, PlayerNotifyCollectionChangedEventArgs)

        Dispatcher.BeginInvoke(
            Sub()
                If ActionList.IsSaveNeeded AndAlso PlayerActionCollection.CanAffectXml(pargs) Then
                    If Not My.Settings.SavePlaylistOnChange Then
                        IsListModified = True
                    ElseIf Not PlayerActionCollection.IsMeasuredPeak(pargs) Then
                        SaveSilentlyOrAsk(False)
                    End If
                End If

                If PlayerActionCollection.CanAffectStructure(pargs) Then
                    RestartVoiceControl()
                End If

                ' A mark set or removed by the lane (a binding, not a command) enables or disables the mark commands
                If pargs.ChangedProperty?.Name = NameOf(PlayerAction.HasPlayFromPosition) Then
                    CommandManager.InvalidateRequerySuggested()
                End If

                UpdateAddPlacement()
            End Sub)
    End Sub


    ''' <summary>
    ''' If idx is greater or equal to zero, add the item at the specified index
    ''' (that corresponds to inserting it before the cursor).
    ''' If less than zero, add to the end (no selection).
    ''' </summary>
    Private Sub AddItemToList(idx As Integer, act As PlayerAction)
        If idx < 0 Then
            ActionList.Items.Add(act)
        Else
            ActionList.Items.Insert(idx, act)
        End If

        Playlist.SelectedItem = act
    End Sub


    ''' <summary>
    ''' Ask for audio files and add them as one block, in the dialog's order.
    ''' </summary>
    ''' <param name="parameter">The add command's parameter: an <see cref="AddPlaces"/> or Nothing</param>
    Private Sub AddFilesToPlaylist(parameter As Object)
        CloseAddFlyouts()

        Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
            .DefaultExt = AudiofileDefaultExtension,
            .Filter = AudiofileExtensionFilter,
            .Multiselect = True
        }

        ' Show open file dialog box
        Dim result? As Boolean = dlg.ShowDialog()

        ' Process open file dialog box results
        If result <> True Then
            SetPlaylistInFocus()
            Return
        End If

        Dim actions = (From fileName In dlg.FileNames Select New PlayerActionFile(fileName)).ToArray()

        For Each act In actions
            act.AfterLoad(String.Empty)
        Next

        AddActionsToPlaylist(parameter, actions)
    End Sub


    ''' <summary>
    ''' Add the actions as one block at the place named by the parameter or at the default place; the last one is
    ''' selected, focused and brought into view.
    ''' </summary>
    ''' <param name="parameter">The add command's parameter: an <see cref="AddPlaces"/> or Nothing</param>
    Private Sub AddActionsToPlaylist(parameter As Object, ParamArray actions() As PlayerAction)
        CloseAddFlyouts()

        Dim lastIdx = mAddPlacement.Insert(ActionList.Items, actions, parameter, Playlist.SelectedIndex)
        If lastIdx < 0 Then Return

        Dim firstIdx = lastIdx - actions.Length + 1

        For i = 0 To actions.Length - 1
            mLogger.Information($"Added item '{actions(i).Name}' at index {firstIdx + i}.")
        Next

        Dim lastAction = actions.Last()
        Playlist.SelectedItem = lastAction

        ' The new row has no container before the next layout
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                               New Action(Sub()
                                              Playlist.BringItemToView(lastAction)
                                              SetPlaylistInFocus()
                                          End Sub))

        If Not My.Settings.SavePlaylistOnChange Then
            IsListModified = True
        End If
    End Sub


    ''' <summary>
    ''' Close the flyouts of the add bar: an add by key or voice closes an open one.
    ''' </summary>
    Private Sub CloseAddFlyouts()
        For Each btn In GetAddFlyoutButtons()
            btn.CloseFlyout()
        Next
    End Sub


    ''' <summary>
    ''' The add button of the add bar; empty before the window's content is created.
    ''' </summary>
    Private Function GetAddFlyoutButtons() As IEnumerable(Of AddFlyoutButton)
        If AddItemButton Is Nothing Then Return Enumerable.Empty(Of AddFlyoutButton)()

        Return {AddItemButton}
    End Function


    ''' <summary>
    ''' Mark in the playlist where the next add lands: while a flyout is open (the place under the pointer or the
    ''' keyboard cursor, else the default place), while a group button shows its tool tip or has the keyboard focus,
    ''' and for a moment after a key or a voice command changed the default place.
    ''' </summary>
    Private Sub UpdateAddMark()
        If Playlist Is Nothing Then Return

        Dim buttons = GetAddFlyoutButtons().ToList()
        Dim openButton = buttons.FirstOrDefault(Function(b) b.IsFlyoutOpen)
        Dim markIndex = -1

        If openButton IsNot Nothing Then
            markIndex = mAddPlacement.GetIndex(openButton.PreviewParameter)
        ElseIf mAddMarkTimer.IsEnabled OrElse buttons.Any(Function(b) b.IsHinting) Then
            markIndex = mAddPlacement.DefaultIndex
        End If

        Playlist.AddMarkIndex = markIndex
    End Sub


    ''' <summary>
    ''' An add command can execute unless it names "before" or "after" while nothing is selected, or a playlist is
    ''' being loaded.
    ''' </summary>
    Private Sub AddCommandCanExecute(args As CanExecuteRoutedEventArgs)
        args.CanExecute = Not IsPlaylistLoading AndAlso
            AddPlacement.CanAdd(args.Parameter, Playlist.SelectedIndex, ActionList.Items.Count)
    End Sub


    ''' <summary>
    ''' Give the placement the selected index and the length of the list.
    ''' </summary>
    Private Sub UpdateAddPlacement()
        If Playlist Is Nothing Then Return

        Dim hadSelection = mAddPlacement.HasSelection
        mAddPlacement.Update(Playlist.SelectedIndex, ActionList.Items.Count)

        ' A selection changed by voice or UI Automation comes without input: "before" and "after" follow it at once
        If mAddPlacement.HasSelection <> hadSelection Then
            CommandManager.InvalidateRequerySuggested()
        End If
    End Sub

#End Region


#Region " Playlist modification commands: move, remove, change elements "

    ''' <summary>
    ''' List modifications cannot be executed without a selection or while a playlist is being loaded.
    ''' </summary>
    Private Sub ListModificationCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        HasSelectionCommandCanExecute(args)
        args.CanExecute = args.CanExecute AndAlso Not IsPlaylistLoading
    End Sub


    Private Sub DeleteFileCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim delIdx = Playlist.SelectedIndex
        Dim delList = New List(Of PlayerAction)(Playlist.SelectedItems.Cast(Of PlayerAction)())
        Dim delNames = String.Join(vbCrLf, From di In delList Select di.Name)
        Dim str = String.Format("Delete this action?{0}{0}{1}", vbCrLf, delNames)

        ' "No" is the default: Space (the "Next" key) and Enter must not delete during a show
        Dim result = MessageBox.Show(str, AppConfiguration.AppName, MessageBoxButton.YesNo, MessageBoxImage.None,
                                     MessageBoxResult.No)
        If result <> MessageBoxResult.Yes Then Return

        Dim disabled = ActionList.Delete(delList)

        For Each delElem In disabled
            mLogger.Information($"Disabled item '{delElem.Name}': it referred to a deleted track.")
        Next

        For Each delElem In delList
            mLogger.Information($"Deleted item '{delElem.Name}'.")

            Dim asFile = TryCast(delElem, PlayerActionFile)
            If asFile IsNot Nothing Then
                FileCache.Instance.EraseEntry(asFile.AbsFileToPlay)
            End If
        Next

        If delIdx >= Playlist.Items.Count Then delIdx = Playlist.Items.Count - 1
        Playlist.SelectedIndex = delIdx
    End Sub


    Private Sub ListItemUpCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim curIdx = Playlist.SelectedIndex
        If curIdx > 0 Then
            MoveListItem(curIdx, curIdx - 1)
        End If
    End Sub


    Private Sub ListItemDownCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim curIdx = Playlist.SelectedIndex
        If curIdx >= 0 AndAlso curIdx < ActionList.Items.Count - 1 Then
            MoveListItem(curIdx, curIdx + 1)
        End If
    End Sub


    ''' <summary>
    ''' Move an action of the playlist and select it. The action is put back even when a listener of the removal fails,
    ''' so that the automatic save cannot write the list without it.
    ''' </summary>
    Private Sub MoveListItem(fromIdx As Integer, toIdx As Integer)
        Dim elem = ActionList.Items(fromIdx)

        Try
            ActionList.Items.RemoveAt(fromIdx)
        Finally
            If Not ActionList.Items.Contains(elem) Then
                ActionList.Items.Insert(toIdx, elem)
            End If
        End Try

        Playlist.SelectedIndex = toIdx
        mLogger.Information($"Moved item '{elem.Name}' from index {fromIdx} to {toIdx}.")
    End Sub


    Private Sub ReplaceFileCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = Not IsPlaylistLoading
    End Sub


    ''' <summary>
    ''' Open a replacement dialog, replace file upon success.
    ''' </summary>
    Private Sub ReplaceFileCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetSelectedItem(Of PlayerActionFile)(args.Parameter)
        If item Is Nothing Then Return

        Dim dlg As New Microsoft.Win32.OpenFileDialog() With {
            .DefaultExt = AudiofileDefaultExtension,
            .Filter = AudiofileExtensionFilter
        }

        If Not String.IsNullOrEmpty(item.AbsFileToPlay) Then
            dlg.InitialDirectory = Path.GetDirectoryName(item.AbsFileToPlay)
            dlg.FileName = item.ShortFileName
        End If

        ' Show open file dialog box 
        Dim result? As Boolean = dlg.ShowDialog()

        ' Process open file dialog box results 
        If result <> True Then Return

        FileCache.Instance.EraseEntry(dlg.FileName)
        WaveformStorage.Forget(dlg.FileName)
        item.FileToPlay = dlg.FileName
        item.FileTimestamp = Date.MinValue
        item.IsLoadingFailed = True ' To re-calculate duration
        mLogger.Information($"Replaced file in item '{item.Name}' to '{dlg.FileName}'.")
        item.AfterLoad(String.Empty)

        WaveformStorage.ForceUpdate(dlg.FileName, Dispatcher)
    End Sub


    ''' <summary>
    ''' Count the stop of the file action in the next kind (from start, length, from end); the stop stays where it is.
    ''' </summary>
    Private Sub NextStopKindCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        GetSelectedItem(Of PlayerActionFile)(args.Parameter)?.SelectNextStopKind()
    End Sub

#End Region


#Region " Playlist modification commands: add elements "

    Private Sub AddFilesCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        AddCommandCanExecute(args)
    End Sub


    Private Sub AddFilesCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        AddFilesToPlaylist(args.Parameter)
    End Sub


    Private Sub AddAutoVolumeCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        AddCommandCanExecute(args)
    End Sub


    Private Sub AddAutoVolumeCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        AddActionsToPlaylist(args.Parameter, New PlayerActionEffect(GeneratedVolumeAutomationTypes.FadeOut))
    End Sub


    Private Sub AddAutoPanningCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        AddCommandCanExecute(args)
    End Sub


    Private Sub AddAutoPanningCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        AddActionsToPlaylist(args.Parameter, PlayerActionPanningAutomation.CreateDefault())
    End Sub


    Private Sub AddPowerPointCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        AddCommandCanExecute(args)
    End Sub


    Private Sub AddPowerPointCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        AddActionsToPlaylist(args.Parameter, New PlayerActionPowerPoint())
    End Sub


    Private Sub AddTextCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        AddCommandCanExecute(args)
    End Sub


    Private Sub AddTextCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        AddActionsToPlaylist(args.Parameter, New PlayerActionText())
    End Sub


    Private Sub AddCommentCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        AddCommandCanExecute(args)
    End Sub


    Private Sub AddCommentCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        AddActionsToPlaylist(args.Parameter, New PlayerActionComment())
    End Sub


    Private Sub AddPlaceBeforeCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        SetDefaultAddPlace(AddPlaces.Before, CommandMessages.AddPlaceBefore)
    End Sub


    Private Sub AddPlaceAfterCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        SetDefaultAddPlace(AddPlaces.After, CommandMessages.AddPlaceAfter)
    End Sub


    Private Sub AddPlaceEndCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        SetDefaultAddPlace(AddPlaces.End, CommandMessages.AddPlaceEnd)
    End Sub


    ''' <summary>
    ''' Set the default place of new actions (key or voice), answer by speech and return to the playlist.
    ''' </summary>
    Private Sub SetDefaultAddPlace(place As AddPlaces, message As CommandMessages)
        mAddPlacement.DefaultPlace = place
        mLogger.Information($"New actions go to place {place}.")
        MessageLog.LogCommandExecuted(message)
        SetPlaylistInFocus()

        ' The visible answer: the mark at the new place for a moment
        mAddMarkTimer.Stop()
        mAddMarkTimer.Start()
        UpdateAddMark()
    End Sub


    ''' <summary>
    ''' A flyout of the add bar opened, closed, previews another place, or a group button shows its tool tip.
    ''' </summary>
    Private Sub AddFlyoutStateChangedHandler(sender As Object, args As RoutedEventArgs)
        UpdateAddMark()
    End Sub


    Private Sub AddMarkTimerTickHandler(sender As Object, args As EventArgs) Handles mAddMarkTimer.Tick
        mAddMarkTimer.Stop()
        UpdateAddMark()
    End Sub


    ''' <summary>
    ''' Ctrl+Shift+O or the voice command: the recent playlists open for the keyboard.
    ''' </summary>
    Private Sub RecentPlaylistsShowRequestedHandler(sender As Object, args As EventArgs) Handles Me.RecentPlaylistsShowRequested
        LoadPlaylistButton.OpenFlyout(True)
    End Sub

#End Region


#Region " Playlist modification commands: volume and location "

    ''' <summary>
    ''' Whether a volume command may be executed.
    ''' </summary>
    Private Sub VolumeCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        HasSelectionCommandCanExecute(args)
    End Sub


    ''' <summary>
    ''' Whether "Set max volume" may be executed: for the file the editor's button passes, or for the selection.
    ''' </summary>
    Private Sub MaxVolumeCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        If TypeOf args.Parameter Is PlayerActionFile Then
            args.CanExecute = True
            Return
        End If

        HasSelectionCommandCanExecute(args)
    End Sub


    ''' <summary>
    ''' Whether a panning command may be executed.
    ''' </summary>
    Private Sub PanningCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        HasSelectionCommandCanExecute(args)
    End Sub


    ''' <summary>
    ''' Whether a 3D positioning command may be executed.
    ''' </summary>
    Private Sub CoordinateCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        HasSelectionCommandCanExecute(args)
    End Sub


    ''' <summary>
    ''' Make the selected action louder against all the others by one step (raise it, or lower the others).
    ''' </summary>
    Private Sub RelativeVolumeUpCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim curAct = GetSelectedItem(Of PlayerAction)(Playlist.SelectedItem)
        If curAct Is Nothing Then Return

        Dim relVol As New RelativeVolume(curAct, Playlist.Items.OfType(Of PlayerAction)())
        relVol.StepUp(AppConfiguration.Instance.VolumeStep)
        MessageLog.LogCommandExecuted(CommandMessages.RelativeVolumeSet, relVol.SelectedFactor, relVol.OthersFactor)
    End Sub


    ''' <summary>
    ''' Make the selected action softer against all the others by one step (raise the others, or lower it).
    ''' </summary>
    Private Sub RelativeVolumeDownCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim curAct = GetSelectedItem(Of PlayerAction)(Playlist.SelectedItem)
        If curAct Is Nothing Then Return

        Dim relVol As New RelativeVolume(curAct, Playlist.Items.OfType(Of PlayerAction)())
        relVol.StepDown(AppConfiguration.Instance.VolumeStep)
        MessageLog.LogCommandExecuted(CommandMessages.RelativeVolumeSet, relVol.SelectedFactor, relVol.OthersFactor)
    End Sub


    ''' <summary>
    ''' Test a logical channel (command parameter).
    ''' </summary>
    Private Sub PlaySampleCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim logCh = CType(args.Parameter, Integer)
        If logCh = 0 Then Return

        Dim ch = InterfaceMapper.GetImplementation(Of IAudioChannelStorage)().Logical.Channel(logCh)
        If ch Is Nothing Then Return

        If ch.IsActive Then
            ch.StopTestSound()
        Else
            ch.PlayTestSound()
        End If
    End Sub


    ''' <summary>
    ''' Set the volume to the maximum before clipping.
    ''' </summary>
    Private Sub MaxVolumeCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        ' The editor's button passes the item it shows ("Follow" may show another than the selection); the voice command none
        Dim item = GetSelectedItem(Of PlayerActionFile)(If(args.Parameter, Playlist.SelectedItem))
        If item Is Nothing Then Return

        Dim maxSample = WaveformStorage.GetMaxSample(item.AbsFileToPlay)
        item.Volume = If(maxSample = 0, 1, 1 / maxSample)
    End Sub


    ''' <summary>
    ''' Raise the volume.
    ''' </summary>
    Private Sub VolumeUpCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetSelectedItem(Of IVolumeController)(Playlist.SelectedItem)
        If item Is Nothing Then Return

        item.Volume += AppConfiguration.Instance.VolumeStep
        MessageLog.LogCommandExecuted(CommandMessages.VolumeSet, item.Volume)
    End Sub


    ''' <summary>
    ''' Lower the volume.
    ''' </summary>
    Private Sub VolumeDownCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetSelectedItem(Of IVolumeController)(Playlist.SelectedItem)
        If item Is Nothing Then Return

        item.Volume -= AppConfiguration.Instance.VolumeStep
        MessageLog.LogCommandExecuted(CommandMessages.VolumeSet, item.Volume)
    End Sub


    ''' <summary>
    ''' Move panning to the left.
    ''' </summary>
    Private Sub PanningLeftCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetSelectedItem(Of PlayerActionFile)(Playlist.SelectedItem)
        If item Is Nothing Then Return

        StepBalance(item, -AppConfiguration.Instance.PanningStep)
    End Sub


    ''' <summary>
    ''' Move panning to the right.
    ''' </summary>
    Private Sub PanningRightCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetSelectedItem(Of PlayerActionFile)(Playlist.SelectedItem)
        If item Is Nothing Then Return

        StepBalance(item, AppConfiguration.Instance.PanningStep)
    End Sub


    ''' <summary>
    ''' Switch the file to panning and move its balance by the step, stopping at full left and full right (a saved
    ''' balance outside them is brought in).
    ''' </summary>
    Private Sub StepBalance(item As PlayerActionFile, delta As Double)
        item.SoundPositionMode = SoundPositionModes.Panning
        item.Balance = RangeLimitConverter.Limit(item.Balance + delta, -1, 1)
        MessageLog.LogCommandExecuted(CommandMessages.PanningSet, item.Balance)
    End Sub


    ''' <summary>
    ''' Move position to the left.
    ''' </summary>
    Private Sub CoordinateXDownCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MovePosition("CoordinateXDownCommand", CommandMessages.CoordinateXSet)
    End Sub


    ''' <summary>
    ''' Move position to the right.
    ''' </summary>
    Private Sub CoordinateXUpCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MovePosition("CoordinateXUpCommand", CommandMessages.CoordinateXSet)
    End Sub


    ''' <summary>
    ''' Move position forward, to the front (+Y).
    ''' </summary>
    Private Sub CoordinateYDownCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MovePosition("CoordinateYDownCommand", CommandMessages.CoordinateYSet)
    End Sub


    ''' <summary>
    ''' Move position back (-Y).
    ''' </summary>
    Private Sub CoordinateYUpCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MovePosition("CoordinateYUpCommand", CommandMessages.CoordinateYSet)
    End Sub


    ''' <summary>
    ''' Move position down.
    ''' </summary>
    Private Sub CoordinateZDownCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MovePosition("CoordinateZDownCommand", CommandMessages.CoordinateZSet)
    End Sub


    ''' <summary>
    ''' Move position up.
    ''' </summary>
    Private Sub CoordinateZUpCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MovePosition("CoordinateZUpCommand", CommandMessages.CoordinateZSet)
    End Sub


    ''' <summary>
    ''' Move the selected file one step by the position command and say the new coordinate.
    ''' </summary>
    Private Sub MovePosition(commandName As String, message As CommandMessages)
        Dim item = GetSelectedItem(Of PlayerActionFile)(Playlist.SelectedItem)
        If item Is Nothing Then Return

        Dim value = PositionMoves.Apply(item, commandName, AppConfiguration.Instance.CoordinateStep)
        MessageLog.LogCommandExecuted(message, value)
    End Sub

#End Region


#Region " Playlist modification commands "

    Private Sub HasSelectionCommandCanExecute(args As CanExecuteRoutedEventArgs)
        args.CanExecute = (Playlist IsNot Nothing AndAlso Playlist.SelectedItems.Count > 0)
    End Sub


    Private Sub IsSelectionPlayableCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        HasSelectionCommandCanExecute(args)

        If args.CanExecute Then
            Dim act = TryCast(Playlist.SelectedItem, PlayerAction)
            args.CanExecute = act IsNot Nothing AndAlso act.CanExecute
        End If
    End Sub


    Private Sub IsSelectionPlayableMainCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        IsSelectionPlayableCommandCanExecute(sender, args)

        If args.CanExecute Then
            args.CanExecute = CType(Playlist.SelectedItem, PlayerAction).ExecutionType <> ExecutionTypes.Parallel
        End If
    End Sub


    Private Sub HasActiveActionCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = ReplayAction IsNot Nothing
    End Sub


    Private Sub HasNextActionCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = NextAction IsNot Nothing
    End Sub


    Private Sub IsPlayingCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = mAudioMgr.IsPlaying
    End Sub


    Private Sub IsResumeCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = mAudioMgr.IsActive AndAlso mAudioMgr.IsManuallyPaused
    End Sub


    ''' <summary>
    ''' Replace the playlist by a new one without a file, after the save question for unsaved changes.
    ''' </summary>
    Private Sub NewPlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If IsPlaylistLocked OrElse Not CanProceedWithReplacement() OrElse IsShowRunning Then Return

        ActionList = New PlayerActionCollection()
        AppConfiguration.Instance.LastPlaylistFile = String.Empty
        PlaylistCaches.Clear()
        ResetPlayer()
        IsListModified = False
    End Sub


    Private Sub SetActiveCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = CType(Playlist.SelectedItem, PlayerAction)
        SetItemActiveAndPlay(item, ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected)
        LogStarted(item, ManualStarts.PlaySelected)
    End Sub


    Private Sub StopActionCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = CType(Playlist.SelectedItem, PlayerAction)
        mAudioMgr.StopSingle(item)
        MessageLog.LogCommandExecuted(CommandMessages.Stopped, item.Name)
    End Sub


    Private Sub SetNextCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = CType(Playlist.SelectedItem, PlayerAction)
        NextAction = item
        mAudioMgr.SetNextAction(item)
    End Sub


    ''' <summary>
    ''' Select action by index.
    ''' </summary>
    Private Sub SelectActionCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim selIdx = Integer.Parse(CStr(args.Parameter)) - 1
        If selIdx < 0 OrElse selIdx >= Playlist.Items.Count() Then Return

        Playlist.SelectedIndex = selIdx
        Dim act As PlayerAction = CType(Playlist.SelectedItem, PlayerAction)
        Playlist.BringItemToView(act)
        MessageLog.LogCommandExecuted(CommandMessages.Selected, selIdx + 1, act.Name)
    End Sub


    ''' <summary>
    ''' Execute action by index.
    ''' </summary>
    Private Sub ExecuteActionCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        SelectActionCommandExecuted(sender, args)
        SetActiveCommandExecuted(sender, args)
    End Sub


    ''' <summary>
    ''' Handle inserts from drag-and-drop. A moved action is put back even when a listener of its removal fails, so that
    ''' the automatic save cannot write the list without it.
    ''' </summary>
    Private Sub InsertItemHandler(sender As Object, args As InsertItemsEventArgs) Handles Playlist.InsertItems
        Dim idx = args.InsertIndex

        For Each item In args.ItemList
            Dim fromIdx = ActionList.Items.IndexOf(item)
            If fromIdx >= 0 AndAlso fromIdx < idx Then
                idx -= 1
            End If

            Try
                If fromIdx >= 0 Then
                    ' Move - delete it first
                    ActionList.Items.RemoveAt(fromIdx)
                End If
            Finally
                If Not ActionList.Items.Contains(item) Then
                    AddItemToList(idx, item)
                End If
            End Try

            ' Index -1 shall stay -1
            If idx >= 0 Then idx += 1
        Next
    End Sub


    ''' <summary>
    ''' Handle selection change - show the selected action in details.
    ''' </summary>
    Private Sub SelectionChangedHandler(sender As Object, args As SelectionChangedEventArgs) Handles Playlist.SelectionChanged
        FollowActionType = FollowActionTypes.None

        If args.AddedItems.IsEmpty() Then
            ActionControl.Action = PlayerAction.PlaceHolder
        Else
            ActionControl.Action = args.AddedItems.OfType(Of PlayerAction)().LastOrDefault()
        End If

        UpdateAddPlacement()
    End Sub


    Private Sub WhatCanISayCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim commands = mVoiceControl.VoiceOperationList.
            Where(Function(v) v.Setting.IsEnabled AndAlso Not v.Definition.Flags.HasFlag(CommandFlags.HideFromList)).
            Select(Function(v)
                       Dim phrases = String.Join(" or ", v.Setting.GetPhrases())

                       If v.Definition.ParameterType = CommandParameterTypes.None Then Return phrases

                       Dim count = v.Definition.GetIndexCount(ActionList.MaxParallels, ActionList.Items.Count,
                                                              GetRecentVoiceCount())

                       Return If(count > 0, $"{phrases} 1 to {count}".Trim(), "")
                   End Function)

        Dim str = String.Join(", ", commands)
        MessageLog.LogVoiceInfo(VoiceMessages.YieldCommandList, str)
    End Sub


    Private Sub ListTriggersCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MessageLog.LogVoiceInfo(VoiceMessages.YieldTriggerList)
    End Sub

#End Region


#Region " Focus "

    ''' <summary>
    ''' Make sure Playlist is in focus to accept key commands.
    ''' </summary>
    Private Sub SetPlaylistInFocus()
        Playlist.SetFocusToMe()
    End Sub

#End Region


#Region " Speech recognition events "

    ''' <summary>
    ''' Change IsSoundComing.
    ''' </summary>
    Private Sub VoiceControlPropertyChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles mVoiceControl.PropertyChanged
        If args.PropertyName <> PropertyChangedHelper.GetPropertyName(Function() mVoiceControl.IsSoundComing) Then Return

        Dispatcher.BeginInvoke(Sub() IsSoundComing = mVoiceControl.IsSoundComing)
    End Sub


    ''' <summary>
    ''' Build the grammar again: the parallels and actions of the playlist, the recent playlists while shown.
    ''' </summary>
    Private Sub RestartVoiceControl()
        mVoiceControl?.Restart(ActionList.MaxParallels, ActionList.Items.Count, GetRecentVoiceCount())
    End Sub

#End Region


#Region " Message list events "

    ''' <summary>
    ''' Write the warnings and errors of the message list to the log.
    ''' </summary>
    Private Sub MessageShownHandler(sender As Object, args As MessageShownEventArgs) Handles MessageLogger.MessageShown
        MessageListLog.Write(mLogger, args.Level, args.Text)
    End Sub

#End Region


#Region " Mouse event handlers "

    Private Shared Function GetActionFromEventSource(sender As Object) As PlayerAction
        Dim dc As Object = Nothing

        If TypeOf sender Is FrameworkElement Then
            dc = TryCast(sender, FrameworkElement).DataContext
        ElseIf TypeOf sender Is FrameworkContentElement Then
            dc = TryCast(sender, FrameworkContentElement).DataContext
        End If

        Return TryCast(dc, PlayerAction)
    End Function


    ''' <summary>
    ''' Handle mouse click - show the selected action in details
    ''' and turn off following.
    ''' </summary>
    Private Sub MouseDownHandler(sender As Object, args As MouseButtonEventArgs) Handles Playlist.PreviewMouseDown
        Dim item = GetActionFromEventSource(args.OriginalSource)

        ' Clicked in another area - ignore
        If item Is Nothing Then Return

        Playlist.SelectedItem = item

        If ActionControl.Action Is item Then Return

        FollowActionType = FollowActionTypes.None
        ActionControl.Action = item
    End Sub


    ''' <summary>
    ''' Set the selected action to play.
    ''' </summary>
    Private Sub ActionList_MouseDoubleClick(sender As Object, args As MouseButtonEventArgs)
        Dim item = GetActionFromEventSource(args.OriginalSource)

        SetItemActiveAndPlay(item, ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected, item.Equals(ReplayAction))
    End Sub

#End Region


#Region " Playlist operation commands "

    ''' <summary>
    ''' Reset the player's actions: everything stops, the text windows close, the slide show ends.
    ''' </summary>
    Private Sub ResetPlayer()
        mAudioMgr.Reset()

        ActionList.ArrangeStructure()
        FollowActionType = AppConfiguration.Instance.DefaultFollowAction
        PlayerActionText.Reset()
        PlayerActionPowerPoint.Reset()
    End Sub


    ''' <summary>
    ''' If the item is on the main line, set it to Active and start the playback.
    ''' If parallel, just start it.
    ''' </summary>
    ''' <param name="interrupt">
    ''' Whether the action is coming from UI and shall interrupt previous actions.
    ''' It is not, when it comes from Next button or a trigger.
    ''' </param>
    ''' <param name="command">The operator's command; it decides whether the mark is used</param>
    Private Sub SetItemActiveAndPlay(
        item As IPlayerAction,
        interrupt As ExecutionTypes,
        command As ManualStarts,
        Optional restart As Boolean = False
        )
        If item Is Nothing Then Return

        If restart Then
            mAudioMgr.Restart(item, ExecutionTypes.MainStopPrev, command)
        Else
            mAudioMgr.Play(item, interrupt, command)
        End If
    End Sub


    ''' <summary>
    ''' Confirm a manual start by voice, unless it begins at the mark: the playback library confirms that one itself.
    ''' </summary>
    Private Sub LogStarted(item As IPlayerAction, command As ManualStarts)
        Dim file = TryCast(item, PlayerActionFile)
        If file IsNot Nothing AndAlso AudioPlaybackLibrary.IsMarkUsedBy(command) AndAlso file.IsPlayFromPositionUsable Then Return

        MessageLog.LogCommandExecuted(CommandMessages.Started, item.Name)
    End Sub


    ''' <summary>
    ''' Play next main action; nothing when there is none.
    ''' Parallel actions are left untouched.
    ''' </summary>
    Private Sub PlayNextCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If NextAction Is Nothing Then Return

        SetItemActiveAndPlay(NextAction, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext)
        LogStarted(NextAction, ManualStarts.PlayNext)
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Play the current main action again (after pause).
    ''' Parallel actions are left untouched.
    ''' </summary>
    Private Sub PlayAgainCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If ReplayAction Is Nothing Then Return

        SetItemActiveAndPlay(ReplayAction, ExecutionTypes.MainStopAll, ManualStarts.PlayAgain, True)
        LogStarted(ReplayAction, ManualStarts.PlayAgain)
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Pause the main line, the parallels and the running texts; "Resume" continues them.
    ''' </summary>
    Private Sub PauseCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        mAudioMgr.PauseAll()
        MessageLog.LogCommandExecuted(CommandMessages.Paused)
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Resume what the pause has paused.
    ''' </summary>
    Private Sub ResumeCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        mAudioMgr.ResumeAll()
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' The media key Play/Pause: resume when paused, otherwise pause what plays.
    ''' </summary>
    Private Sub TogglePauseCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If mAudioMgr.IsActive AndAlso mAudioMgr.IsManuallyPaused Then
            ResumeCommandExecuted(sender, args)
        ElseIf mAudioMgr.IsPlaying Then
            PauseCommandExecuted(sender, args)
        End If
    End Sub


    ''' <summary>
    ''' Stop all sounds, reset the player state.
    ''' </summary>
    Private Sub ResetPlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MessageLog.ClearLog("Reset playlist", "Playlist reset")
        ResetPlayer()
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Start the playlist in passive mode, without anything been played back
    ''' unless specified by a clock or manual starts.
    ''' </summary>
    Private Sub StartPlaylistCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        MessageLog.ClearLog("Start playlist in passive mode", "Passive mode, waiting")
        mAudioMgr.StartWaiting()
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Start or stop the given parallel action.
    ''' </summary>
    Private Sub PlayStopParallelCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim parIdx = Integer.Parse(CStr(args.Parameter))
        If parIdx < 0 OrElse parIdx > ManualParallels.Count() Then Return

        If parIdx = 0 Then
            PlayNextCommandExecuted(sender, args)
        Else
            Dim act = ManualParallels(parIdx - 1)

            If act.IsPlaying Then
                mAudioMgr.StopSingle(act)
                MessageLog.LogCommandExecuted(CommandMessages.Stopped, act.Name)
            Else
                mAudioMgr.Play(act, ExecutionTypes.Parallel, ManualStarts.PlayParallel)
                LogStarted(act, ManualStarts.PlayParallel)
            End If
        End If
    End Sub

#End Region


#Region " Play from here mark commands "

    ''' <summary>
    ''' Whether the "set mark" command can execute: the editor button only where it sets the mark, keys and voice for
    ''' any file action, so that a refusal is told.
    ''' </summary>
    Private Sub SetPlayFromMarkCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = PlayFromMarkRules.CanExecuteSet(GetMarkCommandItem(args.Parameter), args.Parameter)
    End Sub


    ''' <summary>
    ''' Set the "play from here" mark of the file action at its playback position, or tell the operator why it cannot
    ''' be set.
    ''' </summary>
    Private Sub SetPlayFromMarkCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetMarkCommandItem(args.Parameter)
        If item Is Nothing Then Return
        If Not PlayFromMarkRules.SetAtPlayPosition(item, MessageLog) Then Return

        CommandManager.InvalidateRequerySuggested()
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Whether the file action has a mark to remove.
    ''' </summary>
    Private Sub RemovePlayFromMarkCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        Dim item = GetMarkCommandItem(args.Parameter)
        args.CanExecute = item IsNot Nothing AndAlso HasMark(item)
    End Sub


    ''' <summary>
    ''' Remove the "play from here" mark of the file action.
    ''' </summary>
    Private Sub RemovePlayFromMarkCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim item = GetMarkCommandItem(args.Parameter)
        If item Is Nothing OrElse Not HasMark(item) Then Return

        RemoveMark(item)
        CommandManager.InvalidateRequerySuggested()
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' Whether any file action of the playlist has a mark.
    ''' </summary>
    Private Sub RemoveAllPlayFromMarksCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = GetMarkedItems().Any()
    End Sub


    ''' <summary>
    ''' Remove the "play from here" marks of all file actions.
    ''' </summary>
    Private Sub RemoveAllPlayFromMarksCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        RemoveAllMarks(GetMarkedItems().ToList())
        CommandManager.InvalidateRequerySuggested()
        SetPlaylistInFocus()
    End Sub


    ''' <summary>
    ''' The file action a mark command acts on: the command parameter (editor buttons)
    ''' or the selected item (keys, voice).
    ''' </summary>
    Private Function GetMarkCommandItem(parameter As Object) As PlayerActionFile
        If Playlist Is Nothing OrElse ActionControl Is Nothing Then Return Nothing

        Return GetSelectedItem(Of PlayerActionFile)(If(parameter, Playlist.SelectedItem))
    End Function


    ''' <summary>
    ''' File actions of the playlist that have a mark.
    ''' </summary>
    Private Function GetMarkedItems() As IEnumerable(Of PlayerActionFile)
        If ActionList Is Nothing Then Return Enumerable.Empty(Of PlayerActionFile)()

        Return ActionList.Items.OfType(Of PlayerActionFile)().Where(Function(a) HasMark(a))
    End Function


    ''' <summary>
    ''' Whether the file action has a "play from here" mark.
    ''' </summary>
    Private Shared Function HasMark(item As PlayerActionFile) As Boolean
        Return item.HasPlayFromPosition
    End Function


    ''' <summary>
    ''' Remove the mark and confirm it by voice.
    ''' </summary>
    Private Sub RemoveMark(item As PlayerActionFile)
        item.PlayFromPosition = Nothing
        MessageLog.LogCommandExecuted(CommandMessages.MarkRemoved)
    End Sub


    ''' <summary>
    ''' Remove the marks of the given file actions and say how many were removed.
    ''' </summary>
    Private Sub RemoveAllMarks(items As IList(Of PlayerActionFile))
        For Each item In items
            item.PlayFromPosition = Nothing
        Next

        MessageLog.LogCommandExecuted(CommandMessages.MarksRemoved, items.Count)
    End Sub

#End Region


#Region " Menu commands "

    ''' <summary>
    ''' Close the application.
    ''' </summary>
    ''' <remarks>
    ''' Reusing Application.Close command.
    ''' Registration is performed in XAML, otherwise the command is always disabled.
    ''' </remarks>
    Private Sub CloseCommandExecuted(ByVal sender As Object, ByVal e As ExecutedRoutedEventArgs)
        Close()
    End Sub


    ''' <summary>
    ''' Show Settings dialog
    ''' </summary>
    Private Sub ShowSettingsCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If IsPlaylistLoading Then Return

        Dim wnd As New SettingsWindow() With {
            .Owner = Me,
            .VoiceCommands = mVoiceControl.VoiceOperationList,
            .OnAccept = AddressOf RestartVoiceControl
        }
        AddHandler wnd.Closed, AddressOf DialogClosedHandler

        mDialogWindows.Add(wnd)
        wnd.Show()
    End Sub


    ''' <summary>
    ''' Whether may show Print dialog
    ''' </summary>
    Private Sub PrintCommandCanExecute(sender As Object, args As CanExecuteRoutedEventArgs)
        args.CanExecute = Not IsPlaylistLoading
    End Sub


    ''' <summary>
    ''' Show Print dialog
    ''' </summary>
    Private Sub PrintCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim wnd As New PrintListWindow() With {
            .Owner = Me,
            .Playlist = ActionList
        }
        AddHandler wnd.Closed, AddressOf DialogClosedHandler

        mDialogWindows.Add(wnd)
        wnd.ShowDialog()
    End Sub


    ''' <summary>
    ''' Show Export dialog
    ''' </summary>
    Private Sub ExportCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim wnd As New ExportListWindow() With {
            .Owner = Me,
            .Playlist = ActionList
        }
        AddHandler wnd.Closed, AddressOf DialogClosedHandler

        mDialogWindows.Add(wnd)
        wnd.ShowDialog()
    End Sub


    ''' <summary>
    ''' Show About dialog
    ''' </summary>
    Private Sub ShowAboutCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim wnd As New AboutWindow() With {
            .Owner = Me
        }
        AddHandler wnd.Closed, AddressOf DialogClosedHandler

        mDialogWindows.Add(wnd)

        Try
            wnd.ShowDialog()
        Catch ex As Exception
            ' Ignore
        End Try
    End Sub


    ''' <summary>
    ''' Preview text window.
    ''' </summary>
    Private Sub ShowTextWindowCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        Dim act = CType(args.Parameter, PlayerActionText)
        Dim btn = CType(args.OriginalSource, ToggleButton)

        If btn.IsChecked Then
            InterfaceMapper.GetImplementation(Of ITextChannelStorage).Logical.Channel(act.Channel).ShowText(act.Text)
        Else
            InterfaceMapper.GetImplementation(Of ITextChannelStorage).Logical.Channel(act.Channel).HideText()
        End If
    End Sub


    ''' <summary>
    ''' Pass "Accept and close dialog" or "Cancel and close dialog" (voice) on to the dialog opened last.
    ''' </summary>
    Private Sub CloseWindowCommandExecuted(sender As Object, e As ExecutedRoutedEventArgs)
        If mDialogWindows.IsEmpty() Then Return

        Dim wnd = mDialogWindows.Last()
        CType(e.Command, RoutedCommand).Execute(e.Parameter, wnd)
    End Sub


    ''' <summary>
    ''' Remove reference, so the Close command does no harm.
    ''' </summary>
    Private Sub DialogClosedHandler(sender As Object, args As EventArgs)
        mDialogWindows.Remove(CType(sender, Window))
    End Sub


    ''' <summary>
    ''' Select active action in the playlist
    ''' </summary>
    Private Sub SelectActiveCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If ReplayAction Is Nothing Then Return

        Playlist.SelectedItem = ReplayAction
        Playlist.BringItemToView(ReplayAction)
    End Sub


    ''' <summary>
    ''' Select next action in the playlist
    ''' </summary>
    Private Sub SelectNextCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        If NextAction Is Nothing Then Return

        Playlist.SelectedItem = NextAction
        Playlist.BringItemToView(NextAction)
    End Sub


    ''' <summary>
    ''' Clear the clipping indicator beside the clock: the outputs that clipped so far are forgotten, so a new clip shows
    ''' again.
    ''' </summary>
    Private Sub ClearClippingCommandExecuted(sender As Object, args As ExecutedRoutedEventArgs)
        InterfaceMapper.GetImplementation(Of IOutputDeviceHosts)(True)?.ClearClipping()
    End Sub

#End Region


#Region " Playback handlers "

    ''' <summary>
    ''' The action has started.
    ''' </summary>
    Private Sub PlaybackStartedHandler(sender As IAudioManager, action As IPlayerAction) Handles mAudioMgr.PlaybackStarted
        action.IsActive = True
        AssignFollowedAction()
    End Sub


    ''' <summary>
    ''' The action has finished naturally.
    ''' </summary>
    Private Sub PlaybackEndedHandler(sender As IAudioManager, action As IPlayerAction) Handles mAudioMgr.PlaybackEnded
        action.IsActive = False
    End Sub


    ''' <summary>
    ''' The playback state is changed: the transport buttons may change their enabled state, the keep-awake request
    ''' is taken or released, the playlist is locked or released (<see cref="IsShowRunning"/>).
    ''' </summary>
    ''' <remarks>
    ''' To be called on UI thread. The action of "Next" is taken first, and the commands and the keep-awake request are
    ''' updated even when a listener of the other properties fails.
    ''' </remarks>
    Private Sub StateChangedHandler(sender As IAudioManager, state As PlaylistState) Handles mAudioMgr.StateChanged
        NextAction = state.NextAction

        Try
            ManualParallels = state.ManualParallels
            ActiveMainAction = state.ActiveMainAction
            ActiveMainProducer = state.ActiveMainProducer
            ReplayAction = If(state.ActiveMainProducer, state.LastMainProducer)
            AssignFollowedAction()
        Finally
            CommandManager.InvalidateRequerySuggested()
            mKeepAwake.Update(sender)

            ' The hosted output devices are held while the show runs
            Dim hosts = InterfaceMapper.GetImplementation(Of IOutputDeviceHosts)(True)

            If hosts IsNot Nothing Then
                hosts.IsShowRunning = sender.IsActive
            End If

            IsShowRunning = sender.IsActive
        End Try
    End Sub


    ''' <summary>
    ''' The playback time is changed.
    ''' </summary>
    ''' <remarks>To be called on UI thread</remarks>
    Private Sub PlaybackTimeChangedHandler(sender As IAudioManager, time As TimeSpan) Handles mAudioMgr.PlaybackTimeChanged
        ActiveTime = time
    End Sub

#End Region

End Class
