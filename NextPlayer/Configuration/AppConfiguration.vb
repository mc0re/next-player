Imports System.Collections.ObjectModel
Imports System.ComponentModel
Imports System.IO
Imports System.Reflection
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports TextChannelLibrary
Imports TextWindowLibrary
Imports WpfResources
Imports DrawingLibrary


''' <summary>
''' A collection of configuration settings, accessible from UI.
''' </summary>
''' <remarks>
''' This class contains:
''' * Mapped My.Settings properties (including EnvironmentName)
''' * A copy of EnvironmentConfigurationSection items
''' * CurrentEnvironment reference (refered to by EnvironmentName)
''' 
''' Use ConfigBindingExtension to get to both global properties as well as
''' current environment properties;
''' make sure their names are all different, otherwise the global will preceed.
''' 
''' Use SkinBindingExtension and SkinColorBindingExtension to retrieve
''' current skin properties.
''' </remarks>
Public Class AppConfiguration
    Inherits DependencyObject
    Implements IConfiguration, IPresenterStaticConfiguration, IVoiceConfiguration

#Region " Constants "

    Public Const AppName = "NexT Player"

#End Region


#Region " Common properties "

#Region " LastPlaylistFile dependency property "

    Public Shared ReadOnly LastPlaylistFileProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(LastPlaylistFile), GetType(String), GetType(AppConfiguration),
        New PropertyMetadata(New PropertyChangedCallback(AddressOf LastPlaylistFileChanged)))


    ' ReSharper disable once MemberCanBeInternal
    <SaveOnChange>
    <Category("Common Properties"), Description("Last opened playlist")>
    Public Property LastPlaylistFile As String
        Get
            Return CStr(GetValue(LastPlaylistFileProperty))
        End Get
        Set(value As String)
            SetValue(LastPlaylistFileProperty, value)
        End Set
    End Property


    Private Shared Sub LastPlaylistFileChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.mRecentPlaylists.CurrentPath = CStr(args.NewValue)
        this.SaveIfNeeded(Function() this.LastPlaylistFile)
    End Sub

#End Region


#Region " RecentPlaylistCount dependency property "

    Public Shared ReadOnly RecentPlaylistCountProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(RecentPlaylistCount), GetType(Integer), GetType(AppConfiguration),
        New PropertyMetadata(RecentPlaylists.DefaultLimit, AddressOf RecentPlaylistCountChanged,
                             AddressOf CoerceRecentPlaylistCount))


    <SaveOnChange>
    <Category("Common Properties"), Description("How many recent playlists are kept, pinned ones not counted")>
    Public Property RecentPlaylistCount As Integer
        Get
            Return CInt(GetValue(RecentPlaylistCountProperty))
        End Get
        Set(value As Integer)
            SetValue(RecentPlaylistCountProperty, value)
        End Set
    End Property


    Private Shared Sub RecentPlaylistCountChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.mRecentPlaylists.Limit = CInt(args.NewValue)
        this.SaveIfNeeded(Function() this.RecentPlaylistCount)
    End Sub


    Private Shared Function CoerceRecentPlaylistCount(obj As DependencyObject, baseValue As Object) As Object
        Return RecentPlaylists.LimitCount(CInt(baseValue))
    End Function

#End Region


#Region " RecentPlaylists read-only property "

    Private ReadOnly mRecentPlaylists As New RecentPlaylists(New RecentPlaylistFileStore(RecentPlaylistFileStore.GetDefaultPath()))


    ''' <summary>
    ''' The playlists loaded or saved lately, kept in a file of their own beside the user settings.
    ''' </summary>
    ''' <remarks>UI thread. The open playlist follows <see cref="LastPlaylistFile"/>, the limit <see cref="RecentPlaylistCount"/>.</remarks>
    Public ReadOnly Property RecentPlaylists As RecentPlaylists
        Get
            Return mRecentPlaylists
        End Get
    End Property

#End Region


#Region " SaveTick dependency property "

    Public Shared ReadOnly SaveTickProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(SaveTick), GetType(Integer), GetType(AppConfiguration),
        New PropertyMetadata(1 * MillisecondsInSecond, AddressOf SaveTickChanged))


    ' ReSharper disable once MemberCanBeInternal
    <Category("Common Properties"), Description("Background save interval, if SavePlaylistOnChange is set (milliseconds)")>
    Public Property SaveTick As Integer
        Get
            Return CInt(GetValue(SaveTickProperty))
        End Get
        Set(value As Integer)
            SetValue(SaveTickProperty, value)
        End Set
    End Property


    Private Shared Sub SaveTickChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.SaveIfNeeded(Function() this.SaveTick)
    End Sub

#End Region


#Region " PlaybackTick dependency property "

    Public Shared ReadOnly PlaybackTickProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(PlaybackTick), GetType(Integer), GetType(AppConfiguration),
        New PropertyMetadata(CInt(0.1 * MillisecondsInSecond), AddressOf PlaybackTickChanged))


    ''' <summary>
    ''' The value for the player threads, which cannot read the dependency property.
    ''' </summary>
    Private mPlaybackTick As Integer = CInt(0.1 * MillisecondsInSecond)


    ' ReSharper disable once MemberCanBeInternal
    <Category("Common Properties"), Description("Time and playback progress update interval (milliseconds)")>
    Public Property PlaybackTick As Integer
        Get
            Return CInt(GetValue(PlaybackTickProperty))
        End Get
        Set(value As Integer)
            SetValue(PlaybackTickProperty, value)
        End Set
    End Property


    Private Shared Sub PlaybackTickChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.mPlaybackTick = CInt(args.NewValue)
        this.SaveIfNeeded(Function() this.PlaybackTick)
    End Sub


    ''' <remarks>Read on any thread: the playback tick, from <see cref="PlaybackTick"/>.</remarks>
    Public ReadOnly Property EffectStepMilliseconds As Integer Implements IVolumeConfiguration.EffectStepMilliseconds
        Get
            Return mPlaybackTick
        End Get
    End Property

#End Region


#Region " ReferenceIconOpacity dependency property "

    Public Shared ReadOnly ReferenceIconOpacityProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ReferenceIconOpacity), GetType(Double), GetType(AppConfiguration),
        New PropertyMetadata(0.6, AddressOf ReferenceIconOpacityChanged))


    ' ReSharper disable once MemberCanBeInternal
    <Category("Common Properties"), Description("Opacity of reference icons in the playlist.")>
    Public Property ReferenceIconOpacity As Double
        Get
            Return CInt(GetValue(ReferenceIconOpacityProperty))
        End Get
        Set(value As Double)
            SetValue(ReferenceIconOpacityProperty, value)
        End Set
    End Property


    Private Shared Sub ReferenceIconOpacityChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.SaveIfNeeded(Function() this.ReferenceIconOpacity)
    End Sub

