Imports AudioChannelLibrary


''' <summary>
''' The bare minimum for playing and applying effects on audio.
''' </summary>
Public Interface ISoundProducer
    Inherits IPlayerAction, IVolumeController

    ''' <summary>
    ''' The playback position was changed from outside the action, e.g. from UI.
    ''' </summary>
    <CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1009:DeclareEventHandlersCorrectly")>
    Event PositionChanged(sender As ISoundProducer)


    ''' <summary>
    ''' THe natural end of playback has been reached.
    ''' </summary>
    <CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1009:DeclareEventHandlersCorrectly")>
    Event EndReached(sender As ISoundProducer)


    ''' <summary>
    ''' The sound could not be started (its file is missing or cannot be opened); no end follows.
    ''' </summary>
    ''' <remarks>Raised on the UI thread (the start) or on the player's thread (the open).</remarks>
    <CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1009:DeclareEventHandlersCorrectly")>
    Event StartFailed(sender As ISoundProducer)


    ''' <summary>
    ''' To keep the original volume setting intact.
    ''' </summary>
    Property IsMuted As Boolean


    ''' <summary>
    ''' Effective (animated) volume (0-1) for UI.
    ''' </summary>
    ReadOnly Property EffectiveVolume As Double


    ''' <summary>
    ''' Stereo balance (-1 - 1), as saved; a panning effect never changes it.
    ''' </summary>
    Property Balance As Double


    ''' <summary>
    ''' Effects applied to this producer.
    ''' </summary>
    Property Effects As IList(Of ISoundAutomation)


    ''' <summary>
    ''' Automatically generated effects, not visible in the UI.
    ''' </summary>
    ''' <remarks>
    ''' A list never changed once set: the UI thread sets the one the library made
    ''' (<see cref="AudioActions.GeneratedEffects"/>), any thread reads the one it finds.
    ''' </remarks>
    Property GeneratedEffects As IReadOnlyList(Of ISoundAutomation)


    ''' <summary>
    ''' The "play from here" mark where a start by the operator begins; Nothing when there is no mark or it lies
    ''' outside the played part.
    ''' </summary>
    ''' <remarks>Read by the library on a pool thread.</remarks>
    ReadOnly Property UsablePlayFromPosition As TimeSpan?


    ''' <summary>
    ''' Prepare a start at the given play position instead of the start position.
    ''' </summary>
    ''' <remarks>Runs on the UI thread, instead of <see cref="IPlayerAction.PrepareStart"/>.</remarks>
    Sub PrepareStartAt(position As TimeSpan)


    ''' <summary>
    ''' Whether the sound can be started now: not when its source is missing or does not answer.
    ''' </summary>
    ''' <remarks>
    ''' Called by the library on its worker thread before a start; may read the disk, changes nothing on the item.
    ''' A sound that cannot start is reported on the UI thread (<see cref="ReportCannotStart"/>).
    ''' </remarks>
    Function CheckCanStart() As StartChecks


    ''' <summary>
    ''' The library has passed over this sound: mark it and tell the operator what its check found.
    ''' </summary>
    ''' <remarks>Runs on the UI thread, while the actions of the library are applied.</remarks>
    Sub ReportCannotStart(check As StartChecks)


    ''' <summary>
    ''' Get currently effective volume for the producer,
    ''' when asked by an automation.
    ''' The first automation always gets the playback volume.
    ''' </summary>
    Function GetEffectiveVolume() As Double


    ''' <summary>
    ''' Set effective volume for the producer.
    ''' If there are several automations involved, only after the last one has set
    ''' the volume, it is effectuated.
    ''' </summary>
    Sub SetEffectiveVolume(sender As ISoundAutomation, newVolume As Double)


    ''' <summary>
    ''' What a panning effect can move on this producer; Nothing when none can (fixed to channels).
    ''' </summary>
    ''' <remarks>A panning effect of another mode leaves the producer alone.</remarks>
    ReadOnly Property PositionMode As PositionAutomationModes?


    ''' <summary>
    ''' The position from the saved settings, in the terms of <see cref="PositionMode"/>.
    ''' </summary>
    ReadOnly Property OwnPosition As SoundPosition


    ''' <summary>
    ''' Effective (animated) position for UI: the own position unless a panning effect moves it.
    ''' </summary>
    ReadOnly Property EffectivePosition As SoundPosition


    ''' <summary>
    ''' Get the position after the panning effects applied so far at the current play position, when asked by a
    ''' panning effect; the first one asking gets the own position.
    ''' </summary>
    Function GetEffectivePosition() As SoundPosition


    ''' <summary>
    ''' Set the effective position; with several panning effects only the last one playing effectuates it.
    ''' Nothing returns to the own position.
    ''' </summary>
    ''' <remarks>Never changes the saved balance or coordinates.</remarks>
    Sub SetEffectivePosition(sender As ISoundAutomation, position As SoundPosition?)


    ''' <summary>
    ''' Simulate that the producer naturally reached the end of sound.
    ''' </summary>
    ''' <remarks>Used for stop-effects.</remarks>
    Sub SimulateEndReached()

End Interface
