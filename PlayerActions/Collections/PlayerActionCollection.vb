Imports System.Collections.Specialized
Imports System.ComponentModel
Imports System.IO
Imports System.Reflection
Imports System.Xml.Serialization
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports LicenseLibrary
Imports TextChannelLibrary


''' <summary>
''' A list of player actions, along with all other settings
''' saved in the playlist.
''' </summary>
''' <remarks>
''' This class contains the actual list of PlayerAction items,
''' as well as a list of environments and a reference to the
''' current environment (defined by AppConfiguration.EnvironmentName).
''' 
''' Use PlaylistBindingExtension to bind to playlist and current environment properties.
''' 
''' Note that this class is serialized as is.
''' </remarks>
<Serializable()>
Public Class PlayerActionCollection
    Implements IPlaylist, IPresenterConfiguration, IAudioChannelStorage, ITextChannelStorage

#Region " INotifyPropertyChanged implementation "

    Public Event PropertyChanged As PropertyChangedEventHandler Implements INotifyPropertyChanged.PropertyChanged


    ''' <summary>
    ''' Raise PropertyChanged event.
    ''' </summary>
    Private Sub RaisePropertyChanged(propName As String)
        If Not sIsUpdateEventEnabled Then Return

        Dim pi = GetType(PlayerActionCollection).GetProperty(propName)
        If ActionPropertyInfo.IsSavedProperty(pi) Then
            IsSaveNeeded = True
        End If

        Dim args As New PlayerNotifyPropertyChangedEventArgs(propName, pi)
        RaiseEvent PropertyChanged(Me, args)
    End Sub


    ''' <summary>
    ''' Helper function to raise the event.
    ''' NB. BindingList does not propagate properties of derived objects.
    ''' </summary>
    Private Sub RaisePropertyChanged(Of T)(prop As Expressions.Expression(Of Func(Of T)))
        RaisePropertyChanged(PropertyChangedHelper.GetPropertyName(prop))
    End Sub

#End Region


#Region " INotifyCollectionChanged implementation "

    Public Event CollectionChanged(sender As Object, args As NotifyCollectionChangedEventArgs) Implements INotifyCollectionChanged.CollectionChanged


    ''' <summary>
    ''' Raise PropertyChanged event with Reset event.
    ''' </summary>
    Private Sub RaiseCollectionChangedReset()
        IsSaveNeeded = IsSaveNeeded OrElse IsItemSaveNeeded()
        Dim args = New PlayerNotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset)
        RaiseEvent CollectionChanged(Me, args)
    End Sub


    ''' <summary>
    ''' Raise PropertyChanged event with Add event.
    ''' </summary>
    Private Sub RaiseCollectionChangedAdd(newItem As IPlayerAction)
        IsSaveNeeded = True
        Dim args = New PlayerNotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, newItem)
        RaiseEvent CollectionChanged(Me, args)
    End Sub


    ''' <summary>
    ''' Raise PropertyChanged event with Replace event and changed property information.
    ''' </summary>
    ''' <remarks>Only the changed item can have been marked as modified since the last change.</remarks>
    Private Sub RaiseCollectionChangedProperty(changedItem As IPlayerAction, prop As PropertyDescriptor)
        IsSaveNeeded = IsSaveNeeded OrElse changedItem.IsSaveNeeded
        Dim args = New PlayerNotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, changedItem, prop)
        RaiseEvent CollectionChanged(Me, args)
    End Sub


    ''' <summary>
    ''' Raise PropertyChanged event with Remove event.
    ''' </summary>
    Private Sub RaiseCollectionChangedRemove(removedItem As IPlayerAction)
        IsSaveNeeded = True
        Dim args = New PlayerNotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removedItem)
        RaiseEvent CollectionChanged(Me, args)
    End Sub


    ''' <summary>
    ''' Raise PropertyChanged event with Move event.
    ''' </summary>
    Private Sub RaiseCollectionChangedMove(movedItem As IPlayerAction, oldIndex As Integer, newIndex As Integer)
        IsSaveNeeded = True
        Dim args = New PlayerNotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, movedItem, oldIndex, newIndex)
        RaiseEvent CollectionChanged(Me, args)
    End Sub


    ''' <summary>
    ''' Pass a change of the list on; a change of an item's property only when it is saved or affects the structure,
    ''' the triggers or the commands (<see cref="ActionPropertyInfo.IsReported"/>).
    ''' </summary>
    ''' <remarks>
    ''' Runs on the thread that changed the list or the item: a playing item reports its position on the player's
    ''' thread, which is why the play state (position, effective volume, ...) is not passed on.
    ''' </remarks>
    Private Sub RaiseCollectionChanged(sender As Object, args As ListChangedEventArgs) Handles mItems.ListChanged
        If Not sIsUpdateEventEnabled Then Return

        Select Case args.ListChangedType
            Case ListChangedType.ItemAdded
                RaiseCollectionChangedAdd(Items(args.NewIndex))
            Case ListChangedType.ItemDeleted
                RaiseCollectionChangedRemove(Nothing)
            Case ListChangedType.ItemMoved
                RaiseCollectionChangedMove(Nothing, args.OldIndex, args.NewIndex)
            Case ListChangedType.ItemChanged
                Dim item = Items(args.NewIndex)
                Dim info = If(args.PropertyDescriptor Is Nothing,
                              PlayerAction.RaisedProperty,
                              ActionPropertyInfo.Get(item.GetType(), args.PropertyDescriptor.Name))
                If info IsNot Nothing AndAlso Not info.IsReported Then Return

                RaiseCollectionChangedProperty(item, info?.Descriptor)
            Case Else
                RaiseCollectionChangedReset()
        End Select
    End Sub

