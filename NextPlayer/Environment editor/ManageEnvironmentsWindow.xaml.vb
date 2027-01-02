Imports System.ComponentModel
Imports Common
Imports LicenseLibrary


Public Class ManageEnvironmentsWindow

#Region " Fields "

    Private mInitialColumns As Integer

#End Region


#Region " DeleteEnvironment command "

    Public Property DeleteEnvironmentCommand As New DelegateCommand(
        AddressOf DeleteEnvironmentCommandExecuted, AddressOf DeleteEnvironmentCommandCanExecute)


    ''' <summary>
    ''' Allow deletion, unless the deleted environment is the last one for this machine.
    ''' </summary>
    Private Function DeleteEnvironmentCommandCanExecute(param As Object) As Boolean
        Dim item = CType(param, NamedEnvironmentInfo)

        Dim isLastLocal =
            item.HasLocal AndAlso
            EnvironmentList.Where(Function(d) d.HasLocal).Count() = 1

        Return Not isLastLocal
    End Function


    ''' <summary>
    ''' Delete the given environment, both playlist and local.
    ''' </summary>
    Private Sub DeleteEnvironmentCommandExecuted(param As Object)
        Dim item = CType(param, NamedEnvironmentInfo)

        If ConfigurationManager.DeleteAll(item.Name) Then
            EnvironmentList.Remove(item)
        End If
    End Sub

#End Region


#Region " MoveEnvironmentUp command "

    Public Property MoveEnvironmentUpCommand As New DelegateCommand(
        Sub(param) MoveEnvironment(param, -1), Function(param) CanMoveEnvironment(param, -1))

#End Region


#Region " MoveEnvironmentDown command "

    Public Property MoveEnvironmentDownCommand As New DelegateCommand(
        Sub(param) MoveEnvironment(param, 1), Function(param) CanMoveEnvironment(param, 1))

#End Region


#Region " EnvironmentList dependency propery "

    Private Shared ReadOnly EnvironmentListPropertyKey As DependencyPropertyKey = DependencyProperty.RegisterReadOnly(
        NameOf(EnvironmentList), GetType(NamedEnvironmentCollection), GetType(ManageEnvironmentsWindow),
        New FrameworkPropertyMetadata(New NamedEnvironmentCollection()))


    Public Shared ReadOnly EnvironmentListProperty As DependencyProperty = EnvironmentListPropertyKey.DependencyProperty


    Public ReadOnly Property EnvironmentList As NamedEnvironmentCollection
        Get
            Return CType(GetValue(EnvironmentListProperty), NamedEnvironmentCollection)
        End Get
    End Property

#End Region


#Region " GeneratedHeaderTemplate dependency propery "

    Public Shared ReadOnly GeneratedHeaderTemplateProperty As DependencyProperty = DependencyProperty.RegisterAttached(
        NameOf(GeneratedHeaderTemplate), GetType(DataTemplate), GetType(ManageEnvironmentsWindow))


    <Description("To allow setting the DataGridColumnHeader's content template on Window declaration in XAML")>
    Public Property GeneratedHeaderTemplate As DataTemplate
        Get
            Return CType(GetValue(GeneratedHeaderTemplateProperty), DataTemplate)
        End Get
        Set(value As DataTemplate)
            SetValue(GeneratedHeaderTemplateProperty, value)
        End Set
    End Property


    Public Shared Sub SetGeneratedHeaderTemplate(elem As UIElement, templ As DataTemplate)
        elem.SetValue(GeneratedHeaderTemplateProperty, templ)
    End Sub


    Public Shared Function GetGeneratedHeaderTemplate(elem As UIElement) As DataTemplate
        Return CType(elem.GetValue(GeneratedHeaderTemplateProperty), DataTemplate)
    End Function

#End Region


