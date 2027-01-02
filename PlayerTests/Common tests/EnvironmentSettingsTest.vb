Imports System.ComponentModel
Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Controls.Primitives
Imports System.Windows.Data
Imports System.Windows.Threading
Imports NextPlayer
Imports WpfResources


<TestClass>
<TestCategory("Audio configuration")>
Public Class EnvironmentSettingsTest

    <TestMethod>
    Public Sub AppEnvironment_AddMissing_ExistingKeptNewAdded()
        Dim defaultEnv As New AppEnvironmentConfiguration With {
            .Name = "Default", .IsEditEnabled = True, .MainWindowSplit = New GridLength(300)}
        Dim showEnv As New AppEnvironmentConfiguration With {
            .Name = "Show", .IsEditEnabled = False, .IsPositionChangeEnabled = True, .MainWindowSplit = New GridLength(500)}
        Dim list As New List(Of AppEnvironmentConfiguration) From {defaultEnv, showEnv}

        AppEnvironmentConfiguration.AddMissing(list, {"Default", "Show", "Tour", "Tour"}, list(0))

        Assert.AreEqual(3, list.Count)
        Assert.AreSame(defaultEnv, list(0))
        Assert.AreSame(showEnv, list(1))
        Assert.IsFalse(showEnv.IsEditEnabled)
        Assert.IsTrue(showEnv.IsPositionChangeEnabled)
        Assert.AreEqual(New GridLength(500), showEnv.MainWindowSplit)
        Assert.AreEqual("Tour", list(2).Name)
        Assert.IsTrue(list(2).IsEditEnabled)
        Assert.AreEqual(New GridLength(300), list(2).MainWindowSplit)
        Assert.AreNotSame(defaultEnv.PlayerWindowPosition, list(2).PlayerWindowPosition)
    End Sub


    <TestMethod>
    Public Sub AppEnvironment_SelectOffered_PlaylistNamesInItsOrder()
        Dim defaultEnv As New AppEnvironmentConfiguration With {.Name = "Default"}
        Dim showEnv As New AppEnvironmentConfiguration With {.Name = "Show"}
        Dim tourEnv As New AppEnvironmentConfiguration With {.Name = "Tour"}
        Dim headsetEnv As New AppEnvironmentConfiguration With {.Name = "Headset"}
        Dim list As New List(Of AppEnvironmentConfiguration) From {defaultEnv, showEnv, tourEnv, headsetEnv}

        Dim offered = AppEnvironmentConfiguration.SelectOffered(list, {"Tour", "Default", "Tour"}, defaultEnv)

        Assert.AreEqual(2, offered.Count)
        Assert.AreSame(tourEnv, offered(0))
        Assert.AreSame(defaultEnv, offered(1))
    End Sub


    <TestMethod>
    Public Sub AppEnvironment_SelectOffered_CurrentNotInPlaylist_AddedLast()
        Dim defaultEnv As New AppEnvironmentConfiguration With {.Name = "Default"}
        Dim showEnv As New AppEnvironmentConfiguration With {.Name = "Show"}
        Dim list As New List(Of AppEnvironmentConfiguration) From {defaultEnv, showEnv}

        Dim offered = AppEnvironmentConfiguration.SelectOffered(list, {"Show"}, defaultEnv)

        Assert.AreEqual(2, offered.Count)
        Assert.AreSame(showEnv, offered(0))
        Assert.AreSame(defaultEnv, offered(1))
    End Sub


    <TestMethod>
    Public Sub AppEnvironment_SelectOffered_NameWithoutLocal_LeftOut()
        Dim defaultEnv As New AppEnvironmentConfiguration With {.Name = "Default"}
        Dim list As New List(Of AppEnvironmentConfiguration) From {defaultEnv}

        Dim offered = AppEnvironmentConfiguration.SelectOffered(list, {"Hall", "Default"}, defaultEnv)

        Assert.AreEqual(1, offered.Count)
        Assert.AreSame(defaultEnv, offered(0))
    End Sub


    <TestMethod>
    Public Sub AppEnvironment_SelectOffered_DuplicateLocalName_CurrentTaken()
        Dim firstEnv As New AppEnvironmentConfiguration With {.Name = "Show"}
        Dim secondEnv As New AppEnvironmentConfiguration With {.Name = "Show"}
        Dim list As New List(Of AppEnvironmentConfiguration) From {firstEnv, secondEnv}

        Dim offered = AppEnvironmentConfiguration.SelectOffered(list, {"Show"}, secondEnv)

        Assert.AreEqual(1, offered.Count)
        Assert.AreSame(secondEnv, offered(0))
    End Sub


    <TestMethod>
    Public Sub AppEnvironment_Clone_OwnWindowPosition()
        Dim env As New AppEnvironmentConfiguration With {.Name = "Show"}
        env.PlayerWindowPosition.Left = 100

        Dim copy = CType(env.Clone(), AppEnvironmentConfiguration)

        Assert.AreEqual("Show", copy.Name)
        Assert.AreEqual(100.0, copy.PlayerWindowPosition.Left)
        Assert.AreNotSame(env.PlayerWindowPosition, copy.PlayerWindowPosition)

        copy.PlayerWindowPosition.Left = 200

        Assert.AreEqual(100.0, env.PlayerWindowPosition.Left)
    End Sub


    <TestMethod>
    <DataRow("", "Default Copy")>
    <DataRow("Default Copy", "Default Copy 2")>
    <DataRow("Default Copy|Default Copy 2|Show", "Default Copy 3")>
    Public Sub ConfigurationManager_CopyName_FirstFreeName(taken As String, expected As String)
        Dim names = taken.Split("|"c)

        Dim actual = NextPlayer.ConfigurationManager.GetCopyName("Default", Function(n) names.Contains(n))

        Assert.AreEqual(expected, actual)
    End Sub


    <TestMethod>
    Public Sub EnvironmentSelector_ListEmptied_NameKept()
        RunOnSta(
            Sub()
                Dim list = CreateList()
                Dim source As New TestEnvironmentSource With {.EnvironmentName = "Show"}
                Dim combo = CreateCombo(list, source)
                Pump()

                Assert.AreEqual("Show", combo.SelectedValue)

                list.Clear()
                Pump()

                Assert.AreEqual("Show", source.EnvironmentName)
            End Sub)
    End Sub


    <TestMethod>
    Public Sub EnvironmentSelector_EnvironmentChosen_NameWritten()
        RunOnSta(
            Sub()
                Dim list = CreateList()
                Dim source As New TestEnvironmentSource With {.EnvironmentName = "Show"}
                Dim combo = CreateCombo(list, source)
                Pump()

                combo.SelectedIndex = 0
                Pump()

                Assert.AreEqual("Default", source.EnvironmentName)
            End Sub)
    End Sub


    Private Shared Function CreateList() As BindingList(Of AppEnvironmentConfiguration)
        Return New BindingList(Of AppEnvironmentConfiguration) From {
            New AppEnvironmentConfiguration With {.Name = "Default"},
            New AppEnvironmentConfiguration With {.Name = "Show"}}
    End Function


    Private Shared Function CreateCombo(list As BindingList(Of AppEnvironmentConfiguration),
                                        source As TestEnvironmentSource) As ComboBox
        Dim selector As New EnvironmentSelector()
        Dim combo As New ComboBox With {.ItemsSource = list, .SelectedValuePath = "Name", .DisplayMemberPath = "Name"}
        combo.SetBinding(
            Primitives.Selector.SelectedValueProperty,
            New Binding("EnvironmentName") With {
                .Source = source, .Mode = BindingMode.TwoWay, .UpdateSourceTrigger = UpdateSourceTrigger.Explicit})
        AddHandler combo.SelectionChanged, Sub(s, e) selector.CommandSelectedCommand.Execute(combo)

        Return combo
    End Function


    Private Shared Sub RunOnSta(action As Action)
        Dim failure As Exception = Nothing
        Dim worker As New Thread(
            Sub()
                Try
                    action()
                Catch ex As Exception
                    failure = ex
                End Try
            End Sub)

        worker.SetApartmentState(ApartmentState.STA)
        worker.Start()
        worker.Join()

        If failure IsNot Nothing Then ExceptionDispatchInfo.Capture(failure).Throw()
    End Sub


    Private Shared Sub Pump()
        Dim frame As New DispatcherFrame()
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, New Action(Sub() frame.Continue = False))
        Dispatcher.PushFrame(frame)
    End Sub

End Class