#End Region


#Region " DefaultFollowAction saved property "

    Private mDefaultFollowAction As FollowActionTypes = FollowActionTypes.ActiveProducer


    ' ReSharper disable once MemberCanBeInternal

    ''' <summary>
    ''' Default value for FollowAction.
    ''' </summary>
    Public Property DefaultFollowAction As FollowActionTypes
        Get
            Return mDefaultFollowAction
        End Get
        Set(value As FollowActionTypes)
            mDefaultFollowAction = value
            SaveIfNeeded(Function() DefaultFollowAction)
        End Set
    End Property

#End Region


#Region " AddPlace saved property "

    Private mAddPlace As AddPlaces = AddPlaces.After


    ''' <summary>
    ''' Where an add that names no place puts the new actions.
    ''' </summary>
    Public Property AddPlace As AddPlaces
        Get
            Return mAddPlace
        End Get
        Set(value As AddPlaces)
            mAddPlace = value
            SaveIfNeeded(Function() AddPlace)
        End Set
    End Property

#End Region


#Region " Skin dependency property "

    ''' <summary>
    ''' The Settings are loaded in SkinConfiguration constructor.
    ''' </summary>
    Public Shared ReadOnly SkinProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(Skin), GetType(SkinConfiguration), GetType(AppConfiguration),
        New PropertyMetadata(New SkinConfiguration()))


    <Category("Common Properties"), Description("Skin information - colours and fonts")>
    Public Property Skin As SkinConfiguration
        Get
            Return CType(GetValue(SkinProperty), SkinConfiguration)
        End Get
        Set(value As SkinConfiguration)
            SetValue(SkinProperty, value)
        End Set
    End Property


    Public ReadOnly Property SkinGeneric As ISkinConfiguration Implements IConfiguration.Skin
        Get
            Return Skin
        End Get
    End Property

#End Region


#Region " UseUpdateTimer dependency property "

    Public Shared ReadOnly UseUpdateTimerProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(UseUpdateTimer), GetType(Boolean), GetType(AppConfiguration))


    <Category("Common Properties"), Description("PowerPoint slide update flag")>
    Public Property UseUpdateTimer As Boolean Implements IPresenterStaticConfiguration.UseUpdateTimer
        Get
            Return CBool(GetValue(UseUpdateTimerProperty))
        End Get
        Set(value As Boolean)
            SetValue(UseUpdateTimerProperty, value)
        End Set
    End Property

#End Region


#Region " ShowDelayReferenceIcons dependency property "

    Public Shared ReadOnly ShowDelayReferenceIconsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ShowDelayReferenceIcons), GetType(Boolean), GetType(AppConfiguration),
        New PropertyMetadata(True, AddressOf ShowDelayReferenceIconsChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("Whether the playlist shows the delay reference icon of triggered parallel items")>
    Public Property ShowDelayReferenceIcons As Boolean
        Get
            Return CBool(GetValue(ShowDelayReferenceIconsProperty))
        End Get
        Set(value As Boolean)
            SetValue(ShowDelayReferenceIconsProperty, value)
        End Set
    End Property


    Private Shared Sub ShowDelayReferenceIconsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.SaveIfNeeded(Function() this.ShowDelayReferenceIcons)
    End Sub

#End Region


#Region " KeepOutputsAwake dependency property "

    Public Shared ReadOnly KeepOutputsAwakeProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(KeepOutputsAwake), GetType(Boolean), GetType(AppConfiguration),
        New PropertyMetadata(False, AddressOf KeepOutputsAwakeChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("Whether the shared output devices of the environment stay open between shows, playing silence")>
    Public Property KeepOutputsAwake As Boolean
        Get
            Return CBool(GetValue(KeepOutputsAwakeProperty))
        End Get
        Set(value As Boolean)
            SetValue(KeepOutputsAwakeProperty, value)
        End Set
    End Property


    Private Shared Sub KeepOutputsAwakeChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        OutputWarmUp.KeepOutputsAwake = CBool(args.NewValue)
        this.SaveIfNeeded(Function() this.KeepOutputsAwake)
    End Sub

#End Region


#Region " ResamplingQuality dependency property "

    Public Shared ReadOnly ResamplingQualityProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ResamplingQuality), GetType(ResamplingQualities), GetType(AppConfiguration),
        New PropertyMetadata(ResamplingQualities.High, AddressOf ResamplingQualityChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("How sounds whose sample rate differs from their output device's are converted")>
    Public Property ResamplingQuality As ResamplingQualities
        Get
            Return CType(GetValue(ResamplingQualityProperty), ResamplingQualities)
        End Get
        Set(value As ResamplingQualities)
            SetValue(ResamplingQualityProperty, value)
        End Set
    End Property


    Private Shared Sub ResamplingQualityChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        OutputDeviceHosts.ResamplingQuality = CType(args.NewValue, ResamplingQualities)
        this.SaveIfNeeded(Function() this.ResamplingQuality)
    End Sub

#End Region


#Region " KeepResampledBelowClipping dependency property "

    Public Shared ReadOnly KeepResampledBelowClippingProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(KeepResampledBelowClipping), GetType(Boolean), GetType(AppConfiguration),
        New PropertyMetadata(True, AddressOf KeepResampledBelowClippingChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("Whether a file converted to its output device's sample rate is held at the volume where its peaks stay below full scale")>
    Public Property KeepResampledBelowClipping As Boolean
        Get
            Return CBool(GetValue(KeepResampledBelowClippingProperty))
        End Get
        Set(value As Boolean)
            SetValue(KeepResampledBelowClippingProperty, value)
        End Set
    End Property


    Private Shared Sub KeepResampledBelowClippingChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        OutputDeviceHosts.KeepResampledBelowClipping = CBool(args.NewValue)
        this.SaveIfNeeded(Function() this.KeepResampledBelowClipping)
    End Sub

#End Region


#Region " ShowStartWaitMilliseconds dependency property "

    Public Shared ReadOnly ShowStartWaitMillisecondsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(ShowStartWaitMilliseconds), GetType(Integer), GetType(AppConfiguration),
        New PropertyMetadata(OutputDeviceHosts.DefaultShowStartWaitMilliseconds, AddressOf ShowStartWaitMillisecondsChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("The longest the first sound of a show waits for the other output devices to open [ms]; 0: only for its own")>
    Public Property ShowStartWaitMilliseconds As Integer
        Get
            Return CInt(GetValue(ShowStartWaitMillisecondsProperty))
        End Get
        Set(value As Integer)
            SetValue(ShowStartWaitMillisecondsProperty, value)
        End Set
    End Property


    Private Shared Sub ShowStartWaitMillisecondsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        OutputDeviceHosts.ShowStartWait = CInt(args.NewValue)
        this.SaveIfNeeded(Function() this.ShowStartWaitMilliseconds)
    End Sub

#End Region


#Region " WaveOutBufferMilliseconds dependency property "

    Public Shared ReadOnly WaveOutBufferMillisecondsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(WaveOutBufferMilliseconds), GetType(Integer), GetType(AppConfiguration),
        New PropertyMetadata(WaveOutAudioInterface.DefaultBufferMilliseconds, AddressOf WaveOutBufferMillisecondsChanged,
                             AddressOf CoerceWaveOutBufferMilliseconds))


    <SaveOnChange>
    <Category("Common Properties"), Description("The buffer of the Wave Out outputs [ms]: larger plays without gaps on a busy computer, smaller is heard sooner")>
    Public Property WaveOutBufferMilliseconds As Integer
        Get
            Return CInt(GetValue(WaveOutBufferMillisecondsProperty))
        End Get
        Set(value As Integer)
            SetValue(WaveOutBufferMillisecondsProperty, value)
        End Set
    End Property


    Private Shared Sub WaveOutBufferMillisecondsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        WaveOutAudioInterface.BufferMilliseconds = CInt(args.NewValue)
        OutputWarmUp.RequestRenew()
        this.SaveIfNeeded(Function() this.WaveOutBufferMilliseconds)
    End Sub


    Private Shared Function CoerceWaveOutBufferMilliseconds(obj As DependencyObject, value As Object) As Object
        Return WaveOutAudioInterface.CoerceBufferMilliseconds(CInt(value))
    End Function

#End Region


#Region " Output device properties "

    ''' <summary>
    ''' The choices of <see cref="ResamplingQuality"/>.
    ''' </summary>
    Public ReadOnly Property ResamplingQualityList As IEnumerable(Of ResamplingQualities) =
        {ResamplingQualities.High, ResamplingQualities.Fast}


    ''' <summary>
    ''' The choices of <see cref="WaveOutBufferMilliseconds"/>.
    ''' </summary>
    Public ReadOnly Property WaveOutBufferList As IEnumerable(Of Integer) = WaveOutAudioInterface.GetBufferChoices()


    ''' <summary>
    ''' The device hosts of the application, for the settings to show whether a sound is resampled now.
    ''' </summary>
    Public ReadOnly Property OutputHosts As IOutputDeviceHosts
        Get
            Return InterfaceMapper.GetImplementation(Of IOutputDeviceHosts)(True)
        End Get
    End Property