#End Region


#Region " Constants "

    Private Const DefaultName = "New playlist"


    Private Const DefaultXmlNamespace = "http://nextplayer.nikitins.dk"


    Public Const PlaylistDefaultExtension = ".tpl"


    Private Shared Serializer As New XmlSerializer(GetType(PlayerActionCollection), DefaultXmlNamespace)

#End Region


#Region " Fields "

    <NonSerialized>
    Private Shared ReadOnly mAdditionalSerializedTypes As New HashSet(Of Type)()


    <NonSerialized>
    Private Shared sIsUpdateEventEnabled As Boolean = True


    <NonSerialized>
    Private ReadOnly mMachineId As MachineFingerPrint


    ''' <summary>
    ''' Set when the playlist is loaded or new: from then on a deleted logical channel takes its links along.
    ''' </summary>
    <NonSerialized>
    Private mIsLoaded As Boolean


    ''' <summary>
    ''' The logical audio channels reported as not heard in the current environment (environment name and channel).
    ''' </summary>
    <NonSerialized>
    Private ReadOnly mSilentChannels As New HashSet(Of String)()


    ''' <summary>
    ''' The environment and the line last reported about the voice feedback (<see cref="ReportVoiceFeedbackRoute"/>);
    ''' Nothing while it can be heard.
    ''' </summary>
    <NonSerialized>
    Private mReportedFeedbackNotice As String

#End Region


#Region " Constant metadata property "

    Private ReadOnly mMetadata As New PlaylistMetadata("Playlist")


    Public Property Metadata As PlaylistMetadata
        Get
            Return mMetadata
        End Get
        Set(value As PlaylistMetadata)
            ' Ignore setting from XML
        End Set
    End Property

#End Region


#Region " Saved properties "

#Region " Items notifying property "

    Private WithEvents mItems As New BindingList(Of PlayerAction)()


    ''' <summary>
    ''' Collection items.
    ''' </summary>
    Public Property Items As BindingList(Of PlayerAction)
        Get
            Return mItems
        End Get
        Set(value As BindingList(Of PlayerAction))
            mItems = value
            RaisePropertyChanged(Function() Items)
        End Set
    End Property


    Private ReadOnly Property ActiveItems As IEnumerable(Of IPlayerAction)
        Get
            Return mItems.Where(Function(a) a.IsEnabled AndAlso a.CanExecute)
        End Get
    End Property

#End Region


#Region " UseSettingsForManual notifying property "

    Private mUseSettingsForManual As Boolean = True


    ''' <summary>
    ''' Whether the UI should use visual settings for manul actions.
    ''' </summary>
    Public Property UseSettingsForManual As Boolean
        Get
            Return mUseSettingsForManual
        End Get
        Set(value As Boolean)
            mUseSettingsForManual = value
            RaisePropertyChanged(Function() UseSettingsForManual)
        End Set
    End Property

#End Region


