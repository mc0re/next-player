Public Module CommandList

#Disable Warning CC0108 ' You should use nameof instead of the parameter element name string
    ''' <summary>
    ''' The commands of voice control, by group.
    ''' </summary>
    ''' <remarks>
    ''' A command's name is the key of its stored setting and of its routed command, so it stays: "StopCommand" is the
    ''' operator's pause.
    ''' </remarks>
    <CodeAnalysis.SuppressMessage("Design", "CC0021:You should use nameof instead of the parameter element name string",
                                  Justification:="These are string constants, not names")>
    Public ReadOnly AppCommandList As New VoiceCommandDescriptionGroup() From {
        {"Playlist control", New VoiceCommandDescriptionCollection() From {
            {"PlayNextCommand", "Play next action", "Next"},
            {"PlayAgainCommand", "Replay the active action", "Replay"},
            {"ResetPlaylistCommand", "Stop all actions and reset the playlist", "Reset playlist"},
            {"StartPlaylistCommand", "Start playlist in passive mode", "Start passive"},
            {"StopCommand", "Pause all actions", "Pause; Stop"},
            {"ResumeCommand", "Resume paused actions", "Resume"},
            {"PlayStopParallelCommand", "Play and stop parallel action; index appended", "", CommandParameterTypes.ParallelIndex}
        }},
        {"Item control", New VoiceCommandDescriptionCollection() From {
            {"ExecuteActionCommand", "Select and execute action by number; index appended", "Execute", CommandParameterTypes.ItemIndex},
            {"SelectActionCommand", "Select action by number; index appended", "Select", CommandParameterTypes.ItemIndex},
            {"SetActiveCommand", "Set action active", "Play this"},
            {"StopActionCommand", "Stop action", "Stop this"},
            {"SetNextCommand", "Set action as next", "Set next", CommandFlags.Confirm},
            {"SelectActiveCommand", "Select active action in the playlist", "Select active", CommandFlags.Confirm},
            {"SelectNextCommand", "Select 'next' action in the playlist", "Select next", CommandFlags.Confirm},
            {"SetPlayFromMarkCommand", "Set ""play from here"" mark at the playback position", "Mark here"},
            {"RemovePlayFromMarkCommand", "Remove ""play from here"" mark", "Remove mark"},
            {"RemoveAllPlayFromMarksCommand", "Remove all ""play from here"" marks", "Remove all marks"}
        }},
        {"Item editing", New VoiceCommandDescriptionCollection() From {
            {"RelativeVolumeUpCommand", "Decrease volume of all actions but this", "Emphasize up", CommandFlags.Confirm},
            {"RelativeVolumeDownCommand", "Increase volume of all actions but this", "Emphasize down", CommandFlags.Confirm},
            {"MaxVolumeCommand", "Set volume to the maximum before clipping occurs", "Volume maximum"},
            {"VolumeUpCommand", "Increase volume of this action", "Volume up"},
            {"VolumeDownCommand", "Decrease volume of this action", "Volume down"},
            {"PanningLeftCommand", "Pan the sound a bit to the left", "Panning left"},
            {"PanningRightCommand", "Pan the sound a bit to the right", "Panning right"},
            {"CoordinateXDownCommand", "Move the sound location to the left", "Position left"},
            {"CoordinateXUpCommand", "Move the sound location to the right", "Position right"},
            {"CoordinateYDownCommand", "Move the sound location forward", "Position forward"},
            {"CoordinateYUpCommand", "Move the sound location backwards", "Position back"},
            {"CoordinateZDownCommand", "Move the sound location down", "Position down"},
            {"CoordinateZUpCommand", "Move the sound location up", "Position up"},
            {"UpdateFileCommand", "Update (reload) file information", "Update file", CommandFlags.Confirm}
        }},
        {"Playlist editing", New VoiceCommandDescriptionCollection() From {
            {"ReplaceFileCommand", "Replace file in the action", "Replace file"},
            {"LoadPlaylistCommand", "Load playlist", "Load list"},
            {"SavePlaylistCommand", "Save playlist under a new name", "Save list"},
            {"NewPlaylistCommand", "Create a new playlist", "New list", CommandFlags.Confirm},
            {"ShowRecentPlaylistsCommand", "Show the recent playlists", "Recent playlists; Recent lists"},
            {"LoadRecentPlaylistCommand", "Load a recent playlist by its number while the list is shown; index appended", "", CommandParameterTypes.RecentIndex, CommandFlags.Confirm},
            {"AddFilesCommand", "Add file(s) to playlist", "Add file"},
            {"AddAutoVolumeCommand", "Add a volume effect to playlist", "Add volume effect"},
            {"AddAutoPanningCommand", "Add a panning effect to playlist", "Add panning effect"},
            {"AddCommentCommand", "Add comment to playlist", "Add comment"},
            {"AddPowerPointCommand", "Add slide control to playlist", "Add slide"},
            {"AddTextCommand", "Add text control to playlist", "Add text"},
            {"AddPlaceBeforeCommand", "Add new actions before the selected action", "Place before"},
            {"AddPlaceAfterCommand", "Add new actions after the selected action", "Place after"},
            {"AddPlaceEndCommand", "Add new actions at the end of the playlist", "Place at end"},
            {"DeleteFileCommand", "Delete selected action", "Delete this"},
            {"ListItemUpCommand", "Move action up the playlist", "Move up", CommandFlags.Confirm},
            {"ListItemDownCommand", "Move action down the playlist", "Move down", CommandFlags.Confirm}
        }},
        {"System control", New VoiceCommandDescriptionCollection() From {
            {"WhatCanISayCommand", "List available voice commands", "What can I say", CommandFlags.HideFromList},
            {"ListTriggersCommand", "List active triggers", "List triggers"},
            {"PlaySampleCommand", "Play test sound from the selected channel", "Play sample"},
            {"TestVoiceFeedbackCommand", "Play test sound for voice feedback", "Test voice"},
            {"ShowSettingsCommand", "Show settings dialog", "Show settings", CommandFlags.Confirm},
            {"OpenPptCommand", "Open presentation in PowerPoint", "Open power point", CommandFlags.Confirm},
            {"ShowTextWindowCommand", "Show or hide text", "Show text", CommandFlags.Confirm},
            {"PrintCommand", "Show print dialog", "Show print"},
            {"ShowAboutCommand", "Show about dialog", "Show about"},
            {"CloseWindowCommand", "Accept changes and close a dialog", "Close dialog"},
            {"CancelWindowCommand", "Close the settings dialog", "Cancel dialog"}
        }}
    }
#Enable Warning CC0108 ' You should use nameof instead of the parameter element name string


    ''' <summary>
    ''' The former default phrases of the commands whose default has changed.
    ''' </summary>
    Private ReadOnly sFormerDefaults As New Dictionary(Of String, String()) From {
        {"StopCommand", {"Stop"}}
    }


    ''' <summary>
    ''' The phrase a stored setting keeps: the command's default when the stored phrase is a former default (the user
    ''' never changed it), otherwise the stored phrase.
    ''' </summary>
    ''' <param name="cmdName">System-used command name (e.g. StopCommand)</param>
    Public Function UpgradePhrase(cmdName As String, storedText As String) As String
        Dim former As String() = Nothing
        Dim desc = GetCommandDescription(cmdName)
        If desc Is Nothing OrElse Not sFormerDefaults.TryGetValue(cmdName, former) Then Return storedText

        Return If(former.Contains(If(storedText, String.Empty).Trim()), desc.DefaultText, storedText)
    End Function


    ''' <summary>
    ''' Get command description.
    ''' </summary>
    ''' <param name="cmdName">System-used command name (e.g. StopCommand)</param>
    Public Function GetCommandDescription(cmdName As String) As VoiceCommandDescription
        Return AppCommandList.GetDescription(cmdName)
    End Function

End Module