#End Region


#Region " PowerPointUpdateInterval dependency property "

    Public Shared ReadOnly PowerPointUpdateIntervalProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(PowerPointUpdateInterval), GetType(Integer), GetType(AppConfiguration),
        New FrameworkPropertyMetadata(4))


    <Category("Common Properties"), Description("PowerPoint slide update interval [minutes]")>
    Public Property PowerPointUpdateInterval As Integer Implements IPresenterStaticConfiguration.PowerPointUpdateInterval
        Get
            Return CInt(GetValue(PowerPointUpdateIntervalProperty))
        End Get
        Set(value As Integer)
            SetValue(PowerPointUpdateIntervalProperty, value)
        End Set
    End Property

#End Region


#Region " VolumeBlendMilliseconds dependency property "

    Public Shared ReadOnly VolumeBlendMillisecondsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(VolumeBlendMilliseconds), GetType(Integer), GetType(AppConfiguration),
        New PropertyMetadata(DeviceInput.DefaultBlendMilliseconds, AddressOf VolumeBlendMillisecondsChanged))


    ''' <summary>
    ''' The value for the player threads, which cannot read the dependency property.
    ''' </summary>
    Private mVolumeBlendMilliseconds As Integer = DeviceInput.DefaultBlendMilliseconds


    Private Shared Sub VolumeBlendMillisecondsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = DirectCast(obj, AppConfiguration)
        this.mVolumeBlendMilliseconds = CInt(args.NewValue)
    End Sub


    ''' <remarks>Read on any thread; set on the UI thread. A start after the change uses it.</remarks>
    <Category("Common Properties"), Description("How long a start and a manual change of volume, panning or mute blend in [ms]")>
    Public Property VolumeBlendMilliseconds As Integer Implements IVolumeConfiguration.VolumeBlendMilliseconds
        Get
            Return mVolumeBlendMilliseconds
        End Get
        Set(value As Integer)
            SetValue(VolumeBlendMillisecondsProperty, value)
        End Set
    End Property

#End Region


#Region " StopFadeMilliseconds dependency property "

    Public Shared ReadOnly StopFadeMillisecondsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(StopFadeMilliseconds), GetType(Integer), GetType(AppConfiguration),
        New PropertyMetadata(DeviceInput.DefaultFadeMilliseconds, AddressOf StopFadeMillisecondsChanged))


    ''' <summary>
    ''' The value for the player threads, which cannot read the dependency property.
    ''' </summary>
    Private mStopFadeMilliseconds As Integer = DeviceInput.DefaultFadeMilliseconds


    Private Shared Sub StopFadeMillisecondsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = DirectCast(obj, AppConfiguration)
        this.mStopFadeMilliseconds = CInt(args.NewValue)
    End Sub


    ''' <remarks>Read on any thread; set on the UI thread. A start after the change uses it.</remarks>
    <Category("Common Properties"), Description("How long a pause, a resume and a stop fade out or in [ms]")>
    Public Property StopFadeMilliseconds As Integer Implements IVolumeConfiguration.StopFadeMilliseconds
        Get
            Return mStopFadeMilliseconds
        End Get
        Set(value As Integer)
            SetValue(StopFadeMillisecondsProperty, value)
        End Set
    End Property

#End Region