#Region " PresentationFile notifying property "

    Private WithEvents mPresentationFile As New PlaylistPresentationFile()


    ''' <summary>
    ''' Information about presentation (PPT) file.
    ''' </summary>
    Public Property PresentationFile As PlaylistPresentationFile
        Get
            Return mPresentationFile
        End Get
        Set(value As PlaylistPresentationFile)
            mPresentationFile = value
            RaisePropertyChanged(Function() PresentationFile)
        End Set
    End Property


    ''' <summary>
    ''' Information about presentation (PPT) file.
    ''' </summary>
    <XmlIgnore>
    Public ReadOnly Property PresentationFileInterface As IInputFile Implements IPresenterConfiguration.PresentationFile
        Get
            Return mPresentationFile
        End Get
    End Property


    ''' <summary>
    ''' A change of a saved property of the presentation file is propagated.
    ''' </summary>
    Private Sub PresentationFileChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles mPresentationFile.PropertyChanged
        Dim prop = If(String.IsNullOrEmpty(args.PropertyName), Nothing, sender.GetType().GetProperty(args.PropertyName))

        If prop IsNot Nothing AndAlso prop.IsDefined(GetType(XmlIgnoreAttribute), True) Then Return

        RaisePropertyChanged(Function() PresentationFile)
    End Sub

#End Region


#Region " AudioLogicalChannels property "

    Private WithEvents mAudioLogicalChannels As IChannelCollection(Of AudioLogicalChannel)


    ''' <summary>
    ''' This stores logical audio channels in the playlist.
    ''' </summary>
    <IgnoreForReport>
    Public Property AudioLogicalChannels As IChannelCollection(Of AudioLogicalChannel) Implements IAudioChannelStorage.Logical
        Get
            If mAudioLogicalChannels Is Nothing Then
                mAudioLogicalChannels = New ChannelCollection(Of AudioLogicalChannel)()
            End If

            Return mAudioLogicalChannels
        End Get
        Set(value As IChannelCollection(Of AudioLogicalChannel))
            mAudioLogicalChannels = value
        End Set
    End Property


    ''' <summary>
    ''' The links of a deleted logical channel go with it, in every environment.
    ''' </summary>
    Private Sub AudioLogicalChannelsChangedHandler() Handles mAudioLogicalChannels.CollectionChanged
        RaisePropertyChanged(NameOf(AudioLogicalChannels))
        If Not mIsLoaded Then Return

        Dim logicalNrs = AudioLogicalChannels.Select(Function(ch) ch.Channel).ToList()

        For Each env In EnvironmentList
            env.AudioOutput.RemoveLinksOfOtherLogical(logicalNrs)
        Next

        ReportSilentChannels()
        ReportVoiceFeedbackRoute()
    End Sub

#End Region


#Region " TextLogicalChannels property "

    Private WithEvents mTextLogicalChannels As New ChannelCollection(Of TextLogicalChannel)()


    ''' <summary>
    ''' This stores logical text channels in the playlist.
    ''' </summary>
    ''' <remarks>For serialization only</remarks>
    <IgnoreForReport>
    Public Property TextLogicalChannels As ChannelCollection(Of TextLogicalChannel) Implements ITextChannelStorage.Logical
        Get
            Return mTextLogicalChannels
        End Get
        Set(value As ChannelCollection(Of TextLogicalChannel))
            mTextLogicalChannels = value
        End Set
    End Property


    ''' <summary>
    ''' The links of a deleted logical channel go with it, in every environment.
    ''' </summary>
    Private Sub TextLogicalChannelsChangedHandler() Handles mTextLogicalChannels.CollectionChanged
        RaisePropertyChanged(NameOf(TextLogicalChannels))
        If Not mIsLoaded Then Return

        Dim logicalNrs = TextLogicalChannels.Select(Function(ch) ch.Channel).ToList()

        For Each env In EnvironmentList
            env.TextOutput.RemoveLinksOfOtherLogical(logicalNrs)
        Next
    End Sub

#End Region


#Region " EnvironmentList property "

    Private WithEvents mEnvironmentList As New PlaylistEnvironmentConfigurationCollection()


    ''' <summary>
    ''' This stores in the playlist environment-dependent information.
    ''' </summary>
    <IgnoreForReport>
    Public Property EnvironmentList As PlaylistEnvironmentConfigurationCollection
        Get
            Return mEnvironmentList
        End Get
        Set(value As PlaylistEnvironmentConfigurationCollection)
            mEnvironmentList = value

            If mEnvironmentList.Count = 0 Then
                mEnvironmentList.Add(New PlaylistEnvironmentConfiguration())
            End If
        End Set
    End Property


    Private Sub EnvironmentListChangedHandler() Handles mEnvironmentList.ListChanged
        RaisePropertyChanged(NameOf(EnvironmentList))
    End Sub

#End Region

#End Region


#Region " Not saved properties "

#Region " EnvironmentName virtual property "

    ''' <summary>
    ''' Name of the currently set environment.
    ''' Should match the one in AppConfiguration.
    ''' </summary>
    <XmlIgnore>
    <IgnoreForReport>
    Public Property EnvironmentName As String Implements IPlaylist.EnvironmentName
        Get
            Return CurrentEnvironment?.Name
        End Get
        Private Set(value As String)
            Dim env = EnvironmentList.FirstOrDefault(
                Function(e) mMachineId.IsMatching(e.MachineId) AndAlso e.Name = value)

            If env Is Nothing Then
                env = New PlaylistEnvironmentConfiguration With {.Name = value}
                EnvironmentList.Add(env)
            Else
                ' In case it changed
                env.MachineId = mMachineId.FingerPrint
            End If

            env.AfterLoad()
            CurrentEnvironment = env
        End Set
    End Property

#End Region


#Region " CurrentEnvironment property "

    Private WithEvents mCurrentEnvironment As PlaylistEnvironmentConfiguration


    ''' <summary>
    ''' This references the currently set environment.
    ''' </summary>
    ''' <remarks>A change stops the test tones: they play on the outputs of the environment left.</remarks>
    <XmlIgnore>
    <IgnoreForReport>
    Public Property CurrentEnvironment As PlaylistEnvironmentConfiguration
        Get
            Return mCurrentEnvironment
        End Get
        Private Set(value As PlaylistEnvironmentConfiguration)
            AudioPhysicalChannel.StopAllTestSounds()
            mCurrentEnvironment = value
            InterfaceMapper.SetInstance(Of IAudioEnvironmentStorage)(value.AudioOutput)
            InterfaceMapper.SetInstance(Of ITextEnvironmentStorage)(value.TextOutput)
            RaisePropertyChanged(NameOf(CurrentEnvironment))
            ReportSilentChannels()
            ReportVoiceFeedbackRoute()
        End Set
    End Property


    Private Sub CurrentEnvironmentChangedHandler(sender As Object, args As PropertyChangedEventArgs) Handles mCurrentEnvironment.PropertyChanged
        If args.PropertyName <> NameOf(PlaylistEnvironmentConfiguration.AudioOutput) Then Return

        ReportSilentChannels()
        ReportVoiceFeedbackRoute()
    End Sub


    ''' <summary>
    ''' This references the currently set environment.
    ''' </summary>
    <XmlIgnore>
    <IgnoreForReport>
    Public ReadOnly Property CurrentEnvironmentGeneric As Object Implements IPlaylist.CurrentEnvironment
        Get
            Return mCurrentEnvironment
        End Get
    End Property