#Region " GeneratedCellTemplate dependency propery "

    Public Shared ReadOnly GeneratedCellTemplateProperty As DependencyProperty = DependencyProperty.RegisterAttached(
        NameOf(GeneratedCellTemplate), GetType(DataTemplate), GetType(ManageEnvironmentsWindow))


    <Description("To allow setting the template on Window declaration in XAML")>
    Public Property GeneratedCellTemplate As DataTemplate
        Get
            Return CType(GetValue(GeneratedCellTemplateProperty), DataTemplate)
        End Get
        Set(value As DataTemplate)
            SetValue(GeneratedCellTemplateProperty, value)
        End Set
    End Property


    Public Shared Sub SetGeneratedCellTemplate(elem As UIElement, templ As DataTemplate)
        elem.SetValue(GeneratedCellTemplateProperty, templ)
    End Sub


    Public Shared Function GetGeneratedCellTemplate(elem As UIElement) As DataTemplate
        Return CType(elem.GetValue(GeneratedCellTemplateProperty), DataTemplate)
    End Function

#End Region


#Region " Init and clean-up "

    Private Sub LoadedHandler() Handles Me.Loaded
        mInitialColumns = EnvTable.Columns.Count

        LoadColumns()
        SelectRow(AppConfiguration.Instance.EnvironmentName, -1)
        AddHandler ConfigurationManager.ConfigurationChanged, AddressOf ReloadColumns
    End Sub


    ''' <summary>
    ''' The event is Shared: a closed window must not be reloaded.
    ''' </summary>
    Private Sub ClosedHandler() Handles Me.Closed
        RemoveHandler ConfigurationManager.ConfigurationChanged, AddressOf ReloadColumns
    End Sub

#End Region


#Region " Event listeners "

    ''' <summary>
    ''' Select the row whose cell gets the keyboard focus: a click into a name box or a check box does not select it.
    ''' </summary>
    Private Sub EnvTableGotKeyboardFocusHandler(sender As Object, e As KeyboardFocusChangedEventArgs) Handles EnvTable.GotKeyboardFocus
        Dim focused = TryCast(e.NewFocus, DependencyObject)
        If focused Is Nothing Then Return

        Dim row = TryCast(ItemsControl.ContainerFromElement(EnvTable, focused), DataGridRow)
        If row Is Nothing OrElse row.IsSelected Then Return

        row.IsSelected = True
    End Sub


    ''' <summary>
    ''' The move buttons follow the selection: a button does not ask its command again when only its parameter changes.
    ''' </summary>
    Private Sub EnvTableSelectionChangedHandler() Handles EnvTable.SelectionChanged
        MoveEnvironmentUpCommand.RaiseCanExecuteChanged()
        MoveEnvironmentDownCommand.RaiseCanExecuteChanged()
    End Sub

#End Region


#Region " Utility "

    Private Sub ReloadColumns()
        LoadColumns()
    End Sub


    Private Sub LoadColumns()
        ' The rows are built anew: keep the selection on the same environment, else on the same place
        Dim selName = TryCast(EnvTable.SelectedItem, NamedEnvironmentInfo)?.Name
        Dim selIdx = EnvTable.SelectedIndex

        Dim machList = ReloadEnvironment()

        ' Create the missing columns, remove the extra ones
        Dim lastColIdx = EnvTable.Columns.Count - mInitialColumns

        For midx = 0 To machList.Count - 1
            Dim col As DataGridTemplateBoundColumn

            If midx >= lastColIdx Then
                col = New DataGridTemplateBoundColumn With {
                    .HeaderTemplate = GeneratedHeaderTemplate,
                    .CellTemplate = GeneratedCellTemplate,
                    .IsReadOnly = True,
                    .Binding = New Binding(String.Format("Playlist[{0}]", midx))
                }
                EnvTable.Columns.Add(col)
                lastColIdx += 1
            Else
                col = CType(EnvTable.Columns(midx + mInitialColumns), DataGridTemplateBoundColumn)
            End If

            col.Header = machList(midx).Name
        Next

        ' The columns of computers no longer in the playlist
        While EnvTable.Columns.Count > machList.Count + mInitialColumns
            EnvTable.Columns.RemoveAt(EnvTable.Columns.Count - 1)
        End While

        SelectRow(selName, selIdx)
    End Sub


    Private Function ReloadEnvironment() As List(Of MachineDescription)
        Dim envList = EnvironmentList

        Dim playList = AppConfiguration.Instance.CurrentActionCollectionTyped.EnvironmentList
        Dim thisId = MachineFingerPrint.MachineInstance

        ' Collect machine names and info
        Dim machList As New List(Of MachineDescription)()
        For Each mn In playList
            Dim mnId = MachineFingerPrint.Create(If(mn.MachineId, String.Empty))

            If Not machList.Any(Function(m) m.FingerPrint.IsMatching(mnId)) Then
                machList.Add(New MachineDescription With {
                            .Name = mn.MachineName,
                            .Id = mn.MachineId,
                            .FingerPrint = mnId,
                            .IsThisMachine = thisId.IsMatching(mnId)
                        })
            End If
        Next

        ' This computer first, then by name; computers of one name by their id, so that a move keeps the columns in place
        machList = machList.
            OrderBy(Function(m) Not m.IsThisMachine).
            ThenBy(Function(m) m.Name, StringComparer.CurrentCulture).
            ThenBy(Function(m) m.Id, StringComparer.Ordinal).
            ToList()

        ' Collect environment names and info: the playlist's order, then the names only this computer has
        Dim localNames = (From e In AppConfiguration.Instance.EnvironmentSettingsList Select e.Name Distinct).ToList()
        Dim rowNames = EnvironmentOrderRules.GetRowNames(playList.GetNames(), localNames)

        ' Now build a matrix of all environments, mark existing ones
        envList.Clear()
        For Each envName In rowNames
            Dim env As New NamedEnvironmentInfo(envName, localNames.Contains(envName))

            For Each machInfo In machList
                Dim plEnv As New PlaylistEnvironmentDescription(
                    envName, machInfo.Name, machInfo.Id,
                    ConfigurationManager.GetPlaylistEnv(envName, machInfo.Id, machInfo.Name) IsNot Nothing)

                env.Playlist.Add(plEnv)
            Next

            envList.Add(env)
        Next

        Return machList
    End Function


    ''' <summary>
    ''' Select the row of the named environment; without one the row at <paramref name="index"/> (the last when the list
    ''' got shorter), none for -1.
    ''' </summary>
    Private Sub SelectRow(envName As String, index As Integer)
        Dim row = EnvironmentList.FirstOrDefault(Function(e) e.Name = envName)

        If row Is Nothing AndAlso index >= 0 AndAlso EnvironmentList.Count > 0 Then
            row = EnvironmentList(Math.Min(index, EnvironmentList.Count - 1))
        End If

        EnvTable.SelectedItem = row

        If row IsNot Nothing Then
            EnvTable.ScrollIntoView(row)
        End If
    End Sub


    ''' <summary>
    ''' The open playlist's environment names in its order.
    ''' </summary>
    Private Shared Function GetPlaylistNames() As List(Of String)
        Return AppConfiguration.Instance.CurrentActionCollectionTyped.EnvironmentList.GetNames()
    End Function


    ''' <remarks>Without a parameter (the buttons) the selected row: a parameter bound to the selection would still hold
    ''' the previous row while the selection changes.</remarks>
    Private Function CanMoveEnvironment(param As Object, offset As Integer) As Boolean
        Dim item = TryCast(If(param, EnvTable.SelectedItem), NamedEnvironmentInfo)
        If item Is Nothing Then Return False

        Return EnvironmentOrderRules.CanMove(GetPlaylistNames(), item.Name, offset)
    End Function


    ''' <remarks>The move reloads the rows (<see cref="ConfigurationManager.ConfigurationChanged"/>), which keeps the
    ''' moved one selected.</remarks>
    Private Sub MoveEnvironment(param As Object, offset As Integer)
        Dim item = TryCast(If(param, EnvTable.SelectedItem), NamedEnvironmentInfo)
        If item Is Nothing Then Return

        ConfigurationManager.MoveEnvironment(item.Name, offset)
    End Sub

#End Region

End Class