#Region " IConfiguration.CurrentSkinPath property "

    ''' <summary>
    ''' Set new skin path and load the skin.
    ''' </summary>
    <SaveOnChange>
    Public Property CurrentSkinPath As String Implements IConfiguration.CurrentSkinPath
        Get
            Return My.Settings.CurrentSkin
        End Get
        Set(value As String)
            My.Settings.CurrentSkin = value
            SaveIfNeeded(Function() CurrentSkinPath)
            LoadSkinFromAppConfig()
        End Set
    End Property

#End Region


#Region " VoiceCommands read-only dependency property "

    Public Shared ReadOnly VoiceCommandsPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(VoiceCommands), GetType(VoiceCommandConfigItemCollection), GetType(AppConfiguration),
        New FrameworkPropertyMetadata(New VoiceCommandConfigItemCollection()))


    Public Shared ReadOnly VoiceCommandsProperty As DependencyProperty = VoiceCommandsPropertyKey.DependencyProperty


    ''' <summary>
    ''' This list is essentially a copy of <see cref="AppCommandList"/>.
    ''' </summary>
    <Category("Common Properties"), Description("A list of voice command definitions")>
    Public Property VoiceCommands As VoiceCommandConfigItemCollection Implements IVoiceConfiguration.VoiceCommands
        Get
            Return CType(GetValue(VoiceCommandsProperty), VoiceCommandConfigItemCollection)
        End Get
        Private Set(value As VoiceCommandConfigItemCollection)
            SetValue(VoiceCommandsPropertyKey, value)
        End Set
    End Property

#End Region


#Region " IsVoiceControlEnabled dependency property "

    Public Shared ReadOnly IsVoiceControlEnabledProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(IsVoiceControlEnabled), GetType(Boolean), GetType(AppConfiguration),
        New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf IsVoiceControlEnabledChangedHandler)))


    <Category("Common Properties"), Description("Whether voice control is enabled; mapped from current environment")>
    Public Property IsVoiceControlEnabled As Boolean Implements IVoiceConfiguration.IsVoiceControlEnabled
        Get
            Return CBool(GetValue(IsVoiceControlEnabledProperty))
        End Get
        Set(value As Boolean)
            SetValue(IsVoiceControlEnabledProperty, value)
        End Set
    End Property


    Private Shared Sub IsVoiceControlEnabledChangedHandler(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = DirectCast(obj, AppConfiguration)
        this.mCurrentEnvironment.IsVoiceControlEnabled = CBool(args.NewValue)
    End Sub

#End Region


#Region " VoiceControlFeedbackChannel dependency property "

    Public Shared ReadOnly VoiceControlFeedbackChannelProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(VoiceControlFeedbackChannel), GetType(Integer), GetType(AppConfiguration),
        New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf VoiceControlFeedbackChannelChangedHandler)))


    <SaveOnChange>
    <Category("Common Properties"), Description("Which audio channel to use for voice feedback; general, not per environment")>
    Public Property VoiceControlFeedbackChannel As Integer Implements IVoiceConfiguration.VoiceControlFeedbackChannel
        Get
            Return CInt(GetValue(VoiceControlFeedbackChannelProperty))
        End Get
        Set(value As Integer)
            SetValue(VoiceControlFeedbackChannelProperty, value)
        End Set
    End Property


    Private Shared Sub VoiceControlFeedbackChannelChangedHandler(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = DirectCast(obj, AppConfiguration)
        this.SaveIfNeeded(Function() this.VoiceControlFeedbackChannel)
    End Sub

#End Region


#Region " VoiceControlFeedbackVoice dependency property "

    Public Shared ReadOnly VoiceControlFeedbackVoiceProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(VoiceControlFeedbackVoice), GetType(String), GetType(AppConfiguration),
        New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf VoiceControlFeedbackVoiceChangedHandler)))


    <SaveOnChange>
    <Category("Common Properties"), Description("Which pre-installed voice to use for voice feedback; general, not per environment")>
    Public Property VoiceControlFeedbackVoice As String Implements IVoiceConfiguration.VoiceControlFeedbackVoice
        Get
            Return CStr(GetValue(VoiceControlFeedbackVoiceProperty))
        End Get
        Set(value As String)
            SetValue(VoiceControlFeedbackVoiceProperty, value)
        End Set
    End Property


    Private Shared Sub VoiceControlFeedbackVoiceChangedHandler(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = DirectCast(obj, AppConfiguration)

        If Not this.mLoading Then
            InterfaceMapper.GetImplementation(Of ISpeechSynthesizer)(True)?.Setup()
        End If

        this.SaveIfNeeded(Function() this.VoiceControlFeedbackVoice)
    End Sub

#End Region


#Region " VoiceFeedbackErrors dependency property "

    Public Shared ReadOnly VoiceFeedbackErrorsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(VoiceFeedbackErrors), GetType(Boolean), GetType(AppConfiguration),
        New PropertyMetadata(True, AddressOf VoiceFeedbackErrorsChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("Whether the voice feedback speaks errors; general, not per environment")>
    Public Property VoiceFeedbackErrors As Boolean Implements IVoiceConfiguration.VoiceFeedbackErrors
        Get
            Return CBool(GetValue(VoiceFeedbackErrorsProperty))
        End Get
        Set(value As Boolean)
            SetValue(VoiceFeedbackErrorsProperty, value)
        End Set
    End Property


    Private Shared Sub VoiceFeedbackErrorsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.SaveIfNeeded(Function() this.VoiceFeedbackErrors)
    End Sub

#End Region


#Region " VoiceFeedbackWarnings dependency property "

    Public Shared ReadOnly VoiceFeedbackWarningsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(VoiceFeedbackWarnings), GetType(Boolean), GetType(AppConfiguration),
        New PropertyMetadata(False, AddressOf VoiceFeedbackWarningsChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("Whether the voice feedback speaks warnings; general, not per environment")>
    Public Property VoiceFeedbackWarnings As Boolean Implements IVoiceConfiguration.VoiceFeedbackWarnings
        Get
            Return CBool(GetValue(VoiceFeedbackWarningsProperty))
        End Get
        Set(value As Boolean)
            SetValue(VoiceFeedbackWarningsProperty, value)
        End Set
    End Property


    Private Shared Sub VoiceFeedbackWarningsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.SaveIfNeeded(Function() this.VoiceFeedbackWarnings)
    End Sub

#End Region


#Region " VoiceFeedbackConfirmations dependency property "

    Public Shared ReadOnly VoiceFeedbackConfirmationsProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(VoiceFeedbackConfirmations), GetType(Boolean), GetType(AppConfiguration),
        New PropertyMetadata(True, AddressOf VoiceFeedbackConfirmationsChanged))


    <SaveOnChange>
    <Category("Common Properties"), Description("Whether the voice feedback speaks confirmations and other information; general, not per environment")>
    Public Property VoiceFeedbackConfirmations As Boolean Implements IVoiceConfiguration.VoiceFeedbackConfirmations
        Get
            Return CBool(GetValue(VoiceFeedbackConfirmationsProperty))
        End Get
        Set(value As Boolean)
            SetValue(VoiceFeedbackConfirmationsProperty, value)
        End Set
    End Property


    Private Shared Sub VoiceFeedbackConfirmationsChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        this.SaveIfNeeded(Function() this.VoiceFeedbackConfirmations)
    End Sub

#End Region


#Region " EnvironmentSettingsList dependency property "

    Private Shared ReadOnly EnvironmentSettingsListPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(EnvironmentSettingsList), GetType(BindingList(Of AppEnvironmentConfiguration)), GetType(AppConfiguration),
        New PropertyMetadata(New BindingList(Of AppEnvironmentConfiguration)()))


    Public Shared ReadOnly EnvironmentSettingsListProperty As DependencyProperty = EnvironmentSettingsListPropertyKey.DependencyProperty


    <SaveOnChange>
    <Category("Common Properties"), Description("A list of environment-dependant settings")>
    Public ReadOnly Property EnvironmentSettingsList As BindingList(Of AppEnvironmentConfiguration)
        Get
            Return CType(GetValue(EnvironmentSettingsListProperty), BindingList(Of AppEnvironmentConfiguration))
        End Get
    End Property

#End Region


#Region " EnvironmentName dependency property "

    Public Shared ReadOnly EnvironmentNameProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(EnvironmentName), GetType(String), GetType(AppConfiguration),
        New PropertyMetadata(New PropertyChangedCallback(AddressOf EnvironmentNameChanged)))


    <SaveOnChange>
    <Category("Common Properties"), Description("Name of the currently set environment")>
    Public Property EnvironmentName As String Implements IConfiguration.EnvironmentName
        Get
            Return CStr(GetValue(EnvironmentNameProperty))
        End Get
        Set(value As String)
            SetValue(EnvironmentNameProperty, value)
        End Set
    End Property


    ''' <summary>
    ''' Set the current environment to the one given by <see cref="EnvironmentName"/> property.
    ''' If not found, set to the first one.
    ''' </summary>
    Private Shared Sub EnvironmentNameChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = CType(obj, AppConfiguration)
        Dim newName = CStr(args.NewValue)
        this.SaveIfNeeded(Function() this.EnvironmentName)

        Dim env = If(this.EnvironmentSettingsList.FirstOrDefault(Function(e) e.Name = newName),
                     this.EnvironmentSettingsList.FirstOrDefault())

        If env Is Nothing Then Return
        If ReferenceEquals(this.CurrentEnvironment, env) Then Return

        this.CurrentEnvironment = env
        this.RefreshEnvironmentChoices()
        this.EnvironmentName = env.Name
        InterfaceMapper.GetImplementation(Of ISpeechSynthesizer)().Setup()

        ' If already loaded, change. If not, or while a playlist is being loaded, the playlist does it.
        If this.CurrentActionCollection Is Nothing OrElse this.mIsPlaylistLoading Then Return

        this.CurrentActionCollection.EnvironmentName = env.Name
    End Sub