#End Region


#Region " FilePath notifying property "

    Private mFilePath As String


    ''' <summary>
    ''' Playlist full file path.
    ''' </summary>
    <XmlIgnore()>
    Public Property FilePath As String Implements IInputFile.LastRootPath
        Get
            Return mFilePath
        End Get
        Set(value As String)
            mFilePath = value
            RaisePropertyChanged(Function() FilePath)
        End Set
    End Property

#End Region


#Region " FileTimestamp notifying property "

    Private mFileTimestamp As DateTime


    ''' <summary>
    ''' Playlist file's modification timestamp.
    ''' </summary>
    <XmlIgnore()>
    Public Property FileTimestamp As DateTime Implements IInputFile.FileTimestamp
        Get
            Return mFileTimestamp
        End Get
        Set(value As DateTime)
            mFileTimestamp = value
            RaisePropertyChanged(Function() FileTimestamp)
        End Set
    End Property

#End Region


#Region " IsLoadingFailed notifying property "

    Private mIsLoadingFailed As Boolean


    ''' <summary>
    ''' Whether there were problems when reading the playlist from a file.
    ''' </summary>
    <XmlIgnore()>
    Public Property IsLoadingFailed As Boolean Implements IInputFile.IsLoadingFailed
        Get
            Return mIsLoadingFailed
        End Get
        Set(value As Boolean)
            mIsLoadingFailed = value
            RaisePropertyChanged(Function() IsLoadingFailed)
        End Set
    End Property

#End Region


#Region " FileName notifying property "

    Private mFileName As String


    ''' <summary>
    ''' Playlist full file name.
    ''' </summary>
    <XmlIgnore()>
    Public Property FileName As String Implements IInputFile.FileName
        Get
            Return mFileName
        End Get
        Set(value As String)
            mFileName = value
            RaisePropertyChanged(Function() FileName)
        End Set
    End Property

#End Region


#Region " Name notifying property "

    Private mName As String = DefaultName


    ''' <summary>
    ''' Collection name, usually inherits from the file it's loaded from.
    ''' </summary>
    <XmlIgnore()>
    Public Property Name As String
        Get
            Return mName
        End Get
        Set(value As String)
            mName = value
            RaisePropertyChanged(Function() Name)
        End Set
    End Property

#End Region


#Region " DoesNameExist notifying property "

    Private mDoesNameExist As Boolean


    ''' <summary>
    ''' Whether the collection was previously saved.
    ''' </summary>
    <XmlIgnore()>
    Public Property DoesNameExist As Boolean
        Get
            Return mDoesNameExist
        End Get
        Private Set(value As Boolean)
            mDoesNameExist = value
            RaisePropertyChanged(Function() DoesNameExist)
        End Set
    End Property

#End Region


#Region " IsSaveNeeded notifying property and related method "

    Private mIsSaveNeeded As Boolean


    ''' <summary>
    ''' Whether the collection has been modified since last save.
    ''' </summary>
    <XmlIgnore()>
    Public Property IsSaveNeeded As Boolean
        Get
            Return mIsSaveNeeded
        End Get
        Private Set(value As Boolean)
            If mIsSaveNeeded = value Then Return

            mIsSaveNeeded = value
            RaisePropertyChanged(Function() IsSaveNeeded)
        End Set
    End Property


    ''' <summary>
    ''' Check whether any item needs saving.
    ''' </summary>
    Private Function IsItemSaveNeeded() As Boolean
        Return Items.Any(Function(item) item.IsSaveNeeded)
    End Function


    ''' <summary>
    ''' Collection is saved, clear IsSaveNeeded flags.
    ''' </summary>
    Private Sub Saved()
        For Each item In Items
            item.IsSaveNeeded = False
        Next

        IsSaveNeeded = IsItemSaveNeeded()
    End Sub

#End Region


#Region " GlobalParallelList read-only notifying property "

    Private mGlobalParallelList As IEnumerable(Of IPlayerAction)


    ''' <summary>
    ''' A list of globally available parallel actions.
    ''' </summary>
    <XmlIgnore()>
    <IgnoreForReport()>
    Public Property GlobalParallelList As IEnumerable(Of IPlayerAction)
        Get
            Return mGlobalParallelList
        End Get
        Set(value As IEnumerable(Of IPlayerAction))
            mGlobalParallelList = value
            RaisePropertyChanged(Function() GlobalParallelList)
        End Set
    End Property

