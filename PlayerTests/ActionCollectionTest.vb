Imports System.Collections.Specialized
Imports System.IO
Imports AudioChannelLibrary
Imports AudioPlayerLibrary
Imports Common
Imports PlayerActions
Imports TextChannelLibrary


<TestClass>
Public Class ActionCollectionTest

    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_Arrange_IndexOk()
        Dim coll As New PlayerActionCollection()
        Dim m1 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainStopAll}
        Dim m2 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel}
        Dim m3 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev}

        coll.Items.Add(m1)
        coll.Items.Add(m2)
        coll.Items.Add(m3)

        Assert.AreEqual(1, m1.Index)
        Assert.AreEqual(2, m2.Index)
        Assert.AreEqual(3, m3.Index)

        m1.Index = 0
        m2.Index = 0
        m3.Index = 0
        m2.IsEnabled = False

        Assert.AreEqual(1, m1.Index)
        Assert.AreEqual(2, m2.Index)
        Assert.AreEqual(3, m3.Index)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_Arrange_ParallelIndexOk()
        Dim coll As New PlayerActionCollection()
        Dim com As New PlayerActionComment()
        Dim mg As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel}
        Dim m1 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainStopAll}
        Dim m2 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel}
        Dim m3 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel}
        Dim m4 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev}

        coll.Items.Add(com)
        coll.Items.Add(mg)
        coll.Items.Add(m1)
        coll.Items.Add(m2)
        coll.Items.Add(m3)
        coll.Items.Add(m4)

        Assert.AreNotEqual(1, mg.Index)
        Assert.AreEqual(1, mg.ParallelIndex)
        Assert.AreEqual(2, m2.ParallelIndex)
        Assert.AreEqual(3, m3.ParallelIndex)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_Arrange_EffectTargetOk()
        Dim coll As New PlayerActionCollection()

        ' Global parallels
        Dim ge1 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.All, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.None, .Name = "Global effect Main"}
        Dim ge2 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.All, .Name = "Global effect Par"}
        Dim gf1 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .Name = "Global file"}

        ' Main line, part 1
        Dim mf0 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainStopAll, .Name = "Main file 0"}
        Dim mf1 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainStopAll, .Name = "Main file 1"}
        Dim mf2 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev, .Name = "Main file 2"}
        Dim me1 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.All, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.None, .Name = "Main effect All"}
        Dim me2 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.Last, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.None, .Name = "Main effect Last"}

        ' Parallels
        Dim pf1 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .Name = "Par file 1"}
        Dim pf2 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .Name = "Par file 2"}
        Dim pe1 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.Last, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.None, .Name = "Par effect MainLast"}
        Dim pe2 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.All, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.None, .Name = "Par effect MainAll"}
        Dim pe3 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.None, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.Last, .Name = "Par effect ParLast"}
        Dim pe4 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.Parallel, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.None, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.All, .Name = "Par effect ParAll"}

        ' Main line, part 2
        Dim me3 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.Last, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.Last, .Name = "Main effect MainParLast"}
        Dim me4 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.All, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.All, .Name = "Main effect MainParAll"}
        Dim mf3 As New PlayerActionFile With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev, .Name = "Main file 3"}
        Dim me5 As New PlayerActionEffect With {.ExecutionType = AudioPlayerLibrary.ExecutionTypes.MainContinuePrev, .EffectTargetMain = AudioPlayerLibrary.EffectTargets.All, .EffectTargetParallel = AudioPlayerLibrary.EffectTargets.All, .Name = "Main effect MainParAll2"}

        coll.Items.Add(ge1) ' | -ge1
        coll.Items.Add(ge2) ' | -ge2
        coll.Items.Add(gf1) ' | -gf1
        coll.Items.Add(mf0) ' -mf0
        coll.Items.Add(mf1) ' -mf1
        coll.Items.Add(mf2) ' -mf2
        coll.Items.Add(me1) ' -me1
        coll.Items.Add(me2) ' -me2
        coll.Items.Add(pf1) ' | -pf1
        coll.Items.Add(pf2) ' | -pf2
        coll.Items.Add(pe1) ' | -pe1
        coll.Items.Add(pe2) ' | -pe2
        coll.Items.Add(pe3) ' | -pe3
        coll.Items.Add(pe4) ' | -pe4
        coll.Items.Add(me3) ' -me3
        coll.Items.Add(me4) ' -me4
        coll.Items.Add(mf3) ' -mf3
        coll.Items.Add(me5) ' -me5

        ' Check globals
        Assert.AreEqual(0, ge1.TargetList.Count)
        Assert.AreEqual(0, ge2.TargetList.Count)

        ' Check main line 1
        Assert.AreEqual(2, me1.TargetList.Count)
        Assert.AreSame(mf1, me1.TargetList(0))
        Assert.AreSame(mf2, me1.TargetList(1))
        Assert.AreEqual(1, me2.TargetList.Count)
        Assert.AreSame(mf2, me2.TargetList(0))

        ' Check parallel line
        Assert.AreEqual(1, pe1.TargetList.Count)
        Assert.AreSame(mf2, pe1.TargetList(0))
        Assert.AreEqual(2, pe2.TargetList.Count)
        Assert.AreSame(mf1, pe2.TargetList(0))
        Assert.AreSame(mf2, pe2.TargetList(1))
        Assert.AreEqual(1, pe3.TargetList.Count)
        Assert.AreSame(pf2, pe3.TargetList(0))
        Assert.AreEqual(2, pe4.TargetList.Count)
        Assert.AreSame(pf1, pe4.TargetList(0))
        Assert.AreSame(pf2, pe4.TargetList(1))

        ' Check main line 2.
        Assert.AreEqual(2, me3.TargetList.Count)
        Assert.AreSame(mf2, me3.TargetList(0))
        Assert.AreSame(pf2, me3.TargetList(1))
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_PropertyChange_OldItemsHasItem()
        Dim coll = TestPlaylistUtility.CreateCollection("PA PB-S1")
        Dim changed As IList = Nothing
        AddHandler coll.CollectionChanged, Sub(sender, args) changed = args.OldItems

        coll.Items(1).IsEnabled = False

        Assert.IsNotNull(changed)
        Assert.AreSame(coll.Items(1), changed(0))
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_Insert_StructureArrangedBeforeOtherHandlers()
        Dim coll = TestPlaylistUtility.CreateCollection("PA PB-S1")
        Dim dependant = coll.Items(1)
        Dim seen As New List(Of IPlayerAction)()
        AddHandler coll.CollectionChanged,
            Sub(sender, args)
                If args.Action = NotifyCollectionChangedAction.Add Then
                    seen.Add(dependant.ReferenceAction)
                End If
            End Sub

        Dim inserted = TestPlaylistUtility.CreatePlayerAction("PN", TimeSpan.FromSeconds(10))
        coll.Items.Insert(1, inserted)

        Assert.IsTrue(seen.Any())
        Assert.AreSame(inserted, seen.First())
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_PropertyChange_RaisedOnce()
        Dim coll = TestPlaylistUtility.CreateCollection("PA PB-S1")
        Dim count = 0
        AddHandler coll.CollectionChanged, Sub(sender, args) count += 1

        coll.Items(1).Name = "Renamed"

        Assert.AreEqual(1, count)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_Insert_RaisedOnce()
        Dim coll = TestPlaylistUtility.CreateCollection("PA PB-S1")
        Dim count = 0
        AddHandler coll.CollectionChanged, Sub(sender, args) count += 1

        coll.Items.Insert(1, TestPlaylistUtility.CreatePlayerAction("PN", TimeSpan.FromSeconds(10)))

        Assert.AreEqual(1, count)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_PlayPositionChange_NotRaised()
        Dim coll = TestPlaylistUtility.CreateCollection("PA PB-S1")
        Dim count = 0
        AddHandler coll.CollectionChanged, Sub(sender, args) count += 1

        coll.Items(1).PlayPosition = TimeSpan.FromSeconds(5)
        coll.Items(1).IsNext = True
        coll.Items(1).IsActive = True

        Assert.AreEqual(0, count)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_DerivedPlaybackStateChange_NotRaised()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        Dim file As New PlayerActionFile() With {.Name = "Storm", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)}
        Dim coll As New PlayerActionCollection()
        coll.Items.Add(file)
        Dim count = 0
        AddHandler coll.CollectionChanged, Sub(sender, args) count += 1

        file.SetEffectiveVolume(Nothing, 0.5)
        file.SetEffectivePosition(Nothing, Nothing)

        Assert.AreEqual(0, count)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_PlayPositionChange_SaveNotNeeded()
        Dim coll As New PlayerActionCollection()
        coll.Items.Add(New PlayerActionFile() With {.Name = "Storm", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)})
        coll.Save(New MemoryStream(), "C:\Temp\next-player\saved.tpl")

        coll.Items(0).PlayPosition = TimeSpan.FromSeconds(5)

        Assert.IsFalse(coll.IsSaveNeeded)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_SavedPropertyChange_SaveNeeded()
        Dim coll As New PlayerActionCollection()
        coll.Items.Add(New PlayerActionFile() With {.Name = "Storm", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)})
        coll.Save(New MemoryStream(), "C:\Temp\next-player\saved.tpl")

        coll.Items(0).Name = "Renamed"

        Assert.IsTrue(coll.IsSaveNeeded)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_OneEditAndSave_OneSaveRequest()
        Dim coll As New PlayerActionCollection()
        coll.Items.Add(New PlayerActionFile() With {.Name = "Storm", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)})
        coll.Save(New MemoryStream(), "C:\Temp\next-player\saved.tpl")
        Dim requests = 0

        ' The window's rules: each request posts a save (or marks the list modified)
        AddHandler coll.PropertyChanged,
            Sub(sender, args)
                If PlayerActionCollection.CanAffectXml(CType(args, PlayerNotifyPropertyChangedEventArgs)) Then requests += 1
            End Sub
        AddHandler coll.CollectionChanged,
            Sub(sender, args)
                If coll.IsSaveNeeded AndAlso PlayerActionCollection.CanAffectXml(CType(args, PlayerNotifyCollectionChangedEventArgs)) Then requests += 1
            End Sub

        coll.Items(0).Name = "Renamed"
        coll.Save(New MemoryStream(), "C:\Temp\next-player\saved.tpl")

        Assert.AreEqual(1, requests)
        Assert.IsFalse(coll.IsSaveNeeded)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_ListPropertyChange_SavedOnlyWhenWritten()
        Dim coll As New PlayerActionCollection()
        coll.Items.Add(New PlayerActionFile() With {.Name = "Storm", .HasDuration = True, .Duration = TimeSpan.FromSeconds(60)})
        coll.Save(New MemoryStream(), "C:\Temp\next-player\saved.tpl")
        Dim changes As New Dictionary(Of String, Boolean)()

        AddHandler coll.PropertyChanged,
            Sub(sender, args)
                changes(args.PropertyName) = PlayerActionCollection.CanAffectXml(CType(args, PlayerNotifyPropertyChangedEventArgs))
            End Sub

        coll.UseSettingsForManual = False

        Assert.IsTrue(changes(NameOf(PlayerActionCollection.UseSettingsForManual)))
        Assert.IsFalse(changes(NameOf(PlayerActionCollection.IsSaveNeeded)))
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_DerivedPropertyChange_PropertyKnown()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        Dim file As New PlayerActionFile() With {.Name = "Storm"}
        Dim coll As New PlayerActionCollection()
        coll.Items.Add(file)
        Dim changed As PlayerNotifyCollectionChangedEventArgs = Nothing
        AddHandler coll.CollectionChanged, Sub(sender, args) changed = CType(args, PlayerNotifyCollectionChangedEventArgs)

        file.Volume = 0.5F

        Assert.AreEqual(NameOf(PlayerActionFile.Volume), changed?.ChangedProperty?.Name)
        Assert.IsTrue(PlayerActionCollection.CanAffectXml(changed))
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_SerializedAsPropertyChange_CanAffectXml()
        Dim coll = TestPlaylistUtility.CreateCollection("PA PB-S1")
        Dim changed As PlayerNotifyCollectionChangedEventArgs = Nothing
        AddHandler coll.CollectionChanged, Sub(sender, args) changed = CType(args, PlayerNotifyCollectionChangedEventArgs)

        coll.Items(1).DelayBefore = TimeSpan.FromSeconds(3)

        Assert.AreEqual(NameOf(PlayerAction.DelayBefore), changed?.ChangedProperty?.Name)
        Assert.IsTrue(PlayerActionCollection.CanAffectXml(changed))
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_DurationChange_CanAffectTriggers()
        Dim coll = TestPlaylistUtility.CreateCollection("PA PB-S1")
        Dim changed As PlayerNotifyCollectionChangedEventArgs = Nothing
        AddHandler coll.CollectionChanged, Sub(sender, args) changed = CType(args, PlayerNotifyCollectionChangedEventArgs)

        coll.Items(0).Duration = TimeSpan.FromSeconds(42)

        Assert.AreEqual(NameOf(PlayerAction.Duration), changed?.ChangedProperty?.Name)
        Assert.IsTrue(PlayerActionCollection.CanAffectTriggers(changed))
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_EffectTargetChange_StructureArranged()
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        Dim coll As New PlayerActionCollection()
        Dim mf1 As New PlayerActionFile With {.ExecutionType = ExecutionTypes.MainStopAll, .Name = "Main file 1"}
        Dim me1 As New PlayerActionEffect With {.ExecutionType = ExecutionTypes.MainContinuePrev, .EffectTargetMain = EffectTargets.All, .Name = "Main effect"}
        coll.Items.Add(mf1)
        coll.Items.Add(me1)
        Assert.AreEqual(1, me1.TargetList.Count)

        me1.EffectTargetMain = EffectTargets.None

        Assert.AreEqual(0, me1.TargetList.Count)
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_LoadEmptyFile_LoadedWithName()
        Dim log = SetupLoad()
        Dim fileName = Path.Combine(Path.GetTempPath(), $"empty-{Guid.NewGuid():N}.tpl")
        Dim empty As New PlayerActionCollection()

        Try
            Using strm = File.Create(fileName)
                empty.Save(strm, fileName)
            End Using

            Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

            Assert.IsNotNull(loaded, String.Join("; ", log.FileErrors))
            Assert.AreEqual(0, loaded.Items.Count)
            Assert.IsTrue(loaded.DoesNameExist)
            Assert.AreEqual(Path.GetFileNameWithoutExtension(fileName), loaded.Name)
            Assert.IsFalse(loaded.IsSaveNeeded)
            Assert.AreEqual(0, log.FileErrors.Count)
        Finally
            File.Delete(fileName)
        End Try
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_LoadMissingFile_Nothing()
        Dim log = SetupLoad()
        Dim fileName = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.tpl")

        Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

        Assert.IsNull(loaded)
        Assert.AreEqual(1, log.FileErrors.Count)
        StringAssert.StartsWith(log.FileErrors(0), "Error loading playlist: ")
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_LoadBrokenFile_Nothing()
        Dim log = SetupLoad()
        Dim fileName = Path.Combine(Path.GetTempPath(), $"broken-{Guid.NewGuid():N}.tpl")

        Try
            File.WriteAllText(fileName, "<PlayerActionCollection><Items>")

            Dim loaded = PlayerActionCollection.LoadFromFile(fileName)

            Assert.IsNull(loaded)
            Assert.AreEqual(1, log.FileErrors.Count)
        Finally
            File.Delete(fileName)
        End Try
    End Sub


    <TestMethod()>
    <TestCategory("Playlist handling")>
    Public Sub ActionCollection_LoadBrokenFile_KeptListRegistersAgain()
        SetupLoad()
        Dim kept As New PlayerActionCollection()
        Dim fileName = Path.Combine(Path.GetTempPath(), $"broken-{Guid.NewGuid():N}.tpl")

        Try
            File.WriteAllText(fileName, "<PlayerActionCollection><Items>")

            Assert.IsNull(PlayerActionCollection.LoadFromFile(fileName))

            kept.RegisterAsCurrent()

            Assert.AreSame(kept, InterfaceMapper.GetImplementation(Of IPlaylist)())
            Assert.AreSame(Of Object)(kept, InterfaceMapper.GetImplementation(Of IAudioChannelStorage)())
            Assert.AreSame(Of Object)(kept, InterfaceMapper.GetImplementation(Of ITextChannelStorage)())
        Finally
            File.Delete(fileName)
        End Try
    End Sub


    ''' <summary>
    ''' What a load needs: the configuration, the message list, a silent synthesizer and output interfaces without a
    ''' device or a window.
    ''' </summary>
    Private Shared Function SetupLoad() As TestMessageLog
        Dim log As New TestMessageLog()
        InterfaceMapper.SetInstance(Of IMessageLog)(log)
        InterfaceMapper.SetInstance(Of IConfiguration)(New TestConfiguration())
        InterfaceMapper.SetInstance(Of ISpeechSynthesizer)(New TestSpeechSynthesizer())
        InterfaceMapper.SetInstance(Of IVolumeConfiguration)(New TestConfig())
        InterfaceMapper.SetType(Of ITextOutputInterface, RenderTextInterface)()
        SetupTestIo()

        Return log
    End Function

End Class