#End Region

#End Region


#Region " Not saved properties "

#Region " XxxStep properties "

    Public Property VolumeStep As Single = 0.05


    Public Property PanningStep As Single = 0.05


    Public Property CoordinateStep As Single = 0.05

#End Region


#Region " IVolumeConfiguration properties "

    ''' <summary>
    ''' The difference in volume below this value is ignored.
    ''' </summary>
    Public Property VolumePrecision As Single = 0.01F Implements IVolumeConfiguration.VolumePrecision


    ''' <summary>
    ''' The difference in balance below this value is ignored.
    ''' </summary>
    Public Property BalancePrecision As Single = 0.01F Implements IVolumeConfiguration.BalancePrecision

#End Region


#Region " DefaultDuration property "

    ''' <summary>
    ''' When the duration for effect is not defined.
    ''' </summary>
    Public Property DefaultDuration As TimeSpan = TimeSpan.FromSeconds(1) Implements IEffectDurationConfiguration.DefaultDuration

#End Region


#Region " PresenterVersion dependency property "

    Public Shared ReadOnly PresenterVersionProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(PresenterVersion), GetType(Integer), GetType(AppConfiguration))


    <Category("Common Properties"), Description("Changed whenever a new presenter update is received")>
    Public Property PresenterVersion As Integer Implements IPresenterStaticConfiguration.PresenterVersion
        Get
            Return CInt(GetValue(PresenterVersionProperty))
        End Get
        Set(value As Integer)
            SetValue(PresenterVersionProperty, value)
        End Set
    End Property


    Private Sub UpdatePresenterVersion(presenterIndex As Integer)
        PresenterVersion = 1 - PresenterVersion
    End Sub

#End Region


#Region " SynthesizedVoices property "

    ''' <summary>
    ''' When the duration for effect is not defined.
    ''' </summary>
    Public ReadOnly Property SynthesizedVoices As IEnumerable(Of String)
        Get
            Dim synth = InterfaceMapper.GetImplementation(Of ISpeechSynthesizer)()
            Return synth.SynthesizedVoices
        End Get
    End Property

#End Region