#End Region


#Region " MaxParallels read-only notifying property "

    Private mMaxParallels As Integer


    ''' <summary>
    ''' The maximum number of parallel actions.
    ''' </summary>
    <XmlIgnore()>
    Public Property MaxParallels As Integer
        Get
            Return mMaxParallels
        End Get
        Private Set(value As Integer)
            If mMaxParallels = value Then Return

            mMaxParallels = value
            RaisePropertyChanged(Function() MaxParallels)
        End Set
    End Property

#End Region


#Region " MaxActions read-only notifying property "

    Private mMaxActions As Integer


    ''' <summary>
    ''' The number of actions in the list (including disabled ones).
    ''' </summary>
    <XmlIgnore()>
    Public Property MaxActions As Integer
        Get
            Return mMaxActions
        End Get
        Private Set(value As Integer)
            If mMaxActions = value Then Return

            mMaxActions = value
            RaisePropertyChanged(Function() MaxActions)
        End Set
    End Property

#End Region

#End Region


#Region " Events "

    ''' <summary>
    ''' Check and rearrange parallel indices.
    ''' </summary>
    Private Sub CollectionChangedHandler(sender As Object, args As NotifyCollectionChangedEventArgs) Handles Me.CollectionChanged
        If CanAffectStructure(CType(args, PlayerNotifyCollectionChangedEventArgs)) Then
            ArrangeStructure()
        End If
    End Sub

#End Region


#Region " Init and clean-up "

    Public Sub New()
        mMachineId = MachineFingerPrint.MachineInstance

        ' IPresenterConfiguration is set in AfterLoad
        RegisterAsCurrent()
    End Sub


    ''' <summary>
    ''' Map this list as the playlist and the audio and text channel storage of the player.
    ''' </summary>
    ''' <remarks>
    ''' Every new list maps itself, also one that fails to load: the list the player keeps then maps itself again.
    ''' </remarks>
    Public Sub RegisterAsCurrent()
        InterfaceMapper.SetInstance(Of IPlaylist)(Me)
        InterfaceMapper.SetInstance(Of IAudioChannelStorage)(Me)
        InterfaceMapper.SetInstance(Of ITextChannelStorage)(Me)
    End Sub


    ''' <summary>
    ''' Create a deep copy of the playlist.
    ''' </summary>
    Public Function Clone() As PlayerActionCollection
        Dim res As New PlayerActionCollection()

        With res
            .Name = Name
            .UseSettingsForManual = UseSettingsForManual
            .PresentationFile = PresentationFile.Clone()

            For Each origItem In Items
                .Items.Add(CType(origItem.Clone(), PlayerAction))
            Next

            .AudioLogicalChannels.CopyFrom(AudioLogicalChannels)
            .TextLogicalChannels.CopyFrom(TextLogicalChannels)

            .EnvironmentList = EnvironmentList.Clone()
            .EnvironmentName = EnvironmentName

            ' Other properties are irrelevant for the purpose of export
        End With

        Return res
    End Function

#End Region


#Region " Init API "

    Public Shared Sub AddSerializedType(actType As Type)
        If Not mAdditionalSerializedTypes.Add(actType) Then Return

        Serializer = New XmlSerializer(
            GetType(PlayerActionCollection), Nothing,
            mAdditionalSerializedTypes.ToArray(), Nothing,
            DefaultXmlNamespace)
    End Sub

#End Region


