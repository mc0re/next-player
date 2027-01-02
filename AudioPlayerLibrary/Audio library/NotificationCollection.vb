Imports Common
Imports Serilog


''' <summary>
''' A list of notifications.
''' </summary>
Public Class NotificationCollection

#Region " Fields "

    Private ReadOnly mTimeService As ITimeService

    ''' <summary>
    ''' A list of set triggers - when and what to trigger.
    ''' </summary>
    Private ReadOnly mNotificationList As New List(Of NotificationInfo)

    Private ReadOnly mPlaybackStatus As PlaybackStatus

    ''' <summary>
    ''' Gives the anchor shared by all dependants of a reference action, or Nothing when that action cannot be an
    ''' anchor. When the field is Nothing, each trigger gets a new anchor of its own.
    ''' </summary>
    Private ReadOnly mAnchorResolver As Func(Of IPlayerAction, TriggerReference)

    ''' <summary>
    ''' Actions started before their pending trigger fired, with the anchor of that trigger: not set again from it.
    ''' </summary>
    Private ReadOnly mStartedAhead As New Dictionary(Of IPlayerAction, TriggerReference)()

    ''' <summary>
    ''' Gives the values of an action: its trigger settings and its reference.
    ''' </summary>
    Private ReadOnly mValuesOf As Func(Of IPlayerAction, ActionValues)

    ''' <summary>
    ''' Whether an action plays or is paused, so it gets no trigger.
    ''' </summary>
    Private ReadOnly mIsRunning As Func(Of IPlayerAction, Boolean)

#End Region


#Region " UiLogger property "

    Private mUiLogger As IMessageLog


    Public ReadOnly Property UiLogger As IMessageLog
        Get
            If mUiLogger Is Nothing Then
                mUiLogger = InterfaceMapper.GetImplementation(Of IMessageLog)(True)
            End If

            Return mUiLogger
        End Get
    End Property

#End Region


#Region " Logger lazy property "

    Private mLogger As ILogger


    Private ReadOnly Property Logger As ILogger
        Get
            If mLogger Is Nothing Then
                mLogger = InterfaceMapper.GetImplementation(Of ILogger)(True)
            End If

            Return mLogger
        End Get
    End Property

#End Region


#Region " Init and clean-up "

    ''' <summary>
    ''' A collection that reads the values of the actions from the actions themselves, on the calling thread.
    ''' </summary>
    Public Sub New(status As PlaybackStatus)
        Me.New(status, Nothing, AddressOf ActionValues.Take, Function(a) a.IsPlaying)
    End Sub


    ''' <summary>
    ''' Create the collection with a resolver of the anchors of the reference actions.
    ''' </summary>
    ''' <param name="anchorResolver">
    ''' Gives the anchor of a reference action, shared by all its dependants; Nothing if it cannot trigger
    ''' </param>
    ''' <param name="valuesOf">Gives the values of an action</param>
    ''' <param name="isRunning">Whether an action plays or is paused, as the caller knows it</param>
    Friend Sub New(
        status As PlaybackStatus,
        anchorResolver As Func(Of IPlayerAction, TriggerReference),
        valuesOf As Func(Of IPlayerAction, ActionValues),
        isRunning As Func(Of IPlayerAction, Boolean))

        mPlaybackStatus = status
        mAnchorResolver = anchorResolver
        mValuesOf = valuesOf
        mIsRunning = isRunning
        mTimeService = InterfaceMapper.GetImplementation(Of ITimeService)()
    End Sub

#End Region