#Region " EnvironmentChoices read-only property "

    ''' <summary>
    ''' The environments the settings window offers: those of the open playlist, of any computer, in its order, and the
    ''' current one.
    ''' </summary>
    ''' <remarks>UI thread. The local settings of the other environments stay in <see cref="EnvironmentSettingsList"/>.</remarks>
    Public ReadOnly Property EnvironmentChoices As New ObservableCollection(Of AppEnvironmentConfiguration)()


    ''' <summary>
    ''' Bring <see cref="EnvironmentChoices"/> up to date in place: the current environment, which the drop-down shows,
    ''' is never taken out.
    ''' </summary>
    Private Sub RefreshEnvironmentChoices()
        Dim names = If(CurrentActionCollectionTyped?.EnvironmentList.Select(Function(e) e.Name),
                       Enumerable.Empty(Of String)())
        Dim offered = AppEnvironmentConfiguration.SelectOffered(EnvironmentSettingsList, names, mCurrentEnvironment)

        For idx = 0 To offered.Count - 1
            Dim oldIdx = EnvironmentChoices.IndexOf(offered(idx))

            If oldIdx < 0 Then
                EnvironmentChoices.Insert(idx, offered(idx))
            ElseIf oldIdx <> idx Then
                EnvironmentChoices.Move(oldIdx, idx)
            End If
        Next

        While EnvironmentChoices.Count > offered.Count
            EnvironmentChoices.RemoveAt(EnvironmentChoices.Count - 1)
        End While
    End Sub

#End Region


#Region " CurrentActionCollection dependency property "

    Public Shared ReadOnly CurrentActionCollectionProperty As DependencyProperty = DependencyProperty.Register(
        NameOf(CurrentActionCollection), GetType(IPlaylist), GetType(AppConfiguration),
        New FrameworkPropertyMetadata(New PropertyChangedCallback(AddressOf CurrentPlaylistChanged)))


    <Category("Common Properties"), Description("Reference to the currently opened playlist")>
    Public Property CurrentActionCollection As IPlaylist Implements IConfiguration.CurrentActionCollection
        Get
            Return CType(GetValue(CurrentActionCollectionProperty), IPlaylist)
        End Get
        Set(value As IPlaylist)
            SetValue(CurrentActionCollectionProperty, value)
        End Set
    End Property


    <Category("Common Properties"), Description("Reference to the currently opened playlist")>
    Public Property CurrentActionCollectionTyped As PlayerActionCollection
        Get
            Return CType(GetValue(CurrentActionCollectionProperty), PlayerActionCollection)
        End Get
        Set(value As PlayerActionCollection)
            SetValue(CurrentActionCollectionProperty, value)
        End Set
    End Property


    Private Shared Sub CurrentPlaylistChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = DirectCast(obj, AppConfiguration)
        Dim newList = CType(args.NewValue, IPlaylist)
        this.mCurrentPlaylist = newList
        this.RefreshEnvironmentChoices()
        OutputWarmUp.Request()
    End Sub


    Private WithEvents mCurrentPlaylist As IPlaylist


    Private Sub CurrentPlaylistPropertyChanged(sender As Object, args As PropertyChangedEventArgs) _
    Handles mCurrentPlaylist.PropertyChanged
        Dispatcher.BeginInvoke(Sub() InvalidateProperty(CurrentActionCollectionProperty))

        ' Another environment of the playlist applied
        If args.PropertyName = NameOf(IPlaylist.CurrentEnvironment) Then
            OutputWarmUp.Request()
        End If

        ' Environments added, removed, renamed or moved in the playlist
        If args.PropertyName = NameOf(PlayerActionCollection.EnvironmentList) Then
            Dispatcher.BeginInvoke(Sub() RefreshEnvironmentChoices())
        End If
    End Sub

#End Region


#Region " CurrentEnvironment read-only dependency property "

    Private Shared ReadOnly CurrentEnvironmentPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(CurrentEnvironment), GetType(AppEnvironmentConfiguration), GetType(AppConfiguration),
        New FrameworkPropertyMetadata(New AppEnvironmentConfiguration(), New PropertyChangedCallback(AddressOf CurrentEnvironmentChanged)))


    Public Shared ReadOnly CurrentEnvironmentProperty As DependencyProperty = CurrentEnvironmentPropertyKey.DependencyProperty


    <Category("Common Properties"), Description("Current set of environment-dependant settings")>
    Public Property CurrentEnvironment As INotifyPropertyChanged Implements IConfiguration.CurrentEnvironment
        Get
            Return CType(GetValue(CurrentEnvironmentProperty), INotifyPropertyChanged)
        End Get
        Private Set(value As INotifyPropertyChanged)
            SetValue(CurrentEnvironmentPropertyKey, value)
        End Set
    End Property


    ''' <summary>
    ''' Property changed listener
    ''' </summary>
    Private WithEvents mCurrentEnvironment As AppEnvironmentConfiguration


    ''' <summary>
    ''' Update related dependencies.
    ''' </summary>
    Private Shared Sub CurrentEnvironmentChanged(obj As DependencyObject, args As DependencyPropertyChangedEventArgs)
        Dim this = DirectCast(obj, AppConfiguration)
        Dim appSett = TryCast(args.NewValue, AppEnvironmentConfiguration)
        If appSett Is Nothing Then Return

        this.mCurrentEnvironment = appSett

        SetUpAudioLib()
        SetUpTextLib()
        this.IsVoiceControlEnabled = appSett.IsVoiceControlEnabled
        InterfaceMapper.SetInstance(Of IVoiceConfiguration)(this)
    End Sub


    ''' <summary>
    ''' Map related properties, check saving.
    ''' </summary>
    Private Sub CurrentEnvironmentPropertyChanged(sender As Object, args As PropertyChangedEventArgs) Handles mCurrentEnvironment.PropertyChanged
        Select Case args.PropertyName
            Case NameOf(AppEnvironmentConfiguration.IsVoiceControlEnabled)
                IsVoiceControlEnabled = mCurrentEnvironment.IsVoiceControlEnabled
        End Select

        Dim ownedArgs = TryCast(args, OwnedPropertyChangedEventArgs)
        Dim owner = ownedArgs?.PropertyOwner
        SaveIfNeeded(args.PropertyName, owner)
    End Sub

#End Region

#End Region