#Region " Settings utility "

    ''' <summary>
    ''' Create a clone of the current environment configuration,
    ''' under a new name, and add it to the list.
    ''' </summary>
    Public Sub CloneCurrentEnvironment(newName As String)
        Dim newEnv = mCurrentEnvironment.Clone()
        newEnv.Name = newName
        EnvironmentList.Add(newEnv)
    End Sub


    ''' <summary>
    ''' Keep the first of the environments with the same name for the same computer.
    ''' </summary>
    Private Sub RemoveDuplicateEnvironments()
        For idx = EnvironmentList.Count - 1 To 1 Step -1
            Dim env = EnvironmentList(idx)
            Dim isDuplicate = EnvironmentList.Take(idx).Any(
                Function(e) e.Name = env.Name AndAlso e.IsOnMachine(env.MachineId, env.MachineName))

            If isDuplicate Then
                EnvironmentList.RemoveAt(idx)
            End If
        Next
    End Sub


    ''' <summary>
    ''' The environment a loaded playlist opens with: the first of its environments that this computer has, in the
    ''' playlist's order; without any for this computer its first one.
    ''' </summary>
    ''' <remarks>A new playlist (no environments) takes the current name.</remarks>
    Private Function ChooseEnvironmentName(currentName As String) As String
        If EnvironmentList.Count = 0 Then Return currentName

        Dim names = EnvironmentList.GetNames()
        Dim own = names.FirstOrDefault(
            Function(n) EnvironmentList.Any(Function(e) e.Name = n AndAlso mMachineId.IsMatching(e.MachineId)))

        Return If(own, names(0))
    End Function


    ''' <summary>
    ''' Delete in every environment the links to outputs or logical channels that do not exist, and second links
    ''' between the same channels.
    ''' </summary>
    Private Sub RemoveInvalidLinks()
        Dim audioNrs = AudioLogicalChannels.Select(Function(ch) ch.Channel).ToList()
        Dim textNrs = TextLogicalChannels.Select(Function(ch) ch.Channel).ToList()

        For Each env In EnvironmentList
            env.AudioOutput.RemoveInvalidLinks()
            env.AudioOutput.RemoveLinksOfOtherLogical(audioNrs)
            env.TextOutput.RemoveInvalidLinks()
            env.TextOutput.RemoveLinksOfOtherLogical(textNrs)
        Next
    End Sub


    ''' <summary>
    ''' Warn in the message list about the logical audio channels the current environment cannot play: it has no
    ''' outputs, or the channel is linked to none. Each is reported once, until it can be heard again.
    ''' </summary>
    ''' <remarks>Such a setup is allowed; the warning keeps a show from going silent unseen.</remarks>
    Private Sub ReportSilentChannels()
        Dim env = mCurrentEnvironment
        If Not mIsLoaded OrElse env Is Nothing Then Return

        Dim log = InterfaceMapper.GetImplementation(Of IMessageLog)(True)
        Dim silent As New HashSet(Of String)()

        If env.AudioOutput.Physical.Count = 0 Then
            Dim key = $"{env.Name}|"
            silent.Add(key)

            If Not mSilentChannels.Contains(key) Then
                log?.LogWarning("Environment '{0}' has no physical channels: nothing can be heard.", env.Name)
            End If
        Else
            For Each logCh In AudioLogicalChannels
                If env.AudioOutput.GetLinks(logCh.Channel).Count > 0 Then Continue For

                Dim key = $"{env.Name}|{logCh.Channel}"
                silent.Add(key)

                If Not mSilentChannels.Contains(key) Then
                    log?.LogWarning(
                        "Logical channel {0} '{1}' is linked to no output in environment '{2}': it cannot be heard.",
                        logCh.Channel, logCh.Description, env.Name)
                End If
            Next
        End If

        mSilentChannels.Clear()
        mSilentChannels.UnionWith(silent)
    End Sub


    ''' <summary>
    ''' Say in the message list when the voice feedback cannot be heard in the current environment: no feedback channel
    ''' is chosen (information), or the channel is not in the playlist or plays on no output (warning). Each once, until
    ''' the cause or the environment changes.
    ''' </summary>
    ''' <remarks>UI thread. Only while voice control is on.</remarks>
    Private Sub ReportVoiceFeedbackRoute()
        Dim env = mCurrentEnvironment
        Dim voice = InterfaceMapper.GetImplementation(Of IVoiceConfiguration)(True)
        If Not mIsLoaded OrElse env Is Nothing OrElse voice Is Nothing Then Return

        Dim channelNo = voice.VoiceControlFeedbackChannel
        Dim notice = If(voice.IsVoiceControlEnabled,
                        VoiceFeedbackRoute.GetNotice(AudioLogicalChannels, env.AudioOutput, channelNo, env.Name), Nothing)
        Dim key = If(notice Is Nothing, Nothing, $"{env.Name}|{notice}")
        If key = mReportedFeedbackNotice Then Return

        mReportedFeedbackNotice = key
        If notice Is Nothing Then Return

        Dim log = InterfaceMapper.GetImplementation(Of IMessageLog)(True)

        If channelNo <= 0 Then
            log?.LogInformation("{0}", notice)
        Else
            log?.LogWarning("{0}", notice)
        End If
    End Sub

#End Region


#Region " IPresenterConfiguration implementation "

    Public ReadOnly Property PresenterCount As Integer Implements IPresenterConfiguration.Count
        Get
            Return If(String.IsNullOrEmpty(PresentationFile.AbsFileName), 0, 1)
        End Get
    End Property


    Public Sub SetPresentation(fileName As String) Implements IPresenterConfiguration.SetPresentation
        Dim pres As New PlaylistPresentationFile With {
            .FileName = fileName,
            .FileTimestamp = DateTime.MinValue
        }
        pres.AfterLoad(FilePath)
        PresentationFile = pres
    End Sub


    Public Function GetPresenter(index As Integer) As PowerPointConfiguration Implements IPresenterConfiguration.GetPresenter
        If String.IsNullOrEmpty(PresentationFile.AbsFileName) Then Return Nothing

        Dim stConf = InterfaceMapper.GetImplementation(Of IPresenterStaticConfiguration)()

        Return New PowerPointConfiguration With {
            .FilePath = PresentationFile.AbsFileName,
            .Index = index,
            .PowerPointUpdateInterval = stConf.PowerPointUpdateInterval,
            .UseUpdateTimer = stConf.UseUpdateTimer
        }
    End Function

#End Region


#Region " ITextChannelStorage implementation "

    Private Sub HideAllTexts() Implements ITextChannelStorage.HideAll
        For Each logCh In TextLogicalChannels
            logCh.HideText()
        Next
    End Sub

#End Region


#Region " IAudioChannelStorage implementation "

    Private Sub StopAllTests() Implements IAudioChannelStorage.StopAllTests
        For Each logCh In AudioLogicalChannels
            logCh.StopTestSound()
        Next
    End Sub

#End Region


#Region " File operations "

    ''' <summary>
    ''' Adjust collection after loading.
    ''' </summary>
    ''' <param name="fileName">Name of the loaded playlist file</param>
    ''' <remarks>Every place of the files is asked again: a share that is back is found.</remarks>
    Private Sub AfterLoad(fileName As String) Implements IInputFile.AfterLoad
        Dim rootPath = String.Empty
        FileTimestampCheck.Default.Forget()

        If Not String.IsNullOrWhiteSpace(fileName) Then
            rootPath = Path.GetDirectoryName(fileName)

            ' Set up playlist name
            FilePath = rootPath
            Name = Path.GetFileNameWithoutExtension(fileName)
            DoesNameExist = True
        Else
            Name = "Unsaved playlist"
            DoesNameExist = False
        End If

        ' Ensure default channels
        AudioLogicalChannels.AfterLoad()
        TextLogicalChannels.AfterLoad()

        ' Clean what older versions left: the file changes at the next save
        RemoveDuplicateEnvironments()
        RemoveInvalidLinks()
        mIsLoaded = True

        ' Adjust environments
        Dim config = InterfaceMapper.GetImplementation(Of IConfiguration)()
        Dim envName = ChooseEnvironmentName(config.EnvironmentName)
        config.SetEnvironments(EnvironmentList, envName)
        EnvironmentName = envName

        ' Adjust audio file paths
        For Each act In Items.OfType(Of IInputFile)()
            act.AfterLoad(rootPath)
        Next

        ' Adjust presentation file path
        If PresentationFile IsNot Nothing Then
            InterfaceMapper.SetInstance(Of IPresenterConfiguration)(Me)
            PresentationFile.AfterLoad(rootPath)
        Else
            InterfaceMapper.SetInstance(Of IPresenterConfiguration)(Nothing)
            PresentationFile = New PlaylistPresentationFile()
        End If

        ' Structure collection elements
        ArrangeStructure()
    End Sub


    ''' <summary>
    ''' Adjust paths before saving.
    ''' </summary>
    ''' <param name="fileName">Full name of the new playlist location</param>
    Private Sub BeforeSave(fileName As String) Implements IInputFile.BeforeSave
        If String.IsNullOrEmpty(fileName) Then Return

        Dim rootPath = Path.GetDirectoryName(fileName)

        ' Adjust playlist name
        FilePath = rootPath
        Name = Path.GetFileNameWithoutExtension(fileName)

        ' Adjust audio file paths
        For Each act In Me.Items.OfType(Of IInputFile)()
            act.BeforeSave(rootPath)
        Next

        ' Adjust presentation file path
        PresentationFile.BeforeSave(rootPath)
    End Sub


    Public Shared Function CreateEmpty() As PlayerActionCollection
        Dim newList = New PlayerActionCollection()
        newList.AfterLoad(String.Empty)
        newList.Saved()
        newList.RaiseCollectionChangedReset()
        Return newList
    End Function


    ''' <summary>
    ''' Load data from XML, replacing the existing list.
    ''' </summary>
    ''' <param name="fileName">Full path to the file with XML data; empty string to create a new playlist</param>
    Public Shared Function LoadFromFile(fileName As String) As PlayerActionCollection
        Dim newList As PlayerActionCollection = Nothing
        Debug.Assert(Not String.IsNullOrWhiteSpace(fileName))

        Try
            sIsUpdateEventEnabled = False

            Using strm = File.OpenRead(fileName)
                newList = TryCast(Serializer.Deserialize(strm), PlayerActionCollection)

                If newList Is Nothing Then
                    Throw New ArgumentException("Unrecognized stream passed to Load; must be XML data of PlayerAction.")
                End If

                newList.AfterLoad(fileName)
                Return newList
            End Using

            newList.IsLoadingFailed = False

        Catch ex As Exception
            InterfaceMapper.GetImplementation(Of IMessageLog)().LogFileError(
                "Error loading playlist: " & ex.Message)

            If newList IsNot Nothing Then
                newList.IsLoadingFailed = True
            End If

        Finally
            sIsUpdateEventEnabled = True

            If newList IsNot Nothing Then
                newList.Saved()
                newList.RaiseCollectionChangedReset()
            End If
        End Try

        Return Nothing
    End Function


    ''' <summary>
    ''' Save this list to XML.
    ''' </summary>
    ''' <param name="strm">Stream to write to</param>
    Public Sub Save(strm As Stream, Optional fileToSave As String = Nothing)
        If Not String.IsNullOrEmpty(fileToSave) Then
            BeforeSave(fileToSave)
        End If

        Serializer.Serialize(strm, Me)

        If Not String.IsNullOrEmpty(fileToSave) Then
            DoesNameExist = True
            Saved()
        End If
    End Sub

