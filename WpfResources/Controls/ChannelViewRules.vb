''' <summary>
''' What the switches "Show links" and "Show devices" of a channel table do, also when the table has no room for both.
''' </summary>
''' <remarks>
''' The links come first: when the room runs out while both are shown, the devices go. A click on the switch that is off
''' shows its part and hides the other one when both do not fit. The window is never resized.
''' </remarks>
Public NotInheritable Class ChannelViewRules

#Region " Constants "

    ''' <summary>
    ''' Tag of the columns that "Show links" shows and hides (<see cref="ColumnDefinition"/>.Tag).
    ''' </summary>
    Public Const LinksTag As String = "Links"


    ''' <summary>
    ''' Tag of the columns that "Show devices" shows and hides.
    ''' </summary>
    Public Const DevicesTag As String = "Devices"


    ''' <summary>
    ''' A table this much wider than its room still fits: the layout rounds.
    ''' </summary>
    Private Const FitTolerance As Double = 0.5

#End Region


#Region " Init and clean-up "

    Private Sub New()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' The tags of the columns to hide (<see cref="CustomizableGrid.HiddenColumnTags"/>); Nothing when both parts are
    ''' shown.
    ''' </summary>
    Public Shared Function GetHiddenTags(showLinks As Boolean, showDevices As Boolean) As String
        Dim tags As New List(Of String)()

        If Not showLinks Then
            tags.Add(LinksTag)
        End If

        If Not showDevices Then
            tags.Add(DevicesTag)
        End If

        Return If(tags.Count = 0, Nothing, String.Join(",", tags))
    End Function


    ''' <summary>
    ''' Whether a table of <paramref name="requiredWidth"/> fits a room of <paramref name="availableWidth"/>.
    ''' </summary>
    Public Shared Function Fits(requiredWidth As Double, availableWidth As Double) As Boolean
        Return requiredWidth <= availableWidth + FitTolerance
    End Function


    ''' <summary>
    ''' The parts shown after a click on the switch of <paramref name="part"/>: its part changes; when both are then shown
    ''' and do not fit, the other one goes.
    ''' </summary>
    Public Shared Function Toggle(part As ChannelViewParts, showLinks As Boolean, showDevices As Boolean,
                                  fitsBoth As Boolean) As (ShowLinks As Boolean, ShowDevices As Boolean)
        Dim links = If(part = ChannelViewParts.Links, Not showLinks, showLinks)
        Dim devices = If(part = ChannelViewParts.Devices, Not showDevices, showDevices)

        Return Resolve(links, devices, fitsBoth, part)
    End Function


    ''' <summary>
    ''' The parts shown after the room has changed (the window's width, the number of logical channels): with both shown
    ''' and no room for both, the one not switched on last goes; the devices when the user switched on neither.
    ''' </summary>
    ''' <param name="lastSwitchedOn">The part the user has just switched on; None after any other change</param>
    Public Shared Function Resolve(showLinks As Boolean, showDevices As Boolean, fitsBoth As Boolean,
                                   lastSwitchedOn As ChannelViewParts) As (ShowLinks As Boolean, ShowDevices As Boolean)
        If Not showLinks OrElse Not showDevices OrElse fitsBoth Then Return (showLinks, showDevices)
        If lastSwitchedOn = ChannelViewParts.Devices Then Return (False, True)

        Return (True, False)
    End Function


    ''' <summary>
    ''' The tool tip of the switch of <paramref name="part"/>: what a click does.
    ''' </summary>
    Public Shared Function GetSwitchToolTip(part As ChannelViewParts, showLinks As Boolean, showDevices As Boolean,
                                            fitsBoth As Boolean) As String
        Dim isLinks = part = ChannelViewParts.Links
        Dim isShown = If(isLinks, showLinks, showDevices)
        Dim isOtherShown = If(isLinks, showDevices, showLinks)
        If isShown OrElse Not isOtherShown OrElse fitsBoth Then Return If(isLinks, "Show links", "Show devices")

        Return If(isLinks,
            "Show links instead of devices (widen the window for both)",
            "Show devices instead of links (widen the window for both)")
    End Function

#End Region

End Class