#Region " Singleton "

    Public Shared ReadOnly Property Instance As AppConfiguration = New AppConfiguration()


    Public Shared ReadOnly Property CurrentEnvironmentName As String
        Get
            Return Instance.EnvironmentName
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    Private Sub New()
        AddHandler PresenterFactory.PresenterChanged, AddressOf UpdatePresenterVersion
        LoadSettings()
        AddHandler EnvironmentSettingsList.ListChanged, AddressOf EnvironmentSettingsListChanged
        AddHandler ConfigurationManager.ConfigurationChanged, AddressOf SaveSettings
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' A local environment added, removed or renamed: the offer follows.
    ''' </summary>
    Private Sub EnvironmentSettingsListChanged(sender As Object, args As ListChangedEventArgs)
        RefreshEnvironmentChoices()
    End Sub

#End Region


#Region " AppSettings utility "

    Private mLoading As Boolean


    ''' <summary>
    ''' Load settings from app.config.
    ''' </summary>
    Private Sub LoadSettings()
        mLoading = True

        ' Load standard configuration section
        With My.Settings
            If Not .Upgraded Then
                .Upgrade()
                EnvironmentConfigurationSection.Upgrade()
                .Upgraded = True
            End If

            LastPlaylistFile = .LastPlaylistFile
            SaveTick = .SaveTick
            PlaybackTick = .PlaybackTick
            DefaultFollowAction = .DefaultFollowAction
            AddPlace = .AddPlace
            UseUpdateTimer = .UseUpdateTimer
            ShowDelayReferenceIcons = .ShowDelayReferenceIcons
            PowerPointUpdateInterval = .PowerPointUpdateInterval
            VolumeBlendMilliseconds = .VolumeBlendMilliseconds
            StopFadeMilliseconds = .StopFadeMilliseconds
            KeepOutputsAwake = .KeepOutputsAwake
            ResamplingQuality = .ResamplingQuality
            KeepResampledBelowClipping = .KeepResampledBelowClipping
            ShowStartWaitMilliseconds = .ShowStartWaitMilliseconds
            WaveOutBufferMilliseconds = .WaveOutBufferMilliseconds
            RecentPlaylistCount = .RecentPlaylistCount
            VoiceFeedbackErrors = .VoiceFeedbackErrors
            VoiceFeedbackWarnings = .VoiceFeedbackWarnings
            VoiceFeedbackConfirmations = .VoiceFeedbackConfirmations

            VoiceCommands.CopyFrom(.VoiceCommands)
            CheckVoiceCommands(VoiceCommands)

            LoadSkinFromAppConfig()
        End With

        ' Load environment settings list
        Dim envList = EnvironmentConfigurationSection.EnvSection.Environments
        For Each envConfig In envList
            Dim envSett As New AppEnvironmentConfiguration With {
                .Name = envConfig.Name,
                .IsEditEnabled = envConfig.IsEditEnabled,
                .IsPositionChangeEnabled = envConfig.IsPositionChangeEnabled,
                .IsVoiceControlEnabled = envConfig.IsVoiceControlEnabled,
                .PlayerWindowPosition = envConfig.PlayerWindowPosition,
                .MainWindowSplit = envConfig.MainWindowSplit,
                .StatusWindowSplit = envConfig.StatusWindowSplit
            }

            envSett.PlayerWindowPosition.LimitByDisplay()
            EnvironmentSettingsList.Add(envSett)
        Next

        ' None defined - create a default one
        If EnvironmentSettingsList.IsEmpty() Then
            EnvironmentSettingsList.Add(New AppEnvironmentConfiguration())
        End If

        ' Set the current configuration. Many things are updated in this setter.
        EnvironmentName = My.Settings.EnvironmentName

        ' The voice feedback is general; settings of an older player kept it per environment: the current one's is taken
        If My.Settings.IsVoiceFeedbackGeneral Then
            VoiceControlFeedbackChannel = My.Settings.VoiceControlFeedbackChannel
            VoiceControlFeedbackVoice = My.Settings.VoiceControlFeedbackVoice
        Else
            Dim source = VoiceFeedbackMigration.FindSource(
                envList.Cast(Of EnvironmentConfigurationElement)(), My.Settings.EnvironmentName)
            VoiceControlFeedbackChannel = If(source?.VoiceControlFeedbackChannel, 0)
            VoiceControlFeedbackVoice = source?.VoiceControlFeedbackVoice
            My.Settings.IsVoiceFeedbackGeneral = True
        End If

        mLoading = False
    End Sub


    ''' <summary>
    ''' Save all settings in app.config.
    ''' </summary>
    Public Sub SaveSettings()
        ' Do not save while loading
        If mLoading Then Return

        ' Plain settings
        With My.Settings
            .LastPlaylistFile = LastPlaylistFile
            .SaveTick = SaveTick
            .PlaybackTick = PlaybackTick
            .DefaultFollowAction = DefaultFollowAction
            .AddPlace = AddPlace
            .UseUpdateTimer = UseUpdateTimer
            .ShowDelayReferenceIcons = ShowDelayReferenceIcons
            .PowerPointUpdateInterval = PowerPointUpdateInterval
            .VolumeBlendMilliseconds = VolumeBlendMilliseconds
            .StopFadeMilliseconds = StopFadeMilliseconds
            .KeepOutputsAwake = KeepOutputsAwake
            .ResamplingQuality = ResamplingQuality
            .KeepResampledBelowClipping = KeepResampledBelowClipping
            .ShowStartWaitMilliseconds = ShowStartWaitMilliseconds
            .WaveOutBufferMilliseconds = WaveOutBufferMilliseconds
            .VoiceControlFeedbackChannel = VoiceControlFeedbackChannel
            .VoiceControlFeedbackVoice = VoiceControlFeedbackVoice
            .IsVoiceFeedbackGeneral = True
            .VoiceFeedbackErrors = VoiceFeedbackErrors
            .VoiceFeedbackWarnings = VoiceFeedbackWarnings
            .VoiceFeedbackConfirmations = VoiceFeedbackConfirmations
            .RecentPlaylistCount = RecentPlaylistCount
            .VoiceCommands = VoiceCommands
        End With

        ' Rebuild environment setting collection
        Dim envSection = EnvironmentConfigurationSection.EnvSection
        Dim envList = envSection.Environments
        envList.Clear()

        ' The voice feedback is general; it is written into every environment for an older player
        For Each envSett In EnvironmentSettingsList
            Dim envConfig As New EnvironmentConfigurationElement With {
                .Name = envSett.Name,
                .IsEditEnabled = envSett.IsEditEnabled,
                .IsPositionChangeEnabled = envSett.IsPositionChangeEnabled,
                .IsVoiceControlEnabled = envSett.IsVoiceControlEnabled,
                .VoiceControlFeedbackChannel = VoiceControlFeedbackChannel,
                .VoiceControlFeedbackVoice = VoiceControlFeedbackVoice,
                .PlayerWindowPosition = envSett.PlayerWindowPosition,
                .MainWindowSplit = envSett.MainWindowSplit,
                .StatusWindowSplit = envSett.StatusWindowSplit
            }

            envList.Add(envConfig)
        Next

        envSection.Save()
        My.Settings.Save()
    End Sub


    ''' <summary>
    ''' Save settings immediatelly, if the property being changed is configured for this.
    ''' This is done by marking the property with SaveOnChangeAttribute.
    ''' </summary>
    Private Sub SaveIfNeeded(Of T)(prop As Expressions.Expression(Of Func(Of T)), Optional sender As Object = Nothing)
        Dim propName = PropertyChangedHelper.GetPropertyName(prop)
        SaveIfNeeded(propName, sender)
    End Sub


    ''' <summary>
    ''' Save settings immediatelly, if the property being changed is configured for this.
    ''' This is done by marking the property with SaveOnChangeAttribute.
    ''' </summary>
    Private Sub SaveIfNeeded(propName As String, Optional sender As Object = Nothing)
        If sender Is Nothing Then sender = Me
        Dim pi = sender.GetType().GetProperty(propName)

        ' If the property is not found, let's hope the changes are saved by other means
        ' (e.g. ConfigurationChanged event)
        If pi Is Nothing Then Return

        ' The property exists and not marked
        If pi.GetCustomAttribute(Of SaveOnChangeAttribute)() Is Nothing Then Return

        SaveSettings()
    End Sub

#End Region


#Region " Environment methods "

    ''' <summary>
    ''' Set while a playlist being loaded switches the environment: the open playlist is not changed.
    ''' </summary>
    Private mIsPlaylistLoading As Boolean


    ''' <summary>
    ''' Add the environments of a loaded playlist that this computer does not have, as copies of the current one,
    ''' and make <paramref name="envName"/> current.
    ''' </summary>
    ''' <remarks>
    ''' The local environments keep their settings and none is removed: the list stays bound to the settings window,
    ''' and the current environment stays in it.
    ''' </remarks>
    Public Sub SetEnvironments(envList As IEnumerable(Of IPlaylistConfigurationItem), envName As String) Implements IConfiguration.SetEnvironments
        Dim current = If(mCurrentEnvironment, New AppEnvironmentConfiguration())

        If Not EnvironmentSettingsList.Contains(current) Then
            EnvironmentSettingsList.Add(current)
        End If

        AppEnvironmentConfiguration.AddMissing(EnvironmentSettingsList, envList.Select(Function(e) e.Name), current)

        If envName = EnvironmentName Then Return

        mIsPlaylistLoading = True

        Try
            EnvironmentName = envName
        Finally
            mIsPlaylistLoading = False
        End Try
    End Sub


    ''' <summary>
    ''' Create a clone of the current environment configuration,
    ''' under a new name, and add it to the list.
    ''' </summary>
    Public Sub CloneCurrentEnvironment(newName As String)
        Dim newEnv = mCurrentEnvironment.Clone(Of AppEnvironmentConfiguration)()
        newEnv.Name = newName
        EnvironmentSettingsList.Add(newEnv)
    End Sub