#End Region


#Region " Structure API "

    ''' <summary>
    ''' Go through list items and adjust their structure-related properties.
    ''' </summary>
    Public Sub ArrangeStructure()
        Dim data = PlaylistStructureLibrary.ArrangeStructure(Items.Cast(Of IPlayerAction)().ToList())

        GlobalParallelList = data.GlobalParallelList
        MaxParallels = data.MaxParallels
        MaxActions = Items.Count
    End Sub


    ''' <summary>
    ''' Delete the given actions. The effect rows and parallels that referred to a deleted track (see
    ''' <see cref="PlaylistStructureLibrary.GetCutOffRows"/>) are disabled, with one line in the message list.
    ''' </summary>
    ''' <returns>The rows disabled</returns>
    ''' <remarks>UI thread. Only this method disables: a move (a removal and an insert) does not.</remarks>
    Public Function Delete(actions As IEnumerable(Of PlayerAction)) As List(Of PlayerAction)
        Dim deleted = actions.Where(Function(a) mItems.Contains(a)).Distinct().ToList()
        Dim deletedTracks = deleted.OfType(Of ISoundProducer)().Cast(Of IPlayerAction)().ToList()
        Dim referring = PlaylistStructureLibrary.GetCutOffRows(mItems, Function(a) deletedTracks.Contains(a)).
            Cast(Of PlayerAction)().
            Where(Function(a) Not deleted.Contains(a)).
            ToList()

        For Each act In referring
            act.IsEnabled = False
        Next

        For Each act In deleted
            mItems.Remove(act)
        Next

        If referring.Count > 0 Then
            Dim tracks = If(deletedTracks.Count = 1, $"'{deletedTracks(0).Name}'", "the deleted tracks")
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogInformation(
                "Disabled {0} {1} that referred to {2}.", referring.Count, If(referring.Count = 1, "row", "rows"), tracks)
        End If

        Return referring
    End Function

#End Region


#Region " Notifications checkers "

    ''' <summary>
    ''' Whether the change is a true peak measured while more are being measured: the playlist is saved once when the
    ''' measuring has ended (<see cref="TruePeakCache.MeasurementsEnded"/>), not after each file.
    ''' </summary>
    Public Shared Function IsMeasuredPeak(args As PlayerNotifyCollectionChangedEventArgs) As Boolean
        Return args.ChangedProperty?.Name = NameOf(PlayerActionFile.TruePeak) AndAlso TruePeakCache.Default.IsMeasuring
    End Function


    ''' <summary>
    ''' Check whether list modification can affect data saving.
    ''' </summary>
    ''' <returns>True if it can</returns>
    ''' <remarks>
    ''' Checks XmlIgnore attribute.
    ''' </remarks>
    Public Shared Function CanAffectXml(args As PlayerNotifyCollectionChangedEventArgs) As Boolean
        ' A change without a property (an item replaced) could be a persistent one.
        If args.ChangedProperty Is Nothing Then
            Return True
        End If

        ' Marked properties are not saved, unless they are saved by other means.
        Return args.ChangedProperty.Attributes.OfType(Of XmlIgnoreAttribute)().IsEmpty() OrElse
               args.ChangedProperty.Attributes.OfType(Of SerializedAsAttribute)().Any()
    End Function


    ''' <summary>
    ''' Check whether a change of a property of the playlist itself can affect data saving.
    ''' </summary>
    ''' <returns>True if the property is saved (see <see cref="ActionPropertyInfo.IsSavedProperty"/>)</returns>
    Public Shared Function CanAffectXml(args As PlayerNotifyPropertyChangedEventArgs) As Boolean
        Return args.PropInfo Is Nothing OrElse ActionPropertyInfo.IsSavedProperty(args.PropInfo)
    End Function


    ''' <summary>
    ''' Check whether list modification can affect parallel tree or effects structure.
    ''' </summary>
    ''' <returns>True if it can</returns>
    ''' <remarks>
    ''' Ignore item changes unless relevant.
    ''' Accept list changes.
    ''' </remarks>
    Public Shared Function CanAffectStructure(args As PlayerNotifyCollectionChangedEventArgs) As Boolean
        ' Adding and removing items might affect the parallel system.
        If args.Action <> NotifyCollectionChangedAction.Replace Then
            Return True
        End If

        ' A change without a property (an item replaced) is not taken as one.
        If args.ChangedProperty Is Nothing Then
            Return False
        End If

        ' Only the marked properties affect the structure.
        Return args.ChangedProperty.Attributes.OfType(Of AffectsStructureAttribute)().Any()
    End Function


    ''' <summary>
    ''' Check whether list modification can affect automatic triggers.
    ''' </summary>
    ''' <returns>True if it can</returns>
    Public Shared Function CanAffectTriggers(args As PlayerNotifyCollectionChangedEventArgs) As Boolean
        ' A change without a property (an item replaced) is not taken as one.
        If args.ChangedProperty Is Nothing Then
            Return False
        End If

        ' Only the marked properties affect the triggers.
        Return args.ChangedProperty.Attributes.OfType(Of AffectsTriggersAttribute)().Any()
    End Function

#End Region

End Class