#Region " API "

    ''' <summary>
    ''' Remove all triggers.
    ''' </summary>
    Public Sub Clear()
        mNotificationList.Clear()
        mStartedAhead.Clear()
        ReportTriggers()
    End Sub


    ''' <summary>
    ''' The action starts: remove its own trigger. If that trigger was still pending, remember its anchor, so that
    ''' neither a reconcile nor another start sets it again while the anchor stays the same.
    ''' </summary>
    Public Sub ActionStarted(act As IPlayerAction)
        Dim pending = mNotificationList.FirstOrDefault(Function(ni) ni.Action Is act AndAlso Not ni.IsTriggered)

        If pending Is Nothing Then
            mStartedAhead.Remove(act)
        Else
            mStartedAhead(act) = pending.Trigger
        End If

        ClearNotification(act)
    End Sub


    ''' <summary>
    ''' Remove the triggers of the given action.
    ''' </summary>
    Public Sub ClearNotification(toRemove As IPlayerAction)
        Dim delList = (
            From notif In mNotificationList Where notif.Action.Equals(toRemove)
            ).ToList()

        For Each delNotif In delList
            mNotificationList.Remove(delNotif)
            Logger.Information($"Notification for {GetName(delNotif.Action)} removed from the list upon request.")
        Next

        ReportTriggers()
    End Sub


    ''' <summary>
    ''' Remove all triggers relying on the given action.
    ''' </summary>
    Public Sub ClearDependentNotification(toRemove As IPlayerAction)
        Dim delList = (
            From notif In mNotificationList Where notif.Trigger.Action Is toRemove
            ).ToList()

        For Each delNotif In delList
            mNotificationList.Remove(delNotif)
            Logger.Information($"Notification for '{GetName(delNotif.Action)}' removed as dependant on '{GetName(toRemove)}'.")
        Next

        ReportTriggers()
    End Sub


    ''' <summary>
    ''' Remove all passed triggers.
    ''' </summary>
    Public Sub RemoveTriggeredNotifications()
        Dim delList = (
            From notif In mNotificationList Where notif.IsTriggered
            ).ToList()

        For Each delNotif In delList
            mNotificationList.Remove(delNotif)
            Logger.Information($"Notification for {GetName(delNotif.Action)} removed from the list because it's triggered.")
        Next

        ReportTriggers()
    End Sub


    ''' <summary>
    ''' Check notification list against the current time.
    ''' </summary>
    ''' <remarks>
    ''' Marks future notifications as "not triggered".
    ''' Does not change the notification list.
    ''' </remarks>
    ''' <returns>A list of actions to start at the current moment</returns>
    Public Function CheckNotifications(
        prevWallTick As Double, curWallTick As Double, prevPlayTick As Double, curPlayTick As Double
    ) As ICollection(Of IPlayerAction)

        Dim res = New List(Of IPlayerAction)

        For Each notifInfo In mNotificationList.ToList()
            If Not notifInfo.IsTriggered AndAlso
               notifInfo.IsActual(prevWallTick, prevPlayTick) AndAlso
               Not notifInfo.IsActual(curWallTick, curPlayTick, True) Then

                ' Actual but not yet executed
                If notifInfo.Trigger.IsAbsolute Then
                    Logger.Information($"Trigger '{GetName(notifInfo.Action)}' activated because wall time is between {prevWallTick} and {curWallTick}, must be {notifInfo.Position}.")
                Else
                    Logger.Information($"Trigger '{GetName(notifInfo.Action)}' activated because '{If(GetName(notifInfo.Trigger.Action), "playlist clock")}' position is between {prevPlayTick} and {curPlayTick}, must be {notifInfo.Position}.")
                End If
                notifInfo.IsTriggered = True
                ReportTriggers()
                res.Add(notifInfo.Action)
            End If
        Next

        Return res
    End Function


    ''' <summary>
    ''' Set triggers for automatic playback of the given actions.
    ''' </summary>
    ''' <param name="stopping">
    ''' The actions the current command stops: they still play, but can be triggered again
    ''' </param>
    Public Sub SetNotificationTriggers(
        lastWallTick As Double,
        lastPlayTick As Double,
        actions As IEnumerable(Of IPlayerAction),
        Optional stopping As ICollection(Of IPlayerAction) = Nothing)

        For Each act In actions
            SetNotification(lastWallTick, lastPlayTick, act, stopping IsNot Nothing AndAlso stopping.Contains(act))
        Next
    End Sub


    ''' <summary>
    ''' Replace all triggers by those the given actions have now.
    ''' </summary>
    ''' <param name="keepPassed">
    ''' Whether a pending trigger on the playlist time that is no longer in the future stays pending (after a seek)
    ''' </param>
    ''' <remarks>
    ''' Only triggers strictly after the last tick are set, so one that has just fired is not set again.
    ''' A pending trigger that is no longer in the future is dropped with a message, unless kept.
    ''' </remarks>
    Friend Sub ReplaceTriggers(
        lastWallTick As Double,
        lastPlayTick As Double,
        actions As IEnumerable(Of IPlayerAction),
        Optional keepPassed As Boolean = False)

        Dim wasPending = (From ni In mNotificationList Where Not ni.IsTriggered Select ni.Action).ToList()
        mNotificationList.Clear()

        For Each act In actions
            Dim notif = GetTriggerInfo(act, False)
            If notif Is Nothing Then Continue For

            Dim isKept = keepPassed AndAlso Not notif.IsAbsolute AndAlso wasPending.Contains(act)

            If isKept OrElse notif.IsActual(lastWallTick, lastPlayTick, True) Then
                mNotificationList.Add(notif)
            ElseIf wasPending.Contains(act) Then
                Logger.Information($"Trigger for '{GetName(act)}' dropped, its time {notif.Position} has passed.")
                UiLogger?.LogTriggerMessage("Trigger for '{0}' dropped, its time has passed", mValuesOf(act).Text)
            End If
        Next

        ReportTriggers()
    End Sub


    ''' <summary>
    ''' Whether the given action has a trigger that has not fired yet.
    ''' </summary>
    Friend Function IsPending(act As IPlayerAction) As Boolean
        Return mNotificationList.Any(Function(ni) ni.Action Is act AndAlso Not ni.IsTriggered)
    End Function


    ''' <summary>
    ''' The pending triggers on the playlist time before the given time, the earliest first.
    ''' </summary>
    ''' <param name="before">Playlist time [ms]</param>
    Friend Function GetPassedTriggers(before As Double) As List(Of NotificationInfo)
        Return (From ni In mNotificationList
                Where Not ni.IsTriggered AndAlso Not ni.IsAbsolute AndAlso ni.Position < before
                Order By ni.Position).ToList()
    End Function

#End Region


#Region " Utility "

    ''' <summary>
    ''' Set a notification to be fired for the given action to be triggered.
    ''' Do not do that for a manually started actions, and for already playing actions.
    ''' </summary>
    ''' <param name="isStopping">Whether the action plays only until the current command has stopped it</param>
    Friend Sub SetNotification(
        lastWallTick As Double, lastPlayTick As Double, act As IPlayerAction, Optional isStopping As Boolean = False)

        Dim notif = If(mIsRunning(act) AndAlso Not isStopping, Nothing, GetTriggerInfo(act))

        ' Only add future triggers
        If notif IsNot Nothing AndAlso notif.IsActual(lastWallTick, lastPlayTick) Then
            ' Clean-up the list
            RemoveTriggeredNotifications()
            ClearNotification(act)

            mNotificationList.Add(notif)
        End If

        ReportTriggers()
    End Sub


    ''' <summary>
    ''' Establish a trigger reference for the given reference action.
    ''' </summary>
    ''' <param name="refType">Anchor type</param>
    ''' <param name="refAction">
    ''' Action used as an anchor point. There is a number of checks (e.g. for WallClock)
    ''' before this method is called, so we assume it is called with the correct action.
    ''' </param>
    Private Function GetReferencePoint(refType As DelayReferences, refAction As IPlayerAction) As TriggerReference
        Dim refPoint As TriggerReference

        Select Case refType
            Case DelayReferences.MainClock
                refPoint = mPlaybackStatus.ActiveTimeAnchor

            Case DelayReferences.WallClock
                refPoint = mPlaybackStatus.WallTimeAnchor

            Case Else
                If refAction Is Nothing Then
                    refPoint = Nothing
                ElseIf mAnchorResolver IsNot Nothing Then
                    refPoint = mAnchorResolver(refAction)
                Else
                    refPoint = New TriggerReference(refAction)
                End If
        End Select

        Return refPoint
    End Function


    ''' <summary>
    ''' Calculate if and when the given action must be triggered.
    ''' </summary>
    ''' <param name="triggeredAction">Action to check</param>
    ''' <param name="reportProblems">Whether to tell the operator about a trigger that cannot be set</param>
    ''' <returns>If the trigger point is found, its info. Nothing if the action shall not be triggered.</returns>
    ''' <remarks>
    ''' Also used to find the triggers a start from the mark skipped, whose time has passed. Whether the action
    ''' plays is up to the caller: an action the current command stops can be triggered again.
    ''' </remarks>
    Friend Function GetTriggerInfo(
        triggeredAction As IPlayerAction, Optional reportProblems As Boolean = True
    ) As NotificationInfo

        Dim values = mValuesOf(triggeredAction)

        ' No trigger for a manual or disabled actions
        If values.DelayType = DelayTypes.Manual Then Return Nothing
        If Not values.IsEnabled OrElse Not values.CanExecute Then Return Nothing

        Dim refPoint = GetReferencePoint(values.DelayReference, values.ReferenceAction)

        ' The reference point must be valid
        If refPoint Is Nothing Then Return Nothing

        ' The referenced action must be started
        If Not refPoint.IsStarted Then Return Nothing

        ' Started by hand before this anchor's trigger fired
        Dim aheadOf As TriggerReference = Nothing
        If mStartedAhead.TryGetValue(triggeredAction, aheadOf) AndAlso aheadOf Is refPoint Then Return Nothing

        ' Check request validity
        If Not refPoint.HasDuration AndAlso values.DelayType = DelayTypes.TimedBeforeEnd Then
            If reportProblems Then
                UiLogger?.LogTriggerMessage("Trying to set before-end-trigger with no end time for '{0}'",
                                          values.Text)
            End If

            Return Nothing
        End If

        If Not refPoint.HasDuration AndAlso values.DelayType = DelayTypes.TimedAfterEnd Then
            If reportProblems Then
                UiLogger?.LogTriggerMessage("Trying to set after-end-trigger with no end time for '{0}'",
                                          values.Text)
            End If

            Return Nothing
        End If

        ' Calculate start time
        Return New NotificationInfo(refPoint,
                                    GetStartTime(values, refPoint),
                                    refPoint.IsAbsolute, triggeredAction)
    End Function


    Private Function GetStartTime(
        values As ActionValues, refPoint As TriggerReference
    ) As Double
        Dim delay = values.DelayBefore.TotalMilliseconds()

        ' A time of day: the next time the wall clock shows it, once per run
        If refPoint Is mPlaybackStatus.WallTimeAnchor Then Return mPlaybackStatus.GetTimeOfDay(values.Action)

        Select Case values.DelayType
            Case DelayTypes.TimedFromStart
                Return refPoint.StartTime + delay

            Case DelayTypes.TimedBeforeEnd
                Return refPoint.EndTime - delay

            Case DelayTypes.TimedAfterEnd
                Return refPoint.EndTime + delay

            Case Else
                Throw New ArgumentException(String.Format("Unknown delay type {0}", values.DelayType))
        End Select
    End Function


    ''' <summary>
    ''' Report trigger status to the logger.
    ''' </summary>
    ''' <remarks>
    ''' List all not yet started triggers.
    ''' </remarks>
    Private Sub ReportTriggers()
        Dim seq =
            From ni In mNotificationList
            Where Not ni.IsTriggered
            Let tm = mTimeService.ToDateTime(ni.Position)
            Order By tm
            Select New TriggerSummary With {
                .NextAction = GetName(ni.Action),
                .NextTime = tm,
                .IsAbsolute = ni.IsAbsolute
            }

        UiLogger?.LogTriggerInfo(seq.ToList())
    End Sub


    ''' <summary>
    ''' The name of an action, Nothing for none.
    ''' </summary>
    Private Function GetName(act As IPlayerAction) As String
        If act Is Nothing Then Return Nothing

        Return mValuesOf(act).Name
    End Function

#End Region

End Class