#End Region


#Region " Channel utility "

    Public Shared Sub SetUpAudioLib()
        If Instance Is Nothing Then Return

        ' Set default interface
        InterfaceMapper.SetType(Of IAudioOutputInterface, WaveOutAudioInterface)()

        InterfaceMapper.SetType(Of IAudioPlayer, NAudioPlayer)()
        InterfaceMapper.SetType(Of IVoicePlayer, NAudioPlayer)()
    End Sub


    Public Shared Sub SetUpTextLib()
        If Instance Is Nothing Then Return

        InterfaceMapper.SetInstance(Of ITextRendererFactory)(New TextRendererFactory())

        ' Set default interface
        InterfaceMapper.SetType(Of ITextOutputInterface, RenderTextInterface)()
    End Sub

#End Region


#Region " Skin utilities "

    ''' <summary>
    ''' Load the skin file named in the settings; without one, or when the file cannot be opened, the default skin.
    ''' </summary>
    Public Sub LoadSkinFromAppConfig()
        Dim path = My.Settings.CurrentSkin

        If String.IsNullOrWhiteSpace(path) OrElse Not File.Exists(path) Then
            LoadDefaultSkin()
            Return
        End If

        Dim ignored As IList(Of String)

        Try
            Using skinStream = File.OpenRead(path)
                ignored = Skin.Load(skinStream)
            End Using

        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            LoadDefaultSkin()
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogFileError("Skin: ""{0}"" cannot be read, the default skin is used. {1}", path, ex.Message)
            Return
        End Try

        LogIgnoredSkinSettings(ignored)
    End Sub


    ''' <summary>
    ''' Load the default skin embedded in the application; the built-in values when it cannot be read.
    ''' </summary>
    Private Sub LoadDefaultSkin()
        Dim skinStream = DefaultSkin.Open()

        If skinStream Is Nothing Then
            Skin.LoadDefault()
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogWarning("Skin: the default skin is missing in the application, the built-in colours are used.")
            Return
        End If

        Using skinStream
            LogIgnoredSkinSettings(Skin.Load(skinStream))
        End Using
    End Sub


    Private Shared Sub LogIgnoredSkinSettings(ignored As IEnumerable(Of String))
        For Each name In ignored
            InterfaceMapper.GetImplementation(Of IMessageLog)(True)?.LogWarning("Skin: setting ""{0}"" not known or not readable, ignored.", name)
        Next
    End Sub

#End Region


#Region " Voice command utility "

    ''' <summary>
    ''' In case the app has changed, and the settings need to be updated.
    ''' Compare <paramref name="cmdList"/> with the commands in the application (see <see cref="AppCommandList"/>).
    ''' Add missing commands, remove non-existing ones; a stored phrase that is a former default takes the new default
    ''' (<see cref="CommandList.UpgradePhrase"/>).
    ''' Modifies <paramref name="cmdList"/>.
    ''' </summary>
    Private Shared Sub CheckVoiceCommands(cmdList As VoiceCommandConfigItemCollection)
        Dim newList As New VoiceCommandConfigItemCollection

        ' Add commands in the app but not in command list as disabled.
        ' Keeps the order of the app commands.
        For Each appGroup In AppCommandList
            For Each appCmd In appGroup
                Dim toAdd = If(cmdList.FirstOrDefault(Function(c) c.CommandName = appCmd.CommandName),
                    New VoiceCommandConfigItem(appCmd.CommandName, appCmd.DefaultText) With {
                        .IsEnabled = False
                    })

                toAdd.RecognitionText = UpgradePhrase(appCmd.CommandName, toAdd.RecognitionText)
                toAdd.Definition = appCmd

                newList.Add(toAdd)
            Next
        Next

        cmdList.Clear()

        For Each newItem In newList
            cmdList.Add(newItem)
        Next
    End Sub

#End Region

End Class
